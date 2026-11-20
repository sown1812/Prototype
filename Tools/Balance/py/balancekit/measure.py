"""G1 – Đo sức mạnh đã khử nhiễu (AUTO_BALANCE.md §5.1). Không biết game nào: chỉ đọc schema + records.

Mô hình Bradley–Terry so cặp:  P(phe i thắng j) = σ(b₀ + β·(x_i − x_j) + γ·(cov_i − cov_j)).
- duel: một cặp mỗi record (hoà = 0,5); ffa: mọi cặp phe khác nhau trong ván, y theo hạng, trọng số 1/(số phe − 1)
  để mỗi phe góp cỡ một lần so sánh. Sai số chuẩn theo cụm = seed ván.
- Δ của thành phần = 100·(σ(c) − 0,5) với c = β quy về mốc so sánh của nhóm `kind` (schema `kinds[].baseline`):
  "mean" = so với thành phần trung bình cùng nhóm (theo tỉ lệ dùng), "absent" = so với không có. Không khai báo thì tự quyết:
  nhóm mà mọi phe có cùng tổng trọng số (vd luôn 6 quân, 1 nhân vật) chỉ xác định được tới một hằng số → "mean"; còn lại "absent".
- Biến kiểm soát hấp thụ phần sức mạnh "đúng thiết kế" (vd giá trị đội). Hệ quả không tránh được: lệch đồng đều theo
  đúng biến kiểm soát (mọi quân đắt cùng mạnh lên) bị coi là thiết kế – ghi trong báo cáo.
"""
from __future__ import annotations

import json
import math
from dataclasses import asdict, dataclass, field
from pathlib import Path

import numpy as np

from .feel import CORE_FEEL, core_feel
from .records import Record
from .schema import Schema
from .stats import Z95, benjamini_hochberg, fit_pairs, norm_p_two_sided, sigmoid

DEFAULT_LABELS = {
    "op": 5.0,              # Δ > +5 → OP
    "op_popular": 3.0,      # Δ > +3 và tỉ lệ dùng ≥ popular_ratio × trung bình cùng kind → OP
    "popular_ratio": 2.0,
    "watch_hi": 3.0,        # +3 < Δ ≤ +5 → Theo dõi
    "watch_lo": -2.0,       # −4 ≤ Δ < −2 → Theo dõi
    "weak": -4.0,           # Δ < −4 → Yếu
    "min_n": 300,           # tối thiểu số lượt có mặt để dán nhãn
    "q": 0.05,              # mức Benjamini–Hochberg
}
LABEL_OP, LABEL_WATCH, LABEL_WEAK = "OP", "Theo dõi", "Yếu"


@dataclass
class ComponentStat:
    id: str
    kind: str
    n: int               # số lượt phe có thành phần
    usage: float         # n / tổng số phe
    beta: float          # log-odds đã quy về trung bình
    se: float
    delta: float         # điểm % tỉ lệ thắng cặp so với trung bình
    lo: float
    hi: float
    p: float
    significant: bool    # sau BH, chỉ tính thành phần có n ≥ min_n
    label: str           # OP | Theo dõi | Yếu | "" (ổn) | "ít dữ liệu"
    raw: float           # tỉ lệ thắng cặp thô (%) – đường cơ sở RQ1
    raw_top: float | None = None  # ffa: tỉ lệ nửa trên bảng xếp hạng (%)
    centered: bool = False


@dataclass
class InteractionStat:
    """Số hạng thành phần × tag: γ > 0 = thành phần mạnh hơn khi tag bật (log-odds)."""
    component: str
    tag: str
    gamma: float
    se: float
    p: float
    n: int               # số lượt phe có cả hai
    significant: bool    # sau BH, chỉ tính cặp có n ≥ min_n


@dataclass
class Measurement:
    game: str
    records: int
    pairs: int
    groups: int
    sides: int
    components: list[ComponentStat]
    covariates: dict[str, float]          # hệ số log-odds trên 1 đơn vị biến kiểm soát
    seat: float                           # hệ số chặn (lợi thế phe đứng trước)
    system: dict[str, dict]               # id → {value, target, ok}
    labels: dict = field(default_factory=lambda: dict(DEFAULT_LABELS))
    converged: bool = True
    shrink: dict = field(default_factory=dict)  # kind → {tau, lambda} khi co rút Bayes thực nghiệm
    seat_se: float = 0.0                  # sai số chuẩn của hệ số chặn (V2 công bằng ghế)
    interactions: list = field(default_factory=list)  # InteractionStat khi measure(interactions=...)
    trust: dict = field(default_factory=dict)          # trust.Trust.to_json() khi CLI gắn dấu tin cậy (rỗng = chưa xét)

    def by_id(self) -> dict[str, ComponentStat]:
        return {c.id: c for c in self.components}

    def flagged(self) -> list[ComponentStat]:
        return [c for c in self.components if c.label in (LABEL_OP, LABEL_WEAK)]

    def to_json(self) -> dict:
        return asdict(self)


