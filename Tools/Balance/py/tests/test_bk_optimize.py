"""BalanceKit G4/G5/G8 + nhóm chỉ số cảm nhận: ràng buộc, quy trách nhiệm, bộ tối ưu, báo cáo. Dùng game Toy (có đáp án).

Chạy:  cd Tools/Balance/py && python -m unittest discover -s tests -p "test_bk_*.py" -v
"""
from __future__ import annotations

import copy
import math
import random
import unittest

import numpy as np

from balancekit import feel
from balancekit.attribute import apply_unit, attribute_components, elasticity, units_of
from balancekit.constraints import diff, project, violations
from balancekit.measure import measure
from balancekit.optimize import CMAES, GP, BudgetExhausted, Objective, balance, main_term, severity
from balancekit.optimize.search import _ei
from balancekit.records import Record, Side
from balancekit.report import build_doc, render_html, render_md
from balancekit.schema import SchemaError, parse_schema
from balancekit.adapters import toy

from test_bk_validate import ToyClient


def _rec(a, b, winner, seed=0):
    return Record(seed, "duel", (Side({a: 1.0}, {}, None), Side({b: 1.0}, {}, None)), winner, None)


class FeelMetrics(unittest.TestCase):
    def test_schema_group_and_better(self):
        doc = toy.schema_doc(toy._game("pick"))
        doc["metrics"] = [{"id": "x", "group": "feel", "better": "lower"}]
        m = parse_schema(doc).metrics[0]
        self.assertEqual((m.group, m.better), ("feel", "lower"))
        doc["metrics"] = [{"id": "x", "group": "lạ"}]
        with self.assertRaises(SchemaError):
            parse_schema(doc)
        doc["metrics"] = [{"id": "x", "better": "sideways"}]
        with self.assertRaises(SchemaError):
            parse_schema(doc)

    def test_core_feel_in_measurement(self):
        c = ToyClient("deck")
        try:
            r = c.simulate(1_000_000, 3000)
            m = measure(c.schema, r.records(c.schema), r.metrics)
        finally:
            c.close()
        for k in feel.CORE_FEEL:
            self.assertIn(k, m.system)
            self.assertEqual(m.system[k]["group"], "feel")
        self.assertGreater(m.system["diversity"]["value"], 1.0)
        self.assertTrue(0.0 <= m.system["top_share"]["value"] <= 1.0)

    def test_counter_coverage_rock_paper_scissors_vs_dominant(self):
        sig = lambda s: next(iter(s.x))
        rps = []
        for a, b in [("R", "S"), ("S", "P"), ("P", "R")]:
            rps += [_rec(a, b, 0, i) for i in range(150)]
        self.assertEqual(feel.counter_coverage(rps, sig), 1.0)    # mỗi chữ ký đều có chữ ký thắng được nó
        dom = [_rec("A", "B", 0, i) for i in range(150)] + [_rec("A", "C", 0, 200 + i) for i in range(150)]
        cov = feel.counter_coverage(dom, sig)
        self.assertAlmostEqual(cov, 2 / 3)                         # A bất bại (không ai khắc chế); B, C đều bị A khắc chế

    def test_signature_tie_break_is_not_alphabetical(self):
        c = ToyClient("deck")
        try:
            rec = c.simulate(1_000_000, 200).records(c.schema)
        finally:
            c.close()
        sig = feel.signatures(c.schema, rec)
        s = Side({"k01": 1.0, "k02": 1.0, "tag:fire@3": 1.0, "tag:water@3": 1.0}, {}, None)
        # hai tag cùng trọng số: chọn tag hiếm hơn trong dữ liệu, không theo thứ tự tên
        freq = {t: sum(t in x.x for r in rec for x in r.sides) for t in ("tag:fire@3", "tag:water@3")}
        want = min(freq, key=lambda t: (freq[t], t))
        self.assertEqual(sig(s), want)

    def test_feel_rows_regression_and_penalty(self):
        base = {"snow": {"value": 0.30, "group": "feel", "better": "lower", "target": None, "label": "snow"},
                "div": {"value": 10.0, "group": "feel", "better": "higher", "target": None, "label": "div"},
                "sysm": {"value": 1.0, "group": "system", "target": None}}
        ok = {"snow": {**base["snow"], "value": 0.31}, "div": {**base["div"], "value": 9.5}, "sysm": base["sysm"]}
        bad = {"snow": {**base["snow"], "value": 0.45}, "div": {**base["div"], "value": 7.0}, "sysm": base["sysm"]}
        rows_ok, rows_bad = feel.feel_rows(base, ok), feel.feel_rows(base, bad)
        self.assertEqual({r.id for r in rows_ok}, {"snow", "div"})     # bỏ qua mục không phải group feel
        self.assertTrue(all(r.ok for r in rows_ok))
        self.assertEqual(feel.feel_penalty(rows_ok), 0.0)
        self.assertEqual([r.id for r in rows_bad if not r.ok], ["snow", "div"])
        self.assertGreater(feel.feel_penalty(rows_bad), 0.0)
        # cải thiện không bị phạt
        better = {"snow": {**base["snow"], "value": 0.10}, "div": {**base["div"], "value": 14.0}}
        self.assertEqual(feel.feel_penalty(feel.feel_rows(base, better)), 0.0)

    def test_feel_rows_with_target(self):
        base = {"m": {"value": 0.5, "group": "feel", "target": [0.4, 0.6], "better": None, "label": "m"}}
        inside = {"m": {**base["m"], "value": 0.45}}
        out = {"m": {**base["m"], "value": 0.8}}
        self.assertTrue(feel.feel_rows(base, inside)[0].ok)
        self.assertFalse(feel.feel_rows(base, out)[0].ok)


