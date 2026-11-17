"""BalanceKit G0 – hợp đồng adapter, adapter Toy, tính độc lập của lõi.

Chạy (không cần pytest):  cd Tools/Balance/py && python -m unittest discover -s tests -p "test_bk_*.py" -v
"""
from __future__ import annotations

import copy
import json
import re
import tempfile
import unittest
from pathlib import Path

from balancekit.adapter import AdapterClient, Project
from balancekit.adapters import toy
from balancekit.conformance import check_adapter
from balancekit.overrides import OverrideError, apply_overrides, check_overrides, snap
from balancekit.records import check_record, read_records
from balancekit.schema import SchemaError, parse_schema

PY = Path(__file__).resolve().parents[1]
PROJECTS = PY.parent / "projects"


def toy_schema(preset="deck"):
    return parse_schema(toy.schema_doc(toy._game(preset)))


class ToyPassesCheckAdapter(unittest.TestCase):
    """Adapter mẫu phải qua mọi kiểm tra bắt buộc C1–C7 ở cả 3 cấu hình (gọi qua tiến trình con thật)."""

    def test_all_presets(self):
        for preset in toy.PRESETS:
            with self.subTest(preset=preset), AdapterClient.from_project(Project.load(PROJECTS / f"toy-{preset}.toml")) as c:
                checks, schema = check_adapter(c, seed=500, n=30)
                fails = [f"{x.id}: {x.detail}" for x in checks if x.status == "fail"]
                self.assertEqual(fails, [])
                self.assertEqual(schema.game, f"toy-{preset}")


class SchemaRules(unittest.TestCase):
    def test_valid_toy_schemas_parse(self):
        for preset in toy.PRESETS:
            s = toy_schema(preset)
            self.assertTrue(s.params and s.components)

    def test_collects_every_error(self):
        doc = toy.schema_doc(toy._game("ffa"))
        bad = copy.deepcopy(doc)
        bad["components"].append(dict(bad["components"][0]))                   # trùng id
        bad["params"][0]["component"] = "khong_co"                               # thành phần lạ
        bad["params"][1]["value"] = bad["params"][1]["max"] + 1                  # ngoài biên
        bad["params"][2]["step"] = 0                                             # step 0
        bad["components"][1]["tags"] = ["tag:khong_co@2"]                        # tag không phải thành phần
        bad["constraints"].append({"type": "order", "params": ["x.y", "u01.hp"]})  # tham số lạ
        bad["constraints"].append({"type": "lạ", "params": ["u01.hp", "u02.hp"]})
        bad["default_policy"] = "pro"
        bad["outcomes"] = ["race"]
        with self.assertRaises(SchemaError) as cm:
            parse_schema(bad)
        msg = " | ".join(cm.exception.errors)
        for needle in ("trùng id", "khong_co", "ngoài", "step", "tag:khong_co@2", "x.y", "type", "default_policy", "outcomes"):
            self.assertIn(needle, msg)

    def test_defaults_for_limits(self):
        doc = toy.schema_doc(toy._game("pick"))
        del doc["limits"]
        self.assertEqual(parse_schema(doc).limits["max_components_per_round"], 4)


class TuneScope(unittest.TestCase):
    """[tune].kinds giới hạn tham số tối ưu được đổi theo `kind` của thành phần; thành phần ngoài phạm vi vẫn được đo."""

    def test_no_kinds_means_all_unlocked(self):
        s = toy_schema()
        self.assertEqual(s.tunable(None), s.unlocked())
        self.assertEqual(s.tunable([]), s.unlocked())

    def test_pattern_restricts_to_matching_kinds(self):
        s = toy_schema()
        kind = s.components[0].kind
        got = s.tunable([kind[:-1] + "*"]) if len(kind) > 1 else s.tunable([kind])
        self.assertTrue(got)
        for p in got:
            self.assertFalse(p.locked)
            self.assertTrue(s.component(p.component).kind.startswith(kind[:-1]))
        self.assertTrue({p.id for p in got} <= {p.id for p in s.unlocked()})

    def test_unknown_pattern_is_error(self):
        with self.assertRaises(ValueError):
            toy_schema().tunable(["khong_co_kind_nay*"])

    def test_tft_project_tunes_champions_and_traits_only(self):
        kinds = Project.load(PROJECTS / "tft.toml").tune_kinds
        self.assertEqual(kinds, ["champion_c*", "trait@*"])


class OverrideRules(unittest.TestCase):
    def test_reject_unknown_locked_out_of_bounds(self):
        s = toy_schema("deck")
        locked = next(p for p in s.params if p.locked)
        p = s.unlocked()[0]
        err = check_overrides(s, {"nope": 1, locked.id: locked.value + 1, p.id: p.max + 1})
        self.assertEqual(len(err), 3)
        with self.assertRaises(OverrideError):
            apply_overrides(s, {"nope": 1})

    def test_apply_and_snap(self):
        s = toy_schema("deck")
        p = s.unlocked()[0]
        theta = apply_overrides(s, {p.id: p.value + p.step})
        self.assertEqual(theta[p.id], p.value + p.step)
        self.assertEqual(len(theta), len(s.params))
        self.assertEqual(snap(s, p.id, p.value + 0.26 * p.step * 4), p.value + p.step)  # 1.04 bước → 1 bước
        self.assertEqual(snap(s, p.id, 10 * p.max), p.max)                              # kẹp biên


