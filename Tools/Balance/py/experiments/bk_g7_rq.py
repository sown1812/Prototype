"""G7 – Thực nghiệm RQ2/RQ3/RQ4 trên 3 cấu hình Toy (có đáp án) → Tools/Balance/reports/bk-rq/.

  cd Tools/Balance/py && python -m experiments.bk_g7_rq [--only toy-deck] [--budget 60000] [--n-eval 3000] [--seeds 3]
  python -m experiments.bk_g7_rq --summary-only          # dựng lại README.md từ rq.json

- RQ2 (quy trách nhiệm): quanh bản gốc, thành phần bị cài lệch có được gắn nhãn không, tham số xếp đầu có đúng là tham số bị cài không.
- RQ3 (so 3 bộ tối ưu, CÙNG ngân sách số ván, 3 khối seed dev(0..2)): sai số theo ĐÁP ÁN THẬT sau chỉnh (Σβ², max|β| – lõi không
  nhìn thấy β thật), số tham số đổi, kiểm chứng holdout (A1–A7) đạt mấy/3.
- RQ4 (tổng quát): cùng một lõi, không sửa dòng nào, chạy trên cả 3 cấu hình cấu trúc khác nhau; V6/V7/V8 ở `reports/bk-validate/`.
TFT (RQ5) chạy bằng CLI: python -m balancekit balance --project ../projects/tft.toml --optimizer greedy (xem README kết quả).
"""
from __future__ import annotations

import argparse
import json
import math
import time
from pathlib import Path

import numpy as np

from balancekit.adapter import AdapterClient, Project
from balancekit.adapters import toy
from balancekit.attribute import attribute
from balancekit.optimize import OPTIMIZERS, Objective, balance
from balancekit.seeds import dev

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "reports" / "bk-rq"
GAMES = ("toy-pick", "toy-deck", "toy-ffa")


def _truth_stats(preset: str, overrides: dict) -> dict:
    b = toy.truth(preset, overrides)
    v = np.array(list(b.values()))
    return {"sq": float((v ** 2).sum()), "max": float(np.abs(v).max()), "n_bad": int((np.abs(v) >= 0.15).sum())}


def rq2(game: str, pr: Project, c: AdapterClient, n: int) -> dict:
    preset = game.split("-", 1)[1]
    s = c.schema
    kinds = (pr.settings.get("measure") or {}).get("kinds")
    theta = s.values()
    obj = Objective(c, theta, dev(0), n, kinds, pr.settings.get("labels"), None, None, lambda _: None)
    base = obj.evaluate(theta)
    attrs = attribute(s, theta, obj.measure_at, obj.base_records, base.meas, max_flagged=30, log=lambda _: None)
    g = toy._game(preset)
    planted = set(g.planted)
    planted_comps = {p.rsplit(".", 1)[0] for p in planted}
    beta = toy.truth(preset)
    detectable = {k for k in planted_comps if abs(beta[k]) >= 0.15}
    by = {a.component: a for a in attrs}
    flagged = set(by)
    tp = detectable & flagged
    top_ok = [k for k in tp if by[k].units and by[k].units[0].params and
              any(p in planted for p in by[k].units[0].params) and by[k].units[0].e > 0]
    verdicts: dict[str, int] = {}
    for a in attrs:
        verdicts[a.verdict] = verdicts.get(a.verdict, 0) + 1
    return {"game": game, "n": n, "planted_detectable": sorted(detectable), "flagged": sorted(flagged),
            "recall": len(tp) / len(detectable) if detectable else None,
            "precision": len(flagged & planted_comps) / len(flagged) if flagged else None,
            "top_param_correct": len(top_ok), "top_param_of": len(tp), "verdicts": verdicts,
            "games": obj.games}


def rq3(game: str, pr: Project, c: AdapterClient, budget: int, n_eval: int, seeds: int) -> list[dict]:
    preset = game.split("-", 1)[1]
    kinds = (pr.settings.get("measure") or {}).get("kinds")
    before = _truth_stats(preset, {})
    rows = []
    for opt in OPTIMIZERS:
        runs = []
        for k in range(seeds):
            t0 = time.perf_counter()
            r = balance(c, opt, {"budget": budget, "n_eval": n_eval, "n_holdout": 2 * n_eval}, pr.tune_kinds, kinds,
                        pr.settings.get("labels"), None, dev(k), holdout_k=k, log=lambda _: None)
            ts = _truth_stats(preset, r.proposal)
            runs.append({"seed": dev(k), "truth": ts, "params": len(r.proposal), "components": len(r.changed_components),
                         "games": r.games_used, "passed": bool(r.acceptance and r.acceptance.passed),
                         "criteria": {x.id: x.ok for x in r.acceptance.criteria} if r.acceptance else {},
                         "L": [r.L_base, r.L_best], "seconds": round(time.perf_counter() - t0, 1)})
            print(f"  {game} {opt} seed {k}: Σβ² {before['sq']:.3f} → {ts['sq']:.3f}, {len(r.proposal)} tham số, "
                  f"{'đạt' if runs[-1]['passed'] else 'trượt'}")
        rows.append({"game": game, "optimizer": opt, "before": before, "runs": runs})
    return rows