class Constraints(unittest.TestCase):
    def test_project_always_valid_on_ffa_schema(self):
        """toy ffa có `tie` (2 mốc tag) và `order` (máu 5 quân): mọi θ ngẫu nhiên sau project phải hợp lệ."""
        s = parse_schema(toy.schema_doc(toy._game("ffa")))
        t0 = s.values()
        rng = random.Random(3)
        for _ in range(25):
            wild = {k: v * rng.uniform(0.2, 2.2) for k, v in t0.items()}
            th = project(s, t0, wild)
            self.assertEqual(violations(s, t0, th), [], violations(s, t0, th)[:3])
        locked = [p.id for p in s.params if p.locked]
        self.assertTrue(locked)
        self.assertTrue(all(th[k] == t0[k] for k in locked))

    def test_tie_same_ratio_and_idempotent(self):
        s = parse_schema(toy.schema_doc(toy._game("ffa")))
        t0 = s.values()
        a, b = "tag:t1@2.power", "tag:t1@4.power"
        th = project(s, t0, {**t0, a: t0[a] * 1.2, b: t0[b] * 1.0})
        self.assertAlmostEqual(th[a] / t0[a], th[b] / t0[b], delta=0.03)
        self.assertEqual(project(s, t0, th), th)

    def test_project_keeps_off_grid_origin_untouched(self):
        """Số gốc không nằm trên lưới bước (544, bước 5) mà không bị đụng thì phải giữ nguyên, không bị làm tròn thành 545."""
        doc = toy.schema_doc(toy._game("pick"))
        pid = next(p for p in doc["params"] if not p["locked"])["id"]
        for p in doc["params"]:
            if p["id"] == pid:
                p["step"] = 5.0
                p["value"] = p["min"] + 1.0 if p["min"] + 1.0 <= p["max"] else p["value"]
        s = parse_schema(doc)
        t0 = s.values()
        self.assertEqual(project(s, t0, dict(t0)), t0)
        self.assertEqual(diff(t0, project(s, t0, dict(t0))), {})

    def test_diff_only_changed(self):
        t0 = {"a": 1.0, "b": 2.0}
        self.assertEqual(diff(t0, {"a": 1.0, "b": 2.5}), {"b": 2.5})