class RecordRules(unittest.TestCase):
    def setUp(self):
        self.s = toy_schema("deck")
        self.ok = {"seed": 1, "kind": "duel",
                   "sides": [{"x": {"k01": 1}, "cov": {"level": 1}}, {"x": {"k02": 2}, "cov": {"level": 3}, "policy": "greedy"}],
                   "outcome": {"winner": 1}}

    def test_valid(self):
        self.assertEqual(check_record(self.s, self.ok), [])
        draw = dict(self.ok, outcome={"draw": True})
        self.assertEqual(check_record(self.s, draw), [])

    def test_errors(self):
        cases = {
            "thành phần lạ": {"sides": [{"x": {"zz": 1}, "cov": {"level": 1}}, self.ok["sides"][1]]},
            "trọng số": {"sides": [{"x": {"k01": 0}, "cov": {"level": 1}}, self.ok["sides"][1]]},
            "cov": {"sides": [{"x": {"k01": 1}, "cov": {}}, self.ok["sides"][1]]},
            "policy": {"sides": [{"x": {"k01": 1}, "cov": {"level": 1}, "policy": "pro"}, self.ok["sides"][1]]},
            "winner": {"outcome": {"winner": 2}},
            "kind": {"kind": "ffa"},  # deck chỉ khai báo duel
        }
        for name, patch in cases.items():
            with self.subTest(name):
                self.assertNotEqual(check_record(self.s, {**self.ok, **patch}), [])

    def test_ffa_ranks(self):
        s = toy_schema("ffa")
        side = {"x": {"u01": 1}, "cov": {"value": 1}}
        good = {"seed": 3, "kind": "ffa", "sides": [side] * 3, "outcome": {"ranks": [2, 1, 2]}}  # được trùng hạng
        self.assertEqual(check_record(s, good), [])
        for ranks in ([1, 2], [2, 3, 3], [1, 2, 4]):
            self.assertNotEqual(check_record(s, {**good, "outcome": {"ranks": ranks}}), [])

    def test_seed_order_enforced_when_reading(self):
        with tempfile.TemporaryDirectory() as d:
            f = Path(d) / "r.jsonl"
            f.write_text("\n".join(json.dumps({**self.ok, "seed": k}) for k in (5, 4)), encoding="utf-8")
            recs, err = read_records(self.s, f)
            self.assertEqual(len(recs), 1)
            self.assertTrue(any("tăng dần" in e for e in err))


class ToyGroundTruth(unittest.TestCase):
    def test_planted_components_are_exactly_the_imbalanced_ones(self):
        for preset in toy.PRESETS:
            g = toy._game(preset)
            planted = {pid.rsplit(".", 1)[0] for pid in g.planted}
            beta = toy.truth(preset)
            off = {c for c, b in beta.items() if abs(b) > 1e-9}
            self.assertEqual(off, planted, preset)

    def test_fair_overrides_zero_truth_and_direction(self):
        g = toy._game("pick")
        s = toy_schema("pick")
        fair = {f"{c.id}.{p.name}": p.fair for c in g.comps for p in c.params if not p.locked}
        self.assertTrue(all(abs(b) < 1e-9 for b in toy.truth("pick", fair).values()))
        up = dict(fair, **{"c05.atk": s.param("c05.atk").value * 1.1})
        self.assertAlmostEqual(toy.truth("pick", up)["c05"], 2.5 * 0.1, places=9)

    def test_ffa_reproduces_survival_bias_trap(self):
        """Mọi β = 0 nhưng quân giá 5 vẫn vào top-4 nhiều hơn hẳn 50% → nhìn tỉ lệ thô sẽ kết luận sai (lý do cần G1)."""
        g = toy._game("ffa")
        fair = {f"{c.id}.{p.name}": p.fair for c in g.comps for p in c.params if not p.locked}
        with tempfile.TemporaryDirectory() as d:
            toy.simulate("ffa", 1, 1500, Path(d), fair, "normal")
            recs, err = read_records(toy_schema("ffa"), Path(d) / "records.jsonl")
        self.assertEqual(err, [])
        cost = {c.id: c.cost for c in g.comps}
        top = {1: [0, 0], 5: [0, 0]}
        for r in recs:
            for side, rank in zip(r.sides, r.ranks):
                for cid in side.x:
                    if cost.get(cid) in top and not cid.startswith("tag:"):
                        top[cost[cid]][0] += rank <= 4
                        top[cost[cid]][1] += 1
        rate5, rate1 = top[5][0] / top[5][1], top[1][0] / top[1][1]
        self.assertGreater(rate5, 0.58)
        self.assertLess(rate1, 0.45)


class CoreIsGameAgnostic(unittest.TestCase):
    """Lõi không import adapter, không đọc Assets/, không nhắc tới game cụ thể."""

    FORBIDDEN = [r"balancekit\.adapters", r"\badapters\b\s+import", r"Assets[/\\]", r"\btoy\b", r"\btft\b",
                 r"\bchamp", r"\btrait", r"\bTftCatalog", r"\bGame\.Logic"]

    def test_scan(self):
        core = [p for p in (PY / "balancekit").glob("*.py")] + [p for p in (PY / "balancekit" / "optimize").glob("*.py")]
        self.assertGreater(len(core), 4)
        hits = []
        for f in core:
            for ln, line in enumerate(f.read_text(encoding="utf-8").splitlines(), 1):
                code = line.split("#", 1)[0]
                if f.name == "__main__.py" and ("projects/toy-" in code or "adapters.toy" in code):
                    continue  # ví dụ lệnh trong docstring trợ giúp
                for pat in self.FORBIDDEN:
                    if re.search(pat, code, re.IGNORECASE):
                        hits.append(f"{f.name}:{ln}: {line.strip()}")
        self.assertEqual(hits, [])


if __name__ == "__main__":
    unittest.main()
