"""
B3 – số liệu cân bằng đáng tin hơn win rate thô:
  * win rate "chỉ một bên có quân" + Wilson CI (giống Summary.cs, để đối chiếu),
  * sức mạnh đã khử nhiễu = hồi quy logistic Bradley–Terry trên  φ(A) − φ(B),
    quy ra Elo so với trung bình cùng tier, tách theo dải vòng,
  * chỉ số sức khoẻ meta (hoà, đa dạng đội hình, tỉ lệ dùng).
"""
from __future__ import annotations

from collections import Counter, defaultdict

import numpy as np
import pandas as pd

from .data import A_WINS, B_WINS, BANDS, DRAW, Battle, Run, outcome_rows, round_band
from .stats import ELO, Z95, LogitFit, entropy, fit_logit, sigmoid, wilson

MIN_PRESENT = 300   # dưới mức này coi là ít mẫu
FLAG_ELO = 35.0     # ≈ 55% khi gặp quân trung bình cùng tier
LEVEL_ELO = 60.0    # lệch so với trung vị "Elo mỗi cấp" thì ghi chú
BAND_MIN = 150


# ---------- win rate thô ----------

def exclusive_winrates(battles: list[Battle], unit_ids: list[str]) -> pd.DataFrame:
    n, k = Counter(), Counter()
    for b in battles:
        if b.winner == DRAW:
            continue
        a = {u[0] for u in b.a}
        o = {u[0] for u in b.b}
        for u in a - o:
            n[u] += 1; k[u] += b.winner == A_WINS
        for u in o - a:
            n[u] += 1; k[u] += b.winner == B_WINS
    rows = []
    for u in unit_ids:
        p, lo, hi = wilson(k[u], n[u])
        rows.append({"id": u, "excl_n": n[u], "excl_wr": p, "excl_lo": lo, "excl_hi": hi})
    return pd.DataFrame(rows).set_index("id")


# ---------- Bradley–Terry ----------

def bt_design(battles: list[Battle], unit_ids: list[str]) -> tuple[np.ndarray, list[str]]:
    """
    Cột: [bias_A] + n_u (số con quân u, A − B) + lv_u (tổng (cấp−1) của u, A − B).
    bias_A hút lợi thế bên A (thứ tự kích hoạt kỹ năng A trước B) – không phạt L2.
    """
    col = {u: i for i, u in enumerate(unit_ids)}
    U = len(unit_ids)
    X = np.zeros((len(battles), 1 + 2 * U))
    X[:, 0] = 1.0
    for i, b in enumerate(battles):
        for side, sign in ((b.a, 1.0), (b.b, -1.0)):
            for uid, lvl, _, _ in side:
                j = col.get(uid)
                if j is None:
                    continue
                X[i, 1 + j] += sign
                X[i, 1 + U + j] += sign * (lvl - 1)
    names = ["bias_A"] + [f"n:{u}" for u in unit_ids] + [f"lv:{u}" for u in unit_ids]
    return X, names


def fit_bt(battles: list[Battle], unit_ids: list[str], l2: float = 2.0) -> LogitFit:
    X, names = bt_design(battles, unit_ids)
    idx, y, w = outcome_rows(battles)
    groups = np.array([battles[i].seed for i in idx])
    pen = np.ones(X.shape[1]); pen[0] = 0.0
    return fit_logit(X[idx], y, w, l2=l2, penalize=pen, groups=groups, names=names)


def presence(battles: list[Battle], unit_ids: list[str]) -> tuple[Counter, dict[str, float]]:
    """Số trận mỗi quân có mặt (mỗi bên tính 1) và (cấp − 1) trung bình của mỗi con khi ra sân."""
    c, inst, extra = Counter(), Counter(), Counter()
    for b in battles:
        for side in (b.a, b.b):
            for u in {x[0] for x in side}:
                c[u] += 1
            for uid, lvl, _, _ in side:
                inst[uid] += 1
                extra[uid] += lvl - 1
    return c, {u: extra[u] / inst[u] if inst[u] else 0.0 for u in unit_ids}


