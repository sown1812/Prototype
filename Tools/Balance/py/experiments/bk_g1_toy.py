"""Nghiệm thu G1 trên game Toy (có đáp án) → Tools/Balance/reports/bk-g1/.

  cd Tools/Balance/py && python -m experiments.bk_g1_toy [--n 20000]

So Δ của BalanceKit với đáp án `toy.truth()` và với tỉ lệ thắng thô (đường cơ sở RQ1). Không thuộc lõi:
lõi không biết đáp án; script này chỉ dùng để chấm lõi.
"""
from __future__ import annotations

import argparse
import json
import tempfile
import time
from pathlib import Path

import numpy as np

from balancekit.adapters import toy
from balancekit.measure import LABEL_OP, LABEL_WEAK, measure, write_outputs
from balancekit.records import read_records
from balancekit.schema import parse_schema
from balancekit.seeds import report

OUT = Path(__file__).resolve().parents[2] / "reports" / "bk-g1"


def centered_truth(g, m, beta):
    est = m.by_id()
    out = dict(beta)
    for kind in {c.kind for c in g.comps}:
        ids = [c.id for c in g.comps if c.kind == kind]
        if est[ids[0]].centered:
            u = np.array([est[i].usage for i in ids])
            mean = float((u / u.sum()) @ np.array([beta[i] for i in ids]))
            for i in ids:
                out[i] = beta[i] - mean
    return out


def wcorr(a, b, w):
    a, b, w = map(np.asarray, (a, b, w))
    a = a - np.average(a, weights=w)
    b = b - np.average(b, weights=w)
    return float(np.sum(w * a * b) / np.sqrt(np.sum(w * a * a) * np.sum(w * b * b)))


def score(preset, g, m, planted, mode, n, t_sim, t_fit) -> dict:
    t = centered_truth(g, m, toy.truth(preset))
    ok = [c for c in m.components if c.n >= m.labels["min_n"]]
    est = np.array([c.beta for c in ok])
    tru = np.array([t[c.id] for c in ok])
    se = np.array([c.se for c in ok])
    z = (est - tru) / se
    flagged = {c.id for c in m.flagged()}
    dt = {c.id: 100 * (1 / (1 + np.exp(-t[c.id])) - 0.5) for c in ok}
    should = {i for i, d in dt.items() if d > m.labels["op"] or d < m.labels["weak"]}  # đáng nhãn OP/Yếu theo đáp án
    return {"preset": preset, "mode": "co rút Bayes" if mode == "auto" else "λ = 1 (mặc định)", "n": n, "comps": len(ok),
            "corr": float(np.corrcoef(est, tru)[0, 1]), "wcorr": wcorr(est, tru, 1 / se ** 2),
            "raw": float(np.corrcoef([c.raw for c in ok], tru)[0, 1]),
            "cover": float(np.mean(np.abs(z) <= 1.96)), "rmsz": float(np.sqrt(np.mean(z ** 2))),
            "tp": len(flagged & planted), "fp": len(flagged - planted), "planted": len(planted),
            "big_missed": sorted(should - flagged), "t_sim": t_sim, "t_fit": t_fit}


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--n", type=int, default=20000)
    a = ap.parse_args()
    seed = report(0)
    rows = []
    for preset in toy.PRESETS:
        g = toy._game(preset)
        schema = parse_schema(toy.schema_doc(g))
        with tempfile.TemporaryDirectory() as d:
            t0 = time.perf_counter()
            toy.simulate(preset, seed, a.n, Path(d), None, "normal")
            t_sim = time.perf_counter() - t0
            recs, err = read_records(schema, Path(d) / "records.jsonl")
            metrics = json.loads((Path(d) / "metrics.json").read_text(encoding="utf-8"))
        assert not err, err[:3]
        planted = {pid.rsplit(".", 1)[0] for pid in g.planted}
        for mode in (1.0, "auto"):
            t0 = time.perf_counter()
            m = measure(schema, recs, metrics, l2=mode)
            t_fit = time.perf_counter() - t0
            if mode == 1.0:
                write_outputs(m, OUT / f"toy-{preset}", schema.title, {"seed": seed, "ván": a.n, "chính sách": "normal"})
            rows.append(score(preset, g, m, planted, mode, a.n, t_sim, t_fit))
            print(rows[-1])

    lines = ["# G1 – Đo sức mạnh trên game Toy (có đáp án)", "",
             f"Lệnh: `cd Tools/Balance/py && python -m experiments.bk_g1_toy --n {a.n}` · seed `report(0)` = {seed} · chính sách normal.",
             "Đáp án = `toy.truth()` (log-odds), quy về cùng mốc với ước lượng. Chỉ tính thành phần có n ≥ 300.", "",
             "| Cấu hình | Phạt L2 | Ván | Thành phần | Tương quan Δ–đáp án | (trọng số 1/se²) | Tương quan **thô**–đáp án | Độ phủ CI 95% | RMS z | Nhãn đúng / bị cài | Nhãn oan | Đáng nhãn mà bị bỏ sót | Mô phỏng / đo (giây) |",
             "|---|---|---|---|---|---|---|---|---|---|---|---|---|"]
    for r in rows:
        lines.append(f"| `{r['preset']}` | {r['mode']} | {r['n']} | {r['comps']} | {r['corr']:.3f} | {r['wcorr']:.3f} | {r['raw']:.3f} | "
                     f"{100 * r['cover']:.1f}% | {r['rmsz']:.2f} | {r['tp']} / {r['planted']} | {r['fp']} | "
                     f"{', '.join(r['big_missed']) or '–'} | {r['t_sim']:.0f} / {r['t_fit']:.1f} |")
    lines += ["", "Đọc bảng:",
              "- **RQ1:** ở `pick` (không nhiễu) thô ≈ hồi quy; ở `deck` và nhất là `ffa` (thiên lệch sống sót do tài nguyên) tỉ lệ thô"
              " gần như không nói gì về sức mạnh thật, Bradley–Terry + biến kiểm soát vẫn khớp đáp án.",
              "- Độ phủ CI ≈ 95% và RMS z ≈ 1 → ước lượng không thiên lệch, khoảng tin cậy (sai số cụm theo ván) đúng cỡ.",
              "- \"Nhãn đúng / bị cài\": thành phần bị cài lệch nhưng |Δ thật| < 5 (vd quân giá 5 +10% công) đúng ra chỉ ở mức Theo dõi.",
              "- **Ablation – co rút Bayes thực nghiệm** (`measure(l2=\"auto\")`, λ = 1/τ² ước lượng theo nhóm): chặn được nhãn oan"
              " ở mốc tag ít dữ liệu (λ = 1: `tag:t8@4`, 379 lượt, đáp án 0, bị gắn OP vì Benjamini–Hochberg nới ngưỡng khi đã có"
              " nhiều phát hiện thật) nhưng bỏ sót nhiều hơn (về mức Theo dõi), vì τ gộp cả mốc @2 và @4. Tổng thể λ = 1 cho F1 tốt"
              " hơn → mặc định; nhãn oan hiếm còn lại để tầng đồng thuận nhiều khối seed (V8, G5) chặn.",
              "- Độ phủ CI và RMS z đọc ở dòng λ = 1 (co rút cố ý kéo ước lượng về 0 nên z lệch).",
              "", "Chi tiết từng cấu hình: `toy-<cấu hình>/report.md`, số đầy đủ `measure.json`."]
    OUT.mkdir(parents=True, exist_ok=True)
    (OUT / "README.md").write_text("\n".join(lines) + "\n", encoding="utf-8")
    print(OUT / "README.md")


if __name__ == "__main__":
    main()
