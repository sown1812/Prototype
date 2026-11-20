"""Test độ phủ và kiểm tra bot (balancekit/coverage.py) trên dữ liệu tổng hợp, không cần game."""
import json
import random
import tempfile
import unittest
from pathlib import Path

from balancekit import coverage


def _write(path: Path, games: dict[int, list[list[dict]]]):
    """games: seed -> danh sách trận; mỗi trận là [x_phe0, x_phe1]."""
    with open(path, "w", encoding="utf-8") as f:
        for seed, matches in games.items():
            for m in matches:
                f.write(json.dumps({"kind": "duel", "outcome": {"winner": 0}, "seed": seed,
                                    "sides": [{"x": x, "cov": {}, "policy": "p"} for x in m]}) + "\n")


def _synthetic(seed0: int, n_games: int, boost: float = 0.0, rng_seed: int = 1):
    """8 thành phần a:0..a:7 và 3 thành phần b:0..b:2; mỗi phe chọn 3 'a' và 1 'b'. `boost` tăng xác suất chọn a:0."""
    rng = random.Random(rng_seed)
    out = {}
    for g in range(n_games):
        matches = []
        for _ in range(10):
            sides = []
            for _ in range(2):
                w = [1.0 + (boost if i == 0 else 0.0) for i in range(8)]
                picks = set()
                while len(picks) < 3:
                    picks.add(rng.choices(range(8), weights=w)[0])
                x = {f"a:{i}": 1 for i in picks}
                x[f"b:{rng.randrange(3)}"] = 1
                sides.append(x)
            matches.append(sides)
        out[seed0 + g] = matches
    return out


class CoverageTests(unittest.TestCase):
    def setUp(self):
        self.tmp = tempfile.TemporaryDirectory()
        self.dir = Path(self.tmp.name)

    def tearDown(self):
        self.tmp.cleanup()

    def test_gini_and_entropy(self):
        self.assertAlmostEqual(coverage.gini([1, 1, 1, 1]), 0.0)
        self.assertGreater(coverage.gini([0, 0, 0, 10]), 0.7)
        self.assertAlmostEqual(coverage.exp_entropy([5, 5, 5, 5]), 4.0)
        self.assertAlmostEqual(coverage.exp_entropy([10]), 1.0)

    def test_coverage_counts_and_never_seen(self):
        _write(self.dir / "r.jsonl", _synthetic(100, 20))
        kinds = {f"a:{i}": "k" for i in range(8)} | {f"b:{i}": "k" for i in range(3)} | {"a:99": "k"}
        rep = coverage.coverage_report(self.dir / "r.jsonl", kinds, min_pair=5)
        self.assertEqual(rep["sides"], 400)
        self.assertEqual(rep["games"], 20)
        self.assertEqual(rep["groups"]["a"]["components"], 9)
        self.assertEqual(rep["groups"]["a"]["never_seen"], ["a:99"])
        self.assertIn("a×a", rep["pairs"])
        self.assertEqual(rep["pairs"]["a×a"]["universe"], 9 * 8 // 2)
        self.assertGreater(rep["pairs"]["a×a"]["coverage"], 0.5)

    def test_pair_coverage_drops_with_threshold(self):
        _write(self.dir / "r.jsonl", _synthetic(100, 20))
        lo = coverage.coverage_report(self.dir / "r.jsonl", min_pair=1)["pairs"]["a×a"]["coverage"]
        hi = coverage.coverage_report(self.dir / "r.jsonl", min_pair=10_000)["pairs"]["a×a"]["coverage"]
        self.assertGreater(lo, hi)
        self.assertEqual(hi, 0.0)

    def test_paired_change_detects_planted_shift_and_not_null(self):
        _write(self.dir / "a.jsonl", _synthetic(100, 60, boost=0.0, rng_seed=1))
        _write(self.dir / "b.jsonl", _synthetic(100, 60, boost=3.0, rng_seed=2))   # a:0 được chọn nhiều hơn rõ rệt
        _write(self.dir / "c.jsonl", _synthetic(100, 60, boost=0.0, rng_seed=3))   # đối chứng: không đổi gì
        shift = coverage.paired_usage_change(self.dir / "a.jsonl", self.dir / "b.jsonl", ["a:0", "a:5"])
        null = coverage.paired_usage_change(self.dir / "a.jsonl", self.dir / "c.jsonl", ["a:0", "a:5"])
        self.assertGreater(shift["a:0"]["z"], 5)
        self.assertGreater(shift["a:0"]["diff"], 0.1)
        self.assertLess(abs(null["a:0"]["z"]), 4)

    def test_bad_lines_are_skipped(self):
        p = self.dir / "r.jsonl"
        p.write_text('{"nope": 1}\nnot json\n', encoding="utf-8")
        _write(self.dir / "ok.jsonl", _synthetic(1, 2))
        self.assertEqual(coverage.coverage_report(p)["sides"], 0)

    def test_core_has_no_game_specific_words(self):
        src = Path(coverage.__file__).read_text(encoding="utf-8").lower()
        for w in ("champion", "tft", "trait", "tướng", "tộc"):
            self.assertNotIn(w, src)


if __name__ == "__main__":
    unittest.main()
