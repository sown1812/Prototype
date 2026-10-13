"""Ghép kết quả B3 (metrics) + B6 (surrogate) thành report.md + report.json cho người, optimizer và LLM (B7)."""
from __future__ import annotations

import json
import math
from pathlib import Path

import numpy as np
import pandas as pd

from .data import BANDS


def _f(x, fmt="{:+.0f}", na="–"):
    if x is None or (isinstance(x, float) and math.isnan(x)):
        return na
    return fmt.format(x)


def _pct(x):
    return _f(x, "{:.1%}")


def name_of(table: pd.DataFrame, u: str) -> str:
    return table.loc[u, "name"] if u in table.index else u


def position_prefs(position: pd.DataFrame, min_slots: int = 2) -> pd.DataFrame:
    """
    Ô ưa thích: Elo theo ô, khử hai lần – trừ trung bình các ô của chính quân (bỏ sức mạnh chung của quân)
    rồi trừ trung bình mỗi ô trên mọi quân (bỏ hiệu ứng chung của ô, vd ô 4 chỉ có khi đội đủ 5 con).
    """
    if position.empty:
        return pd.DataFrame()
    piv = position.pivot(index="id", columns="slot", values="elo")
    piv = piv[piv.notna().sum(axis=1) >= min_slots]
    centered = piv.sub(piv.mean(axis=1), axis=0)
    centered = centered.sub(centered.mean(axis=0), axis=1)
    centered = centered.sub(centered.mean(axis=1), axis=0)
    out = pd.DataFrame({
        "best": centered.idxmax(axis=1), "worst": centered.idxmin(axis=1),
        "spread": centered.max(axis=1) - centered.min(axis=1),
    })
    return out.join(centered.add_prefix("s")).sort_values("spread", ascending=False)