def run(game: str, budget: int, n_eval: int, seeds: int) -> dict:
    pr = Project.load(ROOT / "projects" / f"{game}.toml")
    with AdapterClient.from_project(pr) as c:
        c.describe()
        print(f"== {game} RQ2")
        a = rq2(game, pr, c, max(n_eval, 4000))
        print(f"== {game} RQ3")
        b = rq3(game, pr, c, budget, n_eval, seeds)
    return {"rq2": a, "rq3": b}


def summary(doc: dict) -> str:
    L = ["# G7 – RQ2/RQ3/RQ4 trên Toy (có đáp án)", "",
         "Lệnh: `cd Tools/Balance/py && python -m experiments.bk_g7_rq`. Đáp án thật = `toy.truth()` (log-odds β, 0 = cân bằng); lõi không nhìn thấy nó.", ""]
    L += ["## RQ2 – quy trách nhiệm", "",
          "| Cấu hình | Bị cài (β tuyệt đối ≥ 0,15) | Bắt được (recall) | Gắn nhãn đúng (precision) | Tham số xếp đầu đúng | Nguồn lệch (verdict) |",
          "|---|---|---|---|---|---|"]
    for g, d in doc.items():
        a = d["rq2"]
        fmt = lambda v: "–" if v is None else f"{v:.2f}"
        L.append(f"| `{g}` | {len(a['planted_detectable'])} | {fmt(a['recall'])} | {fmt(a['precision'])} | "
                 f"{a['top_param_correct']}/{a['top_param_of']} | {', '.join(f'{k} {v}' for k, v in a['verdicts'].items()) or '–'} |")
    L += ["", "## RQ3 – so ba bộ tối ưu, cùng ngân sách (trung bình trên các khối seed; sai số chấm bằng đáp án thật)", "",
          "| Cấu hình | Bộ tối ưu | Σβ² gốc | Σβ² sau | β lớn nhất (tuyệt đối) gốc → sau | Tham số đổi | Ván tiêu | Đạt holdout |", "|---|---|---|---|---|---|---|---|"]
    for g, d in doc.items():
        for row in d["rq3"]:
            runs, b = row["runs"], row["before"]
            sq = [r["truth"]["sq"] for r in runs]
            mx = [r["truth"]["max"] for r in runs]
            L.append(f"| `{g}` | {row['optimizer']} | {b['sq']:.3f} | {np.mean(sq):.3f} ± {np.std(sq):.3f} | "
                     f"{b['max']:.2f} → {np.mean(mx):.2f} | {np.mean([r['params'] for r in runs]):.1f} | "
                     f"{np.mean([r['games'] for r in runs]):.0f} | {sum(r['passed'] for r in runs)}/{len(runs)} |")
    L += ["", "Đọc bảng: Σβ² nhỏ hơn = gần cân bằng thật hơn (0 = hoàn hảo); `Đạt holdout` = số khối seed qua đủ A1–A7 (§5.4). Tham số đổi ít hơn = ít xáo trộn thiết kế hơn.", ""]
    return "\n".join(L)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--only")
    ap.add_argument("--budget", type=int, default=60000)
    ap.add_argument("--n-eval", type=int, default=3000)
    ap.add_argument("--seeds", type=int, default=3)
    ap.add_argument("--summary-only", action="store_true")
    a = ap.parse_args()
    OUT.mkdir(parents=True, exist_ok=True)
    f = OUT / "rq.json"
    doc = json.loads(f.read_text(encoding="utf-8")) if f.exists() else {}
    if not a.summary_only:
        for g in (a.only.split(",") if a.only else GAMES):
            doc[g] = run(g, a.budget, a.n_eval, a.seeds)
            f.write_text(json.dumps(doc, ensure_ascii=False, indent=1, default=float) + "\n", encoding="utf-8")
    (OUT / "README.md").write_text(summary({g: doc[g] for g in GAMES if g in doc}) + "\n", encoding="utf-8")
    print(OUT / "README.md")


if __name__ == "__main__":
    main()