def tier_centered(fit: LogitFit, units: pd.DataFrame, freq: Counter, lvl: dict[str, float],
                  min_n: int = 1) -> pd.DataFrame:
    """
    So với trung bình (trọng số theo tần suất) các quân cùng tier – quân tier cao mạnh hơn tier 1 là đúng thiết kế.
      elo     : quân ở Lv1           c = e_u − Σ π_v e_v
      elo_eff : quân ở cấp TB thực tế c = (e_u + m_u·l_u) − Σ π_v (e_v + m_v·l_v)   ← chỉ số chính
      lv_elo  : giá trị mỗi cấp thêm (l_u), so với trung vị cùng tier
    Chuột/Khỉ kiểu "mạnh vì gộp" có elo bình thường nhưng elo_eff và lv_elo cao.
    """
    rows = []
    p = len(fit.coef)
    for u, info in units.iterrows():
        same = [v for v in units.index[units["tier"] == info["tier"]] if freq[v] >= min_n]
        if freq[u] < min_n or not same:
            rows.append({"id": u})
            continue
        tot = sum(freq[v] for v in same)
        c1, ce = np.zeros(p), np.zeros(p)
        c1[fit.index(f"n:{u}")] += 1.0
        ce[fit.index(f"n:{u}")] += 1.0
        ce[fit.index(f"lv:{u}")] += lvl[u]
        for v in same:
            pi = freq[v] / tot
            c1[fit.index(f"n:{v}")] -= pi
            ce[fit.index(f"n:{v}")] -= pi
            ce[fit.index(f"lv:{v}")] -= pi * lvl[v]
        est, se = fit.contrast(c1)
        eff, eff_se = fit.contrast(ce)
        lv, lv_se = fit.contrast(np.eye(p)[fit.index(f"lv:{u}")])
        rows.append({"id": u, "elo": est * ELO, "elo_ci": Z95 * se * ELO,
                     "elo_eff": eff * ELO, "elo_eff_ci": Z95 * eff_se * ELO, "avg_extra_lvl": lvl[u],
                     "lv_elo": lv * ELO, "lv_ci": Z95 * lv_se * ELO, "wr_vs_tier": float(sigmoid(eff))})
    return pd.DataFrame(rows).set_index("id")


# ---------- meta ----------

def usage(run: Run) -> pd.DataFrame:
    """Tỉ lệ dùng (có trên bàn ≥ 3 vòng), hạng TB khi nằm trong đội cuối, tỉ lệ về nhất."""
    P = run.players
    total = len(P)
    used, final_pl, final_n, top1 = Counter(), defaultdict(float), Counter(), Counter()
    for fielded, final, pl in zip(P["fielded"], P["final"], P["placement"]):
        for u, k in fielded.items():
            if k >= 3:
                used[u] += 1
        for u in set(final):
            final_pl[u] += pl; final_n[u] += 1; top1[u] += pl == 1
    rows = []
    for u in run.unit_ids:
        rows.append({"id": u, "pick": used[u] / total,
                     "final_place": final_pl[u] / final_n[u] if final_n[u] else np.nan,
                     "final_n": final_n[u], "top1": top1[u] / final_n[u] if final_n[u] else np.nan})
    return pd.DataFrame(rows).set_index("id")


def meta_health(run: Run) -> dict:
    B = run.battles
    draws = sum(b.winner == DRAW for b in B)
    winners = run.players[run.players["placement"] == 1]
    comps = Counter(frozenset(f) for f in winners["final"])
    # "Lõi" đội = 3 quân xuất hiện nhiều nhất trong đội thắng – nhóm theo lõi thô hơn, dễ thấy meta lặp lại.
    cores = Counter()
    for f in winners["final"]:
        top = [u for u, _ in Counter(f).most_common()]
        cores[tuple(sorted(top[:3]))] += 1
    h = entropy(comps.values())
    hc = entropy(cores.values())
    return {
        "games": int(run.players["seed"].nunique()),
        "battles": len(B),
        "draw_rate": draws / len(B),
        "avg_turns": float(np.mean([b.turns for b in B])),
        "avg_battle_round": float(np.mean([b.round for b in B])),
        "winner_comp_effective": float(np.exp(h)),
        "winner_core_effective": float(np.exp(hc)),
        "winner_top_core": [list(k) for k, _ in cores.most_common(5)],
        "winner_top_core_share": [v / max(1, len(winners)) for _, v in cores.most_common(5)],
        "agent_placement": run.players.groupby("agent")["placement"].mean().to_dict(),
    }


def tier_winrates(excl: pd.DataFrame, units: pd.DataFrame) -> dict[int, tuple[float, float, float]]:
    out = {}
    for t, grp in units.groupby("tier"):
        n = excl.loc[grp.index, "excl_n"].sum()
        k = (excl.loc[grp.index, "excl_n"] * excl.loc[grp.index, "excl_wr"].fillna(0)).sum()
        out[int(t)] = wilson(k, n)
    return out