def build_markdown(m: dict, s: dict | None) -> str:
    t: pd.DataFrame = m["table"]
    meta, bt = m["meta"], m["bt"]
    L = []
    L.append(f"# Phân tích cân bằng `{m['version']}` – {meta['games']} ván, {meta['battles']} trận, agents {','.join(m['agents'])}")
    L.append("")
    L.append("Sinh bởi `Tools/Balance/py` (B3 + B6). Chỉ số chính **Elo hiệu dụng**: quân ở cấp trung bình thực tế, "
             "so với trung bình các quân **cùng tier**, sau khi khử nhiễu quân đi cùng (hồi quy Bradley–Terry, "
             "CI 95% cluster-robust theo ván). +35 Elo ≈ 55% khi thay một quân trung bình cùng tier.")
    L.append("")

    # ---- tóm tắt ----
    strong = t[t["flag"] == "MẠNH"]
    weak = t[t["flag"] == "YẾU"]
    L.append("## Tóm tắt")
    L.append("")
    def listing(df):
        return ", ".join(f"{r['name']} (T{r['tier']}, {r['elo_eff']:+.0f})" for _, r in df.iterrows()) or "không"

    L.append(f"- **Mạnh:** {listing(strong)}")
    L.append(f"- **Yếu:** {listing(weak)}")
    conf = t[t["confounded"]]
    if len(conf):
        L.append(f"- **Win rate thô đánh giá sai** (đừng chỉnh theo bảng `summary.md` cho các quân này): "
                 + ", ".join(f"{r['name']} (thô {r['excl_wr']:.0%} → Elo {r['elo_eff']:+.0f})" for _, r in conf.iterrows()))
    lv = t[t["notes"].str.contains("lên cấp quá mạnh", na=False)]
    if len(lv):
        L.append(f"- **Mạnh nhờ gộp/lên cấp** (trung vị {bt['lv_median_elo']:+.0f} Elo/cấp): "
                 + ", ".join(f"{r['name']} ({r['lv_elo']:+.0f}/cấp)" for _, r in lv.iterrows())
                 + " → cân nhắc giảm hệ số nhân theo cấp của kỹ năng thay vì giảm chỉ số gốc.")
    L.append(f"- Hoà {meta['draw_rate']:.1%} (mục tiêu ≤ 10%) · số lượt TB/trận {meta['avg_turns']:.1f} · "
             f"lợi thế bên A {bt['bias_A_elo']:+.1f} ± {bt['bias_A_ci']:.1f} Elo")
    L.append(f"- Đa dạng đội vô địch: {meta['winner_core_effective']:.0f} \"lõi 3 quân\" hiệu dụng (exp entropy); "
             f"lõi phổ biến nhất chiếm {meta['winner_top_core_share'][0]:.1%} số ván"
             + (" ✓" if meta['winner_top_core_share'][0] < 0.15 else " ⚠ meta lặp lại"))
    tiers = " · ".join(f"T{k} {v[0]:.1%}" for k, v in m["tiers"].items())
    L.append(f"- Win rate thô theo tier: {tiers}")
    if len(meta["agent_placement"]) > 1:
        L.append("- Hạng TB theo agent: " + " · ".join(f"{a} {p:.2f}" for a, p in meta["agent_placement"].items()))
    L.append("")

    # ---- bảng quân ----
    L.append("## Sức mạnh từng quân")
    L.append("")
    L.append("| Quân | Tier | Elo hiệu dụng ± CI | Elo Lv1 | Elo/cấp | " + " | ".join(f"Vòng {b}" for b in BANDS)
             + " | Thô (chỉ 1 bên) | Dùng | Hạng TB | | Ghi chú |")
    L.append("|---|---|---|---|---|" + "---|" * len(BANDS) + "---|---|---|---|---|")
    for u, r in t.iterrows():
        bands = " | ".join(_f(r.get(f"elo_{b}")) for b in BANDS)
        L.append(f"| {r['name']} | {r['tier']} | {_f(r['elo_eff'])} ± {_f(r['elo_eff_ci'], '{:.0f}')} | {_f(r['elo'])} "
                 f"| {_f(r['lv_elo'])} | {bands} | {_pct(r['excl_wr'])} | {_pct(r['pick'])} "
                 f"| {_f(r['final_place'], '{:.2f}')} | {r['flag']} | {r['notes']} |")
    L.append("")

    if s is None:
        return "\n".join(L)

    # ---- surrogate ----
    acc = s["accuracy"]
    L.append("## Surrogate LightGBM (B6)")
    L.append("")
    L.append(f"Đánh giá trên {acc['rows_test']} dòng test (tách theo ván, không trùng ván với train). "
             "Mô hình càng hơn Bradley–Terry thì kết quả càng phụ thuộc **tương tác** (vị trí, combo, chỉ số đã buff) "
             "chứ không chỉ tổng sức mạnh từng quân.")
    L.append("")
    L.append("| Mô hình | Log-loss | AUC | Brier | ECE |")
    L.append("|---|---|---|---|---|")
    for key, label in (("lightgbm", f"LightGBM đầy đủ ({acc['trees']} cây)"), ("combo_model", "LightGBM combo (chỉ đội hình)"),
                       ("bradley_terry", "Bradley–Terry cộng tính")):
        a = acc[key]
        L.append(f"| {label} | {a['logloss']:.4f} | {a['auc']:.3f} | {a['brier']:.4f} | {a['ece']:.3f} |")
    L.append(f"| Hằng số | {acc['constant']['logloss']:.4f} | 0.500 | | |")
    L.append("")
    L.append("Đặc trưng quan trọng nhất (mean |SHAP|, gộp hai bên): "
             + ", ".join(f"`{k}` {v:.2f}" for k, v in s["importance"].head(10).items()))
    L.append("")

    def pair_rows(rows, sep):
        out = ["| Cặp | SHAP (Elo) | n trận thật | Thắng thật | BT dự đoán | Lệch ± CI | Kết luận |",
               "|---|---|---|---|---|---|---|"]
        for r in rows:
            u, v = r["pair"]
            ci = (r["lift_hi"] - r["lift_lo"]) / 2 if r["n"] else float("nan")
            out.append(f"| {name_of(t, u)} {sep} {name_of(t, v)} | {r['shap_elo']:+.0f} | {r['n']} | {_pct(r['wr'])} "
                       f"| {_pct(r['expected'])} | {_f(r['lift'] * 100 if r['n'] else float('nan'), '{:+.1f}')}"
                       f" ± {_f(ci * 100, '{:.1f}')} điểm % | {r['verdict']} |")
        return out

    L.append("### Combo cùng đội")
    L.append("")
    L.append("SHAP interaction của mô hình combo; kiểm chứng bằng dữ liệu thật: đội có đủ cả hai quân thắng nhiều/ít hơn "
             "mức Bradley–Terry (cộng tính, không biết về cặp) dự đoán bao nhiêu điểm %.")
    L.append("")
    pos = [r for r in s["synergy"] if r["shap_elo"] > 0]
    neg = [r for r in s["synergy"] if r["shap_elo"] < 0]
    L += pair_rows(pos, "+")
    L.append("")
    if neg:
        L.append("Cặp **kỵ nhau** (cùng đội lại yếu hơn tổng hai quân):")
        L.append("")
        L += pair_rows(neg, "+")
        L.append("")
    L.append("### Khắc chế (quân trái gặp quân phải)")
    L.append("")
    L += pair_rows(s["counter"], "→")
    L.append("")

    prefs = position_prefs(s["position"])
    if len(prefs):
        L.append("### Vị trí đứng (ô 0 = đầu hàng)")
        L.append("")
        L.append("Elo theo ô đã khử sức mạnh chung của quân và hiệu ứng chung của ô: dương = quân này hợp ô đó hơn các quân khác. "
                 "Chênh lệch lớn = quân phụ thuộc vị trí (cần mô tả rõ cho người chơi, hoặc bot/người đang xếp sai).")
        L.append("")
        L.append("| Quân | Ô tốt nhất | Ô tệ nhất | Chênh | " + " | ".join(f"Ô {k}" for k in range(5)) + " |")
        L.append("|---|---|---|---|" + "---|" * 5)
        for u, r in prefs.head(12).iterrows():
            cells = " | ".join(_f(r.get(f"s{k}")) for k in range(5))
            L.append(f"| {name_of(t, u)} | {int(r['best'])} | {int(r['worst'])} | {r['spread']:.0f} | {cells} |")
        L.append("")
    L.append(f"_SHAP trên {s['shap_rows']} dòng test, interaction trên {s['interaction_rows']} dòng. "
             "Mô hình đầy đủ lưu ở `surrogate_model.txt` (định dạng LightGBM, có thể dùng làm hàm đánh giá nhanh cho SearchAgent)._")
    return "\n".join(L)


def _jsonable(o):
    if isinstance(o, pd.DataFrame):
        return json.loads(o.reset_index().to_json(orient="records", force_ascii=False))
    if isinstance(o, pd.Series):
        return {str(k): _jsonable(v) for k, v in o.items()}
    if isinstance(o, dict):
        return {str(k): _jsonable(v) for k, v in o.items() if k != "fit"}
    if isinstance(o, (list, tuple)):
        return [_jsonable(v) for v in o]
    if isinstance(o, (np.floating, float)):
        return None if math.isnan(o) else float(o)
    if isinstance(o, np.integer):
        return int(o)
    return o


def write(run_dir: Path, m: dict, s: dict | None) -> Path:
    md = build_markdown(m, s)
    (run_dir / "report.md").write_text(md, encoding="utf-8")
    payload = {"metrics": m}
    if s is not None:
        payload["surrogate"] = {k: v for k, v in s.items() if k != "features"}
        payload["surrogate"]["position_prefs"] = position_prefs(s["position"])
    (run_dir / "report.json").write_text(json.dumps(_jsonable(payload), ensure_ascii=False, indent=1), encoding="utf-8")
    return run_dir / "report.md"