def _pairs(records: list[Record], index: dict[str, int], covs: list[str]):
    """Ma trận đặc trưng theo phe + danh sách cặp (i, j, y, w, seed)."""
    nf = len(index) + len(covs)
    rows, I, J, Y, W, G = [], [], [], [], [], []
    for r in records:
        base = len(rows)
        for s in r.sides:
            f = np.zeros(nf)
            for cid, wt in s.x.items():
                f[index[cid]] = wt
            for k, cv in enumerate(covs):
                f[len(index) + k] = s.cov[cv]
            rows.append(f)
        m = len(r.sides)
        if r.kind == "duel":
            I.append(base)
            J.append(base + 1)
            Y.append(0.5 if r.winner is None else 1.0 - r.winner)
            W.append(1.0)
            G.append(r.seed)
        else:
            wt = 1.0 / (m - 1)
            for a in range(m):
                for b in range(a + 1, m):
                    ra, rb = r.ranks[a], r.ranks[b]
                    I.append(base + a)
                    J.append(base + b)
                    Y.append(1.0 if ra < rb else 0.0 if ra > rb else 0.5)
                    W.append(wt)
                    G.append(r.seed)
    F = np.vstack(rows) if rows else np.zeros((0, nf))
    return F, np.array(I), np.array(J), np.array(Y, float), np.array(W, float), np.array(G)


def _label(delta: float, sig: bool, n: int, usage: float, mean_usage: float, L: dict) -> str:
    if n < L["min_n"]:
        return "ít dữ liệu"
    if not sig:
        return ""
    popular = mean_usage > 0 and usage >= L["popular_ratio"] * mean_usage
    if delta > L["op"] or (delta > L["op_popular"] and popular):
        return LABEL_OP
    if delta < L["weak"]:
        return LABEL_WEAK
    if delta > L["watch_hi"] or delta < L["watch_lo"]:
        return LABEL_WATCH
    return ""


