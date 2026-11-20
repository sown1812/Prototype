"""Độ phủ dữ liệu và kiểm tra bot (người chơi giả) từ records.jsonl.

Hai câu hỏi, đều trả lời từ bản ghi mà không cần chạy lại mô phỏng:
  1. Bot có chạm tới mọi thành phần và mọi cặp thành phần không? (`coverage_report`)
  2. Khi một con số đổi, bot có đổi cách chọn thành phần không? (`paired_usage_change`)

Lõi không biết game nào: nhóm thành phần suy ra từ tiền tố id (phần trước dấu ':') hoặc từ schema nếu có.
Dùng độc lập: python -m balancekit.coverage coverage RECORDS [--schema schema.json] [--min-pair 30] [--out report.md]
              python -m balancekit.coverage compare A_RECORDS B_RECORDS --comps id1,id2 [--placebo A_RECORDS C_RECORDS]
"""
from __future__ import annotations

import argparse
import json
import math
import sys
from collections import Counter, defaultdict
from itertools import combinations
from pathlib import Path


def _records_path(p: str | Path) -> Path:
    p = Path(p)
    return p / "records.jsonl" if p.is_dir() else p


def iter_sides(path: str | Path):
    """Sinh (seed, {thành phần: trọng số}) cho từng phe của từng dòng hợp lệ; bỏ dòng hỏng."""
    with open(_records_path(path), encoding="utf-8") as f:
        for line in f:
            if not line.strip():
                continue
            try:
                r = json.loads(line)
                seed = int(r["seed"])
                for s in r["sides"]:
                    yield seed, {k: float(v) for k, v in s["x"].items() if v}
            except (json.JSONDecodeError, KeyError, TypeError, ValueError):
                continue


def group_of(cid: str) -> str:
    """Nhóm thành phần theo tiền tố id: 'a:b@2' -> 'a'."""
    return cid.split(":", 1)[0] if ":" in cid else cid


def gini(values: list[float]) -> float:
    """Hệ số Gini của một phân bố không âm (0 = đều, gần 1 = dồn vào ít thứ)."""
    v = sorted(x for x in values if x >= 0)
    n, s = len(v), sum(v)
    if n == 0 or s == 0:
        return 0.0
    return sum((2 * (i + 1) - n - 1) * x for i, x in enumerate(v)) / (n * s)


def exp_entropy(counts: list[int]) -> float:
    """exp(entropy): số 'cách' hiệu dụng khác nhau (1 = một cách duy nhất)."""
    t = sum(counts)
    if t <= 0:
        return 0.0
    return math.exp(-sum(c / t * math.log(c / t) for c in counts if c > 0))