# ---------- tổng hợp ----------

def flag(row) -> str:
    if row["present"] < MIN_PRESENT or np.isnan(row["elo_eff"]):
        return "ít mẫu"
    e, ci = row["elo_eff"], row["elo_eff_ci"]
    if e - ci > 0 and e > FLAG_ELO:
        return "MẠNH"
    if e + ci < 0 and e < -FLAG_ELO:
        return "YẾU"
    return ""


def notes(row, lv_median: float) -> str:
    out = []
    if row["present"] >= MIN_PRESENT and row["lv_elo"] - row["lv_ci"] > lv_median + LEVEL_ELO:
        out.append(f"lên cấp quá mạnh (+{row['lv_elo']:.0f} Elo/cấp)")
    if row["present"] >= MIN_PRESENT and row["lv_elo"] + row["lv_ci"] < lv_median - LEVEL_ELO:
        out.append(f"lên cấp gần như vô ích ({row['lv_elo']:+.0f} Elo/cấp)")
    ph = phase_note(row)
    if ph:
        out.append(ph)
    if row["confounded"]:
        out.append("win rate thô lệch do quân đi cùng / cấp / vòng")
    return "; ".join(out)


def phase_note(row) -> str:
    vals = {b: row.get(f"elo_{b}") for b in BANDS}
    vals = {b: v for b, v in vals.items() if v is not None and not np.isnan(v)}
    if len(vals) < 2:
        return ""
    hi_b = max(vals, key=vals.get)
    lo_b = min(vals, key=vals.get)
    if vals[hi_b] - vals[lo_b] >= 80:
        return f"mạnh vòng {hi_b}, yếu vòng {lo_b}"
    return ""


def analyze(run: Run, l2: float = 2.0, bands: bool = True) -> dict:
    ids = run.unit_ids
    excl = exclusive_winrates(run.battles, ids)
    freq, lvl = presence(run.battles, ids)
    fit = fit_bt(run.battles, ids, l2)
    table = run.units[["name", "tier", "ability", "attack", "health"]].join(excl)
    table["present"] = [freq[u] for u in table.index]
    table = table.join(tier_centered(fit, run.units, freq, lvl))

    band_fits = {}
    for band in BANDS if bands else ():
        sub = [b for b in run.battles if round_band(b.round) == band]
        if len(sub) < 2000:
            continue
        bf = fit_bt(sub, ids, l2)
        bfreq, blvl = presence(sub, ids)
        tc = tier_centered(bf, run.units, bfreq, blvl, min_n=BAND_MIN)
        table[f"elo_{band}"] = tc.get("elo_eff")
        table[f"elo_ci_{band}"] = tc.get("elo_eff_ci")
        band_fits[band] = {"battles": len(sub), "bias_A_elo": float(bf.coef[0] * ELO)}

    table = table.join(usage(run))
    table["flag"] = table.apply(flag, axis=1)
    # Win rate thô báo lệch rõ (ngoài 45–55%) nhưng mô hình khử nhiễu thì không, hoặc ngược chiều.
    excl_flag = np.where((table["excl_lo"] > 0.5) & (table["excl_wr"] > 0.55), "MẠNH",
                         np.where((table["excl_hi"] < 0.5) & (table["excl_wr"] < 0.45), "YẾU", ""))
    table["excl_flag"] = excl_flag
    table["confounded"] = (excl_flag != "") & (excl_flag != table["flag"]) & (table["flag"] != "ít mẫu")
    lv_median = float(table.loc[table["present"] >= MIN_PRESENT, "lv_elo"].median())
    table["notes"] = table.apply(notes, axis=1, lv_median=lv_median)
    table = table.sort_values(["tier", "elo_eff"], ascending=[True, False])

    bias, bias_se = fit.contrast(np.eye(len(fit.coef))[0])
    return {
        "version": run.version,
        "agents": run.agents,
        "table": table,
        "meta": meta_health(run),
        "tiers": tier_winrates(excl, run.units),
        "bt": {"loglik": fit.loglik, "n": fit.n, "clusters": fit.clusters, "iterations": fit.iterations,
               "bias_A_elo": bias * ELO, "bias_A_ci": Z95 * bias_se * ELO, "l2": l2,
               "lv_median_elo": lv_median},
        "bands": band_fits,
        "fit": fit,
    }