def measure(schema: Schema, records: list[Record], adapter_metrics: dict | None = None,
            labels: dict | None = None, l2: float | str = 1.0, exclude: set[str] | None = None,
            interactions: list[tuple[str, str]] | None = None) -> Measurement:
    """l2 mặc định 1.0 (phạt nhẹ, chỉ để xác định nhóm có tổng cố định). Trên game kiểm thử có đáp án cho F1 nhãn tốt nhất
    (reports/bk-g1: 15 đúng, 1 oan, 0 bỏ sót trên 3 cấu hình); nhãn oan hiếm còn lại bị chặn ở tầng đồng thuận nhiều seed.
    l2 = "auto": co rút Bayes thực nghiệm – lần 1 phạt nhẹ, ước lượng độ phân tán thật τ² của từng `kind`
    (τ² = trung bình β̂² − trung bình se², trên thành phần đủ dữ liệu), lần 2 phạt λ = 1/τ². Thành phần ít dữ liệu
    bị kéo về 0 theo đúng mức thiếu thông tin (chặn nhãn oan do nhiễu); thành phần nhiều dữ liệu gần như không đổi.
    exclude: thành phần không tính vào mốc "trung bình cùng nhóm" (V6: thành phần bị cài lệch không được kéo mốc của
    các thành phần khác).
    interactions: danh sách (thành phần, tag) thêm số hạng x_thành phần·x_tag vào mô hình (G4, §5.2). Khi đó Δ của thành phần là
    sức mạnh KHI KHÔNG có tag đó (tag bật = Δ + số hạng tương tác), kết quả ở `Measurement.interactions`."""
    L = dict(DEFAULT_LABELS, **(labels or {}))
    comp_ids = [c.id for c in schema.components]
    index = {c: k for k, c in enumerate(comp_ids)}
    covs = list(schema.covariates)
    F, I, J, Y, W, G = _pairs(records, index, covs)
    if len(I) == 0:
        raise ValueError("không có cặp nào để đo")
    inter = [(c, t) for c, t in (interactions or []) if c in index and t in index]
    if inter:   # cột chỉ báo "có cả hai" nằm sau biến kiểm soát
        extra = np.stack([((F[:, index[c]] > 0) & (F[:, index[t]] > 0)).astype(float) for c, t in inter], axis=1)
        F = np.hstack([F, extra])

    # chuẩn hoá biến kiểm soát cho ổn định số (hệ số quy lại đơn vị gốc khi báo cáo)
    nc = len(comp_ids)
    nk = len(covs)
    mu_cov = F[:, nc:nc + nk].mean(axis=0) if covs else np.zeros(0)
    sd_cov = F[:, nc:nc + nk].std(axis=0) if covs else np.zeros(0)
    sd_cov[sd_cov == 0] = 1.0
    if covs:
        F[:, nc:nc + nk] = (F[:, nc:nc + nk] - mu_cov) / sd_cov

    # quy về trung bình trong nhóm kind có tổng trọng số cố định mỗi phe
    kinds: dict[str, list[int]] = {}
    for c in schema.components:
        kinds.setdefault(c.kind, []).append(index[c.id])
    p_all = 1 + nc + nk + len(inter)
    contrasts = {}
    centered_kind = {}
    for kind, idx in kinds.items():
        tot = F[:, idx].sum(axis=1)
        const = bool(tot.mean() > 0 and tot.std() <= 1e-9 * max(tot.mean(), 1.0))
        const = {"mean": True, "absent": False}.get(schema.baselines.get(kind), const)
        centered_kind[kind] = const
        use = F[:, idx].sum(axis=0)
        if exclude:
            use = use * np.array([comp_ids[k] not in exclude for k in idx])
        pi = use / use.sum() if use.sum() > 0 else np.zeros(len(idx))
        for k in idx:
            c = np.zeros(p_all)
            c[1 + k] = 1.0
            if const:
                c[[1 + j for j in idx]] -= pi
            contrasts[comp_ids[k]] = c

    count = (F[:, :nc] > 0).sum(axis=0)
    shrink: dict[str, dict] = {}
    if l2 == "auto":
        fit = fit_pairs(F, I, J, Y, W, G, np.concatenate([[0.0], np.ones(nc), np.zeros(nk), np.ones(len(inter))]))
        lam_c = np.ones(nc)
        for kind, idx in kinds.items():
            ok = [k for k in idx if count[k] >= L["min_n"]]
            if len(ok) < 3:
                continue
            est = np.array([fit.contrast(contrasts[comp_ids[k]]) for k in ok])
            tau2 = max(float(np.mean(est[:, 0] ** 2) - np.mean(est[:, 1] ** 2)), 0.02 ** 2)
            lam_c[idx] = 1.0 / tau2
            shrink[kind] = {"tau": math.sqrt(tau2), "lambda": 1.0 / tau2}
        fit = fit_pairs(F, I, J, Y, W, G, np.concatenate([[0.0], lam_c, np.zeros(nk), np.ones(len(inter))]))
    else:
        fit = fit_pairs(F, I, J, Y, W, G, np.concatenate([[0.0], np.full(nc, float(l2)), np.zeros(nk), np.full(len(inter), float(l2))]))

    # có mặt, tỉ lệ thắng cặp thô
    present = F[:, :nc] > 0
    n_sides = len(F)
    win_w = np.zeros(nc)
    tot_w = np.zeros(nc)
    for side_idx, score in ((I, Y), (J, 1.0 - Y)):
        pm = present[side_idx]
        win_w += (pm * (W * score)[:, None]).sum(axis=0)
        tot_w += (pm * W[:, None]).sum(axis=0)
    raw = np.where(tot_w > 0, 100 * win_w / np.maximum(tot_w, 1e-12), np.nan)

    raw_top = None
    if any(r.kind == "ffa" for r in records):
        top = np.zeros(nc)
        app = np.zeros(nc)
        pos = 0
        for r in records:
            m = len(r.sides)
            for k in range(m):
                if r.kind == "ffa":
                    app += present[pos + k]
                    if r.ranks[k] <= m / 2:
                        top += present[pos + k]
            pos += m
        raw_top = np.where(app > 0, 100 * top / np.maximum(app, 1), np.nan)

    stats = []
    for comp in schema.components:
        k = index[comp.id]
        b, se = fit.contrast(contrasts[comp.id])
        z = b / se if se > 0 else 0.0
        stats.append(dict(id=comp.id, kind=comp.kind, n=int(count[k]), usage=float(count[k] / n_sides), beta=b, se=se,
                          delta=100 * (float(sigmoid(b)) - 0.5), lo=100 * (float(sigmoid(b - Z95 * se)) - 0.5),
                          hi=100 * (float(sigmoid(b + Z95 * se)) - 0.5), p=norm_p_two_sided(z) if se > 0 else 1.0,
                          raw=float(raw[k]), raw_top=None if raw_top is None else float(raw_top[k]),
                          centered=centered_kind[comp.kind]))
    testable = [s for s in stats if s["n"] >= L["min_n"]]
    sig = benjamini_hochberg([s["p"] for s in testable], L["q"])
    for s, flag in zip(testable, sig):
        s["significant"] = flag
    mean_usage = {kd: float(np.mean([s["usage"] for s in stats if s["kind"] == kd])) for kd in kinds}
    out = []
    for s in stats:
        s.setdefault("significant", False)
        s["label"] = _label(s["delta"], s["significant"], s["n"], s["usage"], mean_usage[s["kind"]], L)
        out.append(ComponentStat(**s))

    system = {}
    declared = {m.id: m for m in schema.metrics}
    for mid, v in ((adapter_metrics or {}).get("metrics") or {}).items():
        d = declared.get(mid)
        tg = d.target if d else None
        system[mid] = {"value": v, "target": list(tg) if tg else None,
                       "ok": None if (tg is None or v is None) else bool(tg[0] <= v <= tg[1]),
                       "group": d.group if d else "system", "better": d.better if d else None, "label": d.label if d else mid}
    for mid, v in core_feel(schema, records, out).items():   # chỉ số cảm nhận do lõi tính từ records
        if v is None or (isinstance(v, float) and math.isnan(v)):
            continue
        system[mid] = {"value": v, "target": None, "ok": None, "group": "feel", "better": CORE_FEEL[mid][1],
                       "label": CORE_FEEL[mid][0]}

    cov_coef = {cv: float(fit.coef[1 + nc + k] / sd_cov[k]) for k, cv in enumerate(covs)}
    istats: list[InteractionStat] = []
    for k, (c, t) in enumerate(inter):
        g, gse = fit.contrast(np.eye(p_all)[1 + nc + nk + k])
        istats.append(InteractionStat(c, t, g, gse, norm_p_two_sided(g / gse) if gse > 0 else 1.0,
                                      int(F[:, nc + nk + k].sum()), False))
    testable_i = [i for i in istats if i.n >= L["min_n"]]
    for i, flag in zip(testable_i, benjamini_hochberg([i.p for i in testable_i], L["q"])):
        i.significant = flag
    return Measurement(schema.game, len(records), fit.n_pairs, fit.n_groups, n_sides, out, cov_coef,
                       float(fit.coef[0]), system, L, fit.converged, shrink,
                       fit.contrast(np.eye(p_all)[0])[1], istats)