class Attribution(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.c = ToyClient("deck")
        cls.s = cls.c.schema

    @classmethod
    def tearDownClass(cls):
        cls.c.close()

    def _measure_at(self, seed=1_000_000, n=4000):
        def f(ov, ex):
            r = self.c.simulate(seed, n, ov or None)
            return measure(self.s, r.records(self.s), r.metrics, exclude=set(ex) or None)
        return f

    def test_units_group_tie_and_apply_unit_snaps(self):
        s = parse_schema(toy.schema_doc(toy._game("ffa")))
        us = units_of(s, "tag:t1@2")
        self.assertEqual(len(us), 1)
        self.assertEqual(set(us[0].params), {"tag:t1@2.power", "tag:t1@4.power"} & set(us[0].params))
        th = s.values()
        res = apply_unit(s, th, us[0], 10.0)
        self.assertIsNotNone(res)
        self.assertNotEqual(res[0], th)
        self.assertGreater(abs(res[1]), 0.0)

    def test_elasticity_sign_matches_truth(self):
        """Tăng tham số (power +1) làm thành phần mạnh hơn: e > 0; thành phần lệch nhiều có e tin cậy."""
        meas = self._measure_at()
        base = meas({}, frozenset())
        el = elasticity(self.s, self.s.values(), meas, ["k02", "k09"], base=base)
        for cid in ("k02", "k09"):
            self.assertTrue(el[cid], cid)
            self.assertGreater(el[cid][0].e, 0.0, cid)
            self.assertTrue(el[cid][0].reliable, cid)

    def test_attribute_components_verdicts_without_interactions(self):
        meas = self._measure_at()
        m0 = meas({}, frozenset())
        flagged = [c.id for c in m0.flagged()]
        self.assertIn("k02", flagged)
        out = attribute_components(self.s, m0, None, flagged)
        self.assertTrue(all(a.verdict == "component" for a in out))   # không phân tích tương tác → chỉ "component"


class Optimizers(unittest.TestCase):
    def test_cmaes_minimizes_sphere(self):
        es = CMAES(4, sigma0=0.4, seed=1)
        best = 1e9
        for _ in range(60):
            X = es.ask()
            f = ((X - 0.3) ** 2).sum(axis=1)
            es.tell(f)
            best = min(best, float(f.min()))
        self.assertLess(best, 1e-3)

    def test_gp_ei_prefers_unexplored_minimum(self):
        X = np.array([[-0.8], [-0.2], [0.6], [0.9]])
        y = (X[:, 0] - 0.1) ** 2
        gp = GP().fit(X, y)
        grid = np.linspace(-1, 1, 201)[:, None]
        mu, sd = gp.predict(grid)
        self.assertTrue(np.all(sd >= 0))
        ei = _ei(mu, sd, float(y.min()))
        self.assertLess(abs(float(grid[int(np.argmax(ei)), 0]) - 0.1), 0.35)

    def test_objective_counts_games_and_budget(self):
        c = ToyClient("pick")
        try:
            o = Objective(c, c.schema.values(), 1_000_000, 500, log=lambda _: None)
            o.budget = 1000
            e0 = o.evaluate(c.schema.values())
            self.assertEqual(o.games, 500)
            self.assertAlmostEqual(e0.L, e0.parts["main"] + e0.parts["feel"] + e0.parts["sys"] + e0.parts["drift"])
            o.evaluate(c.schema.values())            # trùng θ → nhớ đệm, không tốn ván
            self.assertEqual(o.games, 500)
            t1 = c.schema.values()
            t1["c03.atk"] = 49.0
            o.evaluate(t1)
            self.assertEqual(o.games, 1000)
            t2 = dict(t1)
            t2["c03.atk"] = 48.0
            with self.assertRaises(BudgetExhausted):
                o.evaluate(t2)
        finally:
            c.close()

    def test_severity_ignores_noise_and_small_delta(self):
        c = ToyClient("deck")
        try:
            r = c.simulate(1_000_000, 3000)
            m = measure(c.schema, r.records(c.schema), r.metrics)
        finally:
            c.close()
        d = severity(m, 2.0, 1.0)
        for comp in m.components:
            if comp.id in d and abs(comp.delta) <= 2.0:
                self.assertEqual(d[comp.id], 0.0)
        self.assertGreater(main_term(m, 0.0, 0.0), main_term(m, 2.0, 1.0))

    def test_balance_greedy_fixes_planted_toy_and_is_valid(self):
        c = ToyClient("deck")
        try:
            r = balance(c, "greedy", {"n_eval": 3000, "n_holdout": 5000, "budget": 40000}, log=lambda _: None)
            s = c.schema
            t_before, t_after = toy.truth("deck"), toy.truth("deck", r.proposal)
        finally:
            c.close()
        self.assertEqual(violations(s, s.values(), r.theta_best), [])
        self.assertLess(r.L_best, 0.5 * r.L_base)
        self.assertTrue(r.proposal)
        self.assertTrue(r.acceptance.passed, [(x.id, x.base, x.new) for x in r.acceptance.criteria if not x.ok])
        # đáp án thật: tổng bình phương β lệch giảm, và chỉnh đúng chiều các thành phần bị cài
        self.assertLess(sum(v * v for v in t_after.values()), sum(v * v for v in t_before.values()))
        self.assertLess(r.proposal["k02.power"], s.values()["k02.power"])     # k02 bị cài OP → giảm
        self.assertGreater(r.proposal["k09.power"], s.values()["k09.power"])  # k09 bị cài Yếu → tăng
        self.assertLessEqual(r.games_used, 40000)

    def test_out_of_scope_flagged_blocks_acceptance(self):
        """A8: thành phần bị cài OP/Yếu nằm NGOÀI phạm vi chỉnh ([tune].kinds) → đề xuất không tự đạt (tối ưu có thể bù sai chỗ)."""
        c = ToyClient("deck")
        try:
            r = balance(c, "greedy", {"n_eval": 2000, "n_holdout": 3000, "budget": 12000}, tune_kinds=["tag"], log=lambda _: None)
            changed_kinds = {c.schema.component(x).kind for x in r.changed_components}
        finally:
            c.close()
        a8 = next(x for x in r.acceptance.criteria if x.id == "A8")
        self.assertFalse(a8.ok)
        self.assertIn("k02", a8.text)            # k02 (card) bị cài OP nhưng card không được chỉnh
        self.assertFalse(r.acceptance.passed)
        self.assertLessEqual(changed_kinds, {"tag"})

    def test_balance_balanced_game_proposes_nothing(self):
        """Gốc đã cân bằng (cài số công bằng) → không đổi gì, không phạm nhãn mới."""
        c = ToyClient("pick")
        try:
            g = toy._game("pick")
            fair = {f"{k.id}.{p.name}": p.fair for k in g.comps for p in k.params if not p.locked}
            res = balance(c, "greedy", {"n_eval": 3000, "n_holdout": 3000, "budget": 12000}, theta_start={**c.schema.values(), **fair},
                          log=lambda _: None)
        finally:
            c.close()
        self.assertEqual(res.proposal, {})


class Reports(unittest.TestCase):
    def test_report_doc_html_md(self):
        c = ToyClient("deck")
        try:
            r = balance(c, "greedy", {"n_eval": 3000, "n_holdout": 4000, "budget": 30000}, log=lambda _: None)
            d = build_doc(r, c.schema)
        finally:
            c.close()
        html = render_html(d)
        md = render_md(d)
        self.assertTrue(html.startswith("<!doctype html>"))
        self.assertIn("<svg", html)
        self.assertNotIn("http://", html.replace("http://www.w3.org", ""))   # tự chứa, không tải gì ngoài
        self.assertIn("## Tiêu chí chấp nhận", md)
        self.assertNotIn("max |", md)                                         # dấu | trong ô bảng làm vỡ bảng markdown
        d["title"] = "<script>alert(1)</script>"
        self.assertNotIn("<script>alert(1)</script>", render_html(d))


if __name__ == "__main__":
    unittest.main()