def coverage_report(path: str | Path, kinds: dict[str, str] | None = None, min_pair: int = 30,
                    rare_share: float = 0.01) -> dict:
    """Thống kê độ phủ. `kinds` (id -> kind từ schema) tuỳ chọn; thiếu thì nhóm theo tiền tố id."""
    comp_n: Counter = Counter()
    pair_n: dict[tuple[str, str], Counter] = defaultdict(Counter)
    sig_n: Counter = Counter()
    seeds: set[int] = set()
    sides = 0
    for seed, x in iter_sides(path):
        sides += 1
        seeds.add(seed)
        ids = sorted(x)
        for c in ids:
            comp_n[c] += 1
        sig_n[tuple(ids)] += 1
        by_g: dict[str, list[str]] = defaultdict(list)
        for c in ids:
            by_g[group_of(c)].append(c)
        gs = sorted(by_g)
        for i, ga in enumerate(gs):
            for a, b in combinations(by_g[ga], 2):
                pair_n[(ga, ga)][(a, b)] += 1
            for gb in gs[i + 1:]:
                for a in by_g[ga]:
                    for b in by_g[gb]:
                        pair_n[(ga, gb)][(a, b)] += 1
    universe = defaultdict(set)
    for c in comp_n:
        universe[group_of(c)].add(c)
    if kinds:
        for c in kinds:
            universe[group_of(c)].add(c)
    groups = {}
    for g, ids in sorted(universe.items()):
        shares = sorted(((comp_n.get(c, 0) / sides if sides else 0.0, c) for c in ids))
        vals = [s for s, _ in shares]
        groups[g] = {
            "components": len(ids),
            "never_seen": sorted(c for s, c in shares if s == 0),
            "rare": sorted(c for s, c in shares if 0 < s < rare_share),
            "share_min": vals[0], "share_median": vals[len(vals) // 2], "share_max": vals[-1],
            "gini": gini(vals),
            "lowest": [(c, s) for s, c in shares[:5]],
        }
    pairs = {}
    for (ga, gb), cnt in sorted(pair_n.items()):
        na, nb = len(universe[ga]), len(universe[gb])
        total = na * (na - 1) // 2 if ga == gb else na * nb
        ok = sum(1 for v in cnt.values() if v >= min_pair)
        pairs[f"{ga}×{gb}"] = {"universe": total, "seen": len(cnt), "enough": ok,
                               "coverage": ok / total if total else 0.0}
    return {"sides": sides, "games": len(seeds), "groups": groups, "pairs": pairs, "min_pair": min_pair,
            "signatures": len(sig_n), "signature_exp_entropy": exp_entropy(list(sig_n.values())),
            "signature_top_share": (max(sig_n.values()) / sides) if sides else 0.0}


def _per_seed_share(path: str | Path, comps: set[str] | None = None) -> dict[int, dict[str, float]]:
    n: Counter = Counter()
    c: dict[int, Counter] = defaultdict(Counter)
    for seed, x in iter_sides(path):
        n[seed] += 1
        for k in x:
            if comps is None or k in comps:
                c[seed][k] += 1
    return {s: {k: v / n[s] for k, v in c[s].items()} | {"__n__": n[s]} for s in n}


def paired_usage_change(path_a: str | Path, path_b: str | Path, comps: list[str] | None = None) -> dict[str, dict]:
    """Đổi tỉ lệ thành phần có mặt giữa hai lần chạy CÙNG seed (ghép theo ván). Trả {id: {a, b, diff, se, z}}.
    Sai số theo cụm ván nên không tăng giả tạo vì nhiều trận trong một ván."""
    sa, sb = _per_seed_share(path_a), _per_seed_share(path_b)
    common = sorted(set(sa) & set(sb))
    ids = set(comps) if comps else {k for s in common for k in sa[s] if k != "__n__"} | {k for s in common for k in sb[s] if k != "__n__"}
    out = {}
    for c in sorted(ids):
        da = [sa[s].get(c, 0.0) for s in common]
        db = [sb[s].get(c, 0.0) for s in common]
        diffs = [y - x for x, y in zip(da, db)]
        n = len(diffs)
        if n < 2:
            continue
        m = sum(diffs) / n
        var = sum((d - m) ** 2 for d in diffs) / (n - 1)
        se = math.sqrt(var / n)
        out[c] = {"a": sum(da) / n, "b": sum(db) / n, "diff": m, "se": se, "z": (m / se) if se > 0 else 0.0, "games": n}
    return out


def format_coverage(rep: dict) -> str:
    L = [f"# Độ phủ dữ liệu", "",
         f"{rep['sides']} lượt phe, {rep['games']} ván. Đội hình khác nhau: {rep['signatures']}; "
         f"số cách hiệu dụng (exp entropy): {rep['signature_exp_entropy']:.1f}; đội hình phổ biến nhất chiếm {rep['signature_top_share']:.2%}.", "",
         "## Theo nhóm thành phần", "",
         "| Nhóm | Số thành phần | Có mặt thấp nhất | Trung vị | Cao nhất | Gini | Chưa từng thấy | Hiếm (<1%) |", "|---|---|---|---|---|---|---|---|"]
    for g, d in rep["groups"].items():
        L.append(f"| {g} | {d['components']} | {d['share_min']:.2%} | {d['share_median']:.2%} | {d['share_max']:.2%} | {d['gini']:.2f} | {len(d['never_seen'])} | {len(d['rare'])} |")
    L += ["", f"## Độ phủ cặp (cặp có ít nhất {rep['min_pair']} lần)", "", "| Loại cặp | Số cặp khả dĩ | Đã thấy | Đủ dữ liệu | Độ phủ |", "|---|---|---|---|---|"]
    for k, d in rep["pairs"].items():
        L.append(f"| {k} | {d['universe']} | {d['seen']} | {d['enough']} | {d['coverage']:.1%} |")
    for g, d in rep["groups"].items():
        if d["never_seen"] or d["rare"]:
            L += ["", f"### {g}: chưa từng thấy / hiếm", "", f"- chưa từng thấy: {', '.join(d['never_seen']) or '–'}", f"- hiếm: {', '.join(d['rare']) or '–'}"]
    return "\n".join(L) + "\n"


def main(argv: list[str] | None = None) -> int:
    ap = argparse.ArgumentParser(prog="balancekit.coverage")
    sub = ap.add_subparsers(dest="cmd", required=True)
    c = sub.add_parser("coverage")
    c.add_argument("records")
    c.add_argument("--schema")
    c.add_argument("--min-pair", type=int, default=30)
    c.add_argument("--out")
    d = sub.add_parser("compare")
    d.add_argument("a")
    d.add_argument("b")
    d.add_argument("--comps", required=True)
    d.add_argument("--placebo", nargs=2, metavar=("A", "C"), help="cặp chạy đối chứng (đổi nhỏ không liên quan) để biết nhiễu nền")
    a = ap.parse_args(argv)
    if hasattr(sys.stdout, "reconfigure"):
        sys.stdout.reconfigure(encoding="utf-8")
    if a.cmd == "coverage":
        kinds = None
        if a.schema:
            sc = json.load(open(a.schema, encoding="utf-8"))
            kinds = {x["id"]: x["kind"] for x in sc["components"]}
        txt = format_coverage(coverage_report(a.records, kinds, a.min_pair))
        if a.out:
            Path(a.out).write_text(txt, encoding="utf-8")
        print(txt)
        return 0
    comps = [x for x in a.comps.split(",") if x]
    res = paired_usage_change(a.a, a.b, comps)
    for k, v in res.items():
        print(f"{k}: {v['a']:.2%} -> {v['b']:.2%}  diff {v['diff']:+.2%} ± {v['se']:.2%}  z {v['z']:+.1f}  ({v['games']} ván)")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
