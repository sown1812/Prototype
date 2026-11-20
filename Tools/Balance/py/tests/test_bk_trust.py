"""BalanceKit – cổng tin cậy (trust.py) và tiêu chí A8 (thành phần ngoài phạm vi chỉnh).

Chạy:  cd Tools/Balance/py && python -m unittest discover -s tests -p "test_bk_*.py" -v
"""
from __future__ import annotations

import json
import tempfile
import unittest
from pathlib import Path

from balancekit.adapters import toy
from balancekit.schema import parse_schema
from balancekit.trust import NEED_BALANCE, NEED_MEASURE, check


def write(tmp: Path, fp: str | None, statuses: dict[str, str], kinds_ok=("hero",)) -> Path:
    results = [{"id": k, "status": v, "details": {"kinds_ok": list(kinds_ok)} if k == "V6" else {}} for k, v in statuses.items()]
    meta = {"game": "toy-pick"} | ({"schema_fingerprint": fp} if fp else {})
    p = tmp / "validate.json"
    p.write_text(json.dumps({"meta": meta, "results": results}, ensure_ascii=False), encoding="utf-8")
    return p


ALL_PASS = {"V1": "đạt", "V2": "đạt", "V3": "đạt", "V6": "đạt", "V7": "đạt", "V8": "đạt"}


class TrustGate(unittest.TestCase):
    def setUp(self):
        self.tmp = tempfile.TemporaryDirectory()
        self.dir = Path(self.tmp.name)
        self.fp = parse_schema(toy.schema_doc(toy._game("pick"))).fingerprint()

    def tearDown(self):
        self.tmp.cleanup()

    def test_no_validation_is_not_trusted(self):
        t = check(self.dir / "khong_co.json", self.fp, NEED_MEASURE)
        self.assertFalse(t.ok)
        self.assertFalse(t.kind_ok("hero"))

    def test_all_pass_same_schema_is_trusted(self):
        t = check(write(self.dir, self.fp, ALL_PASS), self.fp, NEED_BALANCE)
        self.assertTrue(t.ok, t.reasons)
        self.assertTrue(t.kind_ok("hero"))
        self.assertFalse(t.kind_ok("item"))      # nhóm V6 chưa cài lệch → nhãn của nó không được tin

    def test_schema_changed_after_validation(self):
        t = check(write(self.dir, "0000000000000000", ALL_PASS), self.fp, NEED_MEASURE)
        self.assertFalse(t.ok)
        self.assertIn("dấu vân tay", " ".join(t.reasons))

    def test_old_validation_without_fingerprint(self):
        self.assertFalse(check(write(self.dir, None, ALL_PASS), self.fp, NEED_MEASURE).ok)

    def test_failed_or_missing_check(self):
        st = dict(ALL_PASS, V6="trượt")
        self.assertFalse(check(write(self.dir, self.fp, st), self.fp, NEED_MEASURE).ok)
        st = {k: v for k, v in ALL_PASS.items() if k not in ("V7", "V8")}
        p = write(self.dir, self.fp, st)
        self.assertTrue(check(p, self.fp, NEED_MEASURE).ok)          # đo: không cần V7/V8
        self.assertFalse(check(p, self.fp, NEED_BALANCE).ok)         # đề xuất: cần khôi phục + ổn định

    def test_v2_may_be_skipped(self):
        self.assertTrue(check(write(self.dir, self.fp, dict(ALL_PASS, V2="bỏ qua")), self.fp, NEED_MEASURE).ok)

    def test_fingerprint_tracks_schema(self):
        doc = toy.schema_doc(toy._game("pick"))
        doc["params"][0]["value"] = doc["params"][0]["value"] + 1
        self.assertNotEqual(parse_schema(doc).fingerprint(), self.fp)
        self.assertEqual(parse_schema(toy.schema_doc(toy._game("pick"))).fingerprint(), self.fp)


if __name__ == "__main__":
    unittest.main()