# ---------------------------------------------------------------- báo cáo

def _f(v, nd=1):
    return "–" if v is None or (isinstance(v, float) and math.isnan(v)) else f"{v:+.{nd}f}" if nd >= 0 else str(v)


def report_md(m: Measurement, title: str = "", meta: dict | None = None) -> str:
    L = m.labels
    lines = [f"# Đo sức mạnh – {title or m.game}", ""]
    tr = m.trust or {}
    if tr:
        if tr.get("ok"):
            lines += [f"**Tin được** – game đã qua kiểm định bắt buộc (nguồn `{tr.get('source')}`). Nhãn chỉ tin được ở nhóm đã kiểm "
                      f"bằng cài lệch (V6): {', '.join(tr.get('kinds_ok') or []) or 'không'}; nhóm khác ghi \"chưa kiểm\".", ""]
        else:
            lines += ["**CHƯA TIN ĐƯỢC** – " + "; ".join(tr.get("reasons") or []) + ". Nhãn dưới đây chỉ để tham khảo.", ""]
    if meta:
        lines.append(" · ".join(f"{k}: {v}" for k, v in meta.items()))
        lines.append("")
    lines += [f"{m.records} record, {m.groups} ván (cụm), {m.pairs} cặp so sánh, {m.sides} lượt phe. "
              f"Hội tụ: {'có' if m.converged else '**KHÔNG**'}. Lợi thế phe đứng trước (log-odds): {m.seat:+.3f}.", ""]
    if m.shrink:
        lines.append("Co rút Bayes thực nghiệm (độ phân tán thật τ ước lượng theo nhóm, log-odds): "
                     + ", ".join(f"{k} τ={v['tau']:.3f}" for k, v in m.shrink.items()))
        lines.append("")
    if m.covariates:
        lines.append("Biến kiểm soát (log-odds mỗi đơn vị): " + ", ".join(f"`{k}` {v:+.3f}" for k, v in m.covariates.items()))
        lines.append("")
    lines += ["Δ = điểm % tỉ lệ thắng cặp so với thành phần trung bình, cùng biến kiểm soát. Thô = tỉ lệ thắng cặp không kiểm soát − 50.",
              f"Nhãn: OP Δ > {L['op']:+g} (hoặc > {L['op_popular']:+g} khi dùng ≥ {L['popular_ratio']:g}× TB) · "
              f"Yếu Δ < {L['weak']:+g} · cần n ≥ {L['min_n']} và có ý nghĩa sau BH (q = {L['q']}).", ""]
    flagged = sorted(m.flagged(), key=lambda c: -abs(c.delta))
    lines.append(f"## Bị gắn nhãn ({len(flagged)})")
    lines.append("")
    if flagged:
        def checked(c):
            if not tr:
                return "–"
            return "có" if tr.get("ok") and c.kind in (tr.get("kinds_ok") or []) else "**chưa kiểm**"
        lines += ["| Thành phần | Nhãn | Δ | CI 95% | Thô | n | Tin được |", "|---|---|---|---|---|---|---|"]
        lines += [f"| `{c.id}` | **{c.label}** | {c.delta:+.1f} | [{c.lo:+.1f}, {c.hi:+.1f}] | {c.raw - 50:+.1f} | {c.n} | {checked(c)} |"
                  for c in flagged]
    else:
        lines.append("Không có thành phần OP/Yếu.")
    lines += ["", "## Chỉ số hệ thống", "", "| Chỉ số | Giá trị | Mục tiêu | Đạt |", "|---|---|---|---|"]
    for k, s in m.system.items():
        if s.get("group") == "feel":
            continue
        v = s["value"]
        lines.append(f"| `{k}` | {'–' if v is None else f'{v:.3f}'} | {s['target'] or '–'} | "
                     f"{'–' if s['ok'] is None else ('có' if s['ok'] else '**không**')} |")
    feel = {k: s for k, s in m.system.items() if s.get("group") == "feel"}
    if feel:
        arrow = {"higher": "↑ cao hơn tốt", "lower": "↓ thấp hơn tốt", None: "–"}
        lines += ["", "## Chỉ số cảm nhận (proxy, chưa thay được chơi thử)", "",
                  "| Chỉ số | Ý nghĩa | Giá trị | Chiều tốt | Mục tiêu |", "|---|---|---|---|---|"]
        for k, s in feel.items():
            v = s["value"]
            lines.append(f"| `{k}` | {s.get('label', k)} | {'–' if v is None else f'{v:.3f}'} | {arrow.get(s.get('better'), '–')} | "
                         f"{s['target'] or 'không xấu đi so với gốc'} |")
    has_top = any(c.raw_top is not None for c in m.components)
    lines += ["", "## Mọi thành phần", ""]
    head = "| Thành phần | kind | n | Dùng % | Δ | CI 95% | p | Thô |" + (" Nửa trên % |" if has_top else "") + " Nhãn |"
    lines += [head, "|" + "---|" * (head.count("|") - 1)]
    for c in sorted(m.components, key=lambda c: (c.kind, -c.delta)):
        row = (f"| `{c.id}` | {c.kind} | {c.n} | {100 * c.usage:.1f} | {c.delta:+.1f} | [{c.lo:+.1f}, {c.hi:+.1f}] | "
               f"{c.p:.3g} | {c.raw - 50:+.1f} |")
        if has_top:
            row += f" {'–' if c.raw_top is None else f'{c.raw_top:.1f}'} |"
        lines.append(row + f" {c.label} |")
    centered = sorted({c.kind for c in m.components if c.centered})
    if centered:
        lines += ["", f"Nhóm quy về trung bình (mỗi phe luôn cùng tổng trọng số): {', '.join(centered)}. "
                      "Lệch đồng đều theo biến kiểm soát được coi là đúng thiết kế."]
    return "\n".join(lines) + "\n"


def write_outputs(m: Measurement, out: str | Path, title: str = "", meta: dict | None = None) -> Path:
    out = Path(out)
    out.mkdir(parents=True, exist_ok=True)
    (out / "report.md").write_text(report_md(m, title, meta), encoding="utf-8")
    (out / "measure.json").write_text(json.dumps(m.to_json(), ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    return out
