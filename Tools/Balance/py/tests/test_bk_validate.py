"""BalanceKit G3 – kiểm định V1–V10 trên game Toy (có đáp án) + adapter giả hỏng có chủ đích.

Chạy:  cd Tools/Balance/py && python -m unittest discover -s tests -p "test_bk_*.py" -v
"""
from __future__ import annotations

import json
import tempfile
import unittest
from pathlib import Path

import numpy as np

from balancekit.adapter import SimResult
from balancekit.adapters import toy
from balancekit.schema import parse_schema
from balancekit.validate import FAIL, INFO, PASS, SKIP, Validator


class ToyClient:
    """Adapter Toy chạy trong tiến trình (nhanh cho test); `tamper(records)` để giả adapter hỏng."""

    def __init__(self, preset: str, doc_patch=None, tamper=None):
        self.preset = preset
        doc = toy.schema_doc(toy._game(preset))
        if doc_patch:
            doc_patch(doc)
        self.schema = parse_schema(doc)
        self.tamper = tamper
        self._tmp = tempfile.TemporaryDirectory(prefix="bk-test-")
        self._k = 0

    def simulate(self, seed, n, overrides=None, policy=None, out=None, check=True):
        self._k += 1
        out = Path(self._tmp.name) / f"r{self._k}"
        toy.simulate(self.preset, seed, n, out, overrides, policy or self.schema.default_policy)
        if self.tamper:
            p = out / "records.jsonl"
            recs = [json.loads(line) for line in p.read_text(encoding="utf-8").splitlines()]
            p.write_text("".join(json.dumps(r) + "\n" for r in self.tamper(recs)), encoding="utf-8")
        metrics = json.loads((out / "metrics.json").read_text(encoding="utf-8"))
        return SimResult(out / "records.jsonl", metrics, metrics["effective"])

    def close(self):
        self._tmp.cleanup()


def run(preset, suite, n, **kw):
    c = ToyClient(preset, **{k: v for k, v in kw.items() if k in ("doc_patch", "tamper")})
    try:
        return {r.id: r for r in Validator(c, n, log=lambda _: None).run_suite(suite)}
    finally:
        c.close()


class ToyPassesValidation(unittest.TestCase):
    def test_determinism_seats_aa(self):
        r = run("deck", ["V1", "V2", "V3", "V4", "V5"], 4000)
        self.assertEqual(r["V1"].status, PASS)
        self.assertEqual(r["V2"].status, PASS, r["V2"].summary)
        self.assertEqual(r["V3"].status, PASS, r["V3"].summary)
        self.assertEqual(r["V4"].status, SKIP)   # Toy không có `clone`
        self.assertEqual(r["V5"].status, INFO)

    def test_planted_imbalance_is_found(self):
        """V6: lõi tự cài ±20% vào 6 thành phần → bắt đủ, không gắn oan (đo chính cho RQ4)."""
        r = run("pick", ["V6"], 8000)["V6"]
        self.assertEqual(r.status, PASS, r.summary)
        self.assertEqual(len(r.details["planted"]), 6)
        self.assertEqual({d for _, d in r.details["planted"]}, {1, -1})
        self.assertGreaterEqual(r.details["auc"], 0.9)
        self.assertEqual(r.details["kinds_ok"], ["hero"])

    def test_planted_imbalance_covers_every_kind(self):
        """V6 phủ mọi nhóm `kind` cài được; nhóm không cài được (Toy ffa: mốc tag @2/@4 buộc tie với nhau) ghi rõ, không im lặng.
        Cổng tin cậy chỉ tin nhãn của nhóm trong kinds_ok."""
        r = run("ffa", ["V6"], 8000)["V6"]
        self.assertEqual(r.details["kinds_uncovered"], [])
        self.assertEqual(r.details["kinds_not_plantable"], ["tag"])
        self.assertEqual(set(r.details["kinds_ok"]) | set(r.details["kinds_fail"]), {"unit"})
        # schema có 2 nhóm cài được (deck: card + tag, không tie chéo) → cả hai phải được phủ
        r = run("deck", ["V6"], 8000)["V6"]
        self.assertEqual(r.details["kinds_not_plantable"], [])
        self.assertEqual(set(r.details["kinds_ok"]) | set(r.details["kinds_fail"]), {"card", "tag"})

    def test_policy_ladder_and_per_policy_table(self):
        r = run("deck", ["V9", "V10"], 3000)
        self.assertEqual(r["V9"].status, PASS, r["V9"].summary)
        self.assertGreater(r["V9"].details["normal<greedy"]["rate"], 0.55)
        self.assertEqual(r["V10"].status, INFO)
        self.assertIn("greedy", r["V10"].table[0])


class BrokenAdaptersAreCaught(unittest.TestCase):
    def test_seat_bias_fails_v2(self):
        rng = np.random.default_rng(0)

        def favour_first_side(recs):  # 15% trận phe thua đứng trước được lật thành thắng
            for r in recs:
                if r["outcome"].get("winner") == 1 and rng.random() < 0.15:
                    r["outcome"] = {"winner": 0}
            return recs

        r = run("pick", ["V2"], 4000, tamper=favour_first_side)["V2"]
        self.assertEqual(r.status, FAIL, r.summary)
        self.assertGreater(r.details["duel"]["lo"], 1.0)

    def test_nondeterminism_fails_v1(self):
        rng = np.random.default_rng()

        def noisy(recs):
            for r in recs:
                if rng.random() < 0.05:
                    r["outcome"] = {"draw": True}
            return recs

        self.assertEqual(run("pick", ["V1"], 200, tamper=noisy)["V1"].status, FAIL)

    def test_missing_power_or_policies_skips(self):
        def strip(doc):
            for p in doc["params"]:
                p.pop("power", None)
            doc["capabilities"] = []

        r = run("pick", ["V6", "V9"], 300, doc_patch=strip)
        self.assertEqual(r["V6"].status, SKIP)
        self.assertEqual(r["V9"].status, SKIP)


if __name__ == "__main__":
    unittest.main()
