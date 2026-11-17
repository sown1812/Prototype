"""G4 – Quy trách nhiệm (AUTO_BALANCE.md §5.2): thành phần bị gắn nhãn OP/Yếu lệch vì ĐÂU và chỉnh THAM SỐ nào.

1. Tương quan thành phần × tag: thành phần lệch chỉ khi tag của nó bật (vd tướng mạnh nhờ tộc) → sửa tag, không sửa tướng.
2. Độ đàn hồi e = ΔΔ/Δ% của từng "đơn vị tham số" (tham số đơn, hoặc nhóm `tie` đổi cùng tỉ lệ): đổi +10% đơn vị, chạy lại CÙNG seed
   (CRN, số ngẫu nhiên chung) và đo lại Δ. Để rẻ, mỗi lượt chạy đổi đồng thời MỘT đơn vị của MỖI thành phần bị gắn nhãn (thiết kế
   nhóm: Δ của thành phần A gần như chỉ phụ thuộc tham số của A; thành phần đang bị đổi không tính vào mốc trung bình của nhóm, như V6)
   → số lượt chạy = số đơn vị nhiều nhất của một thành phần, không phải tổng số đơn vị.
Không biết game nào: chỉ đọc schema, records và một hàm `measure_at(overrides, exclude) -> Measurement` do bên gọi cấp.
"""
from __future__ import annotations

import math
from dataclasses import dataclass, field
from typing import Callable

from .constraints import diff, project
from .measure import LABEL_OP, LABEL_WEAK, Measurement
from .overrides import snap
from .schema import Schema

MeasureAt = Callable[[dict, frozenset], Measurement]
PERTURB_PCT = 10.0


# ---------------------------------------------------------------- đơn vị tham số

@dataclass(frozen=True)
class Unit:
    id: str                    # tham số đại diện (hoặc đầu nhóm tie)
    component: str
    params: tuple[str, ...]    # mọi tham số đổi cùng nhau
    power: int                 # chiều "lớn hơn → mạnh hơn" (0 = không khai báo)


def units_of(schema: Schema, comp: str, allowed: set[str] | None = None) -> list[Unit]:
    """Đơn vị chỉnh được của thành phần: tham số chưa khoá (trong `allowed` nếu có), gộp theo ràng buộc `tie`.
    Xếp đơn vị có `power` trước (có chiều rõ), rồi theo id → thứ tự tất định."""
    tie_of: dict[str, tuple[str, ...]] = {}
    for c in schema.constraints:
        if c.type == "tie":
            for pid in c.params:
                tie_of[pid] = tuple(c.params)
    seen: set[str] = set()
    out: list[Unit] = []
    for p in schema.params_of(comp):
        if p.locked or (allowed is not None and p.id not in allowed) or p.id in seen:
            continue
        group = tuple(i for i in tie_of.get(p.id, (p.id,)) if not schema.param(i).locked and (allowed is None or i in allowed))
        seen.update(group)
        out.append(Unit(group[0], comp, group, p.power))
    out.sort(key=lambda u: (u.power == 0, u.id))
    return out


def apply_unit(schema: Schema, theta: dict[str, float], unit: Unit, pct: float) -> tuple[dict[str, float], float] | None:
    """θ với đơn vị đổi `pct`% (làm tròn theo bước). Nếu bước quá thô nên không đổi gì, tăng dần tới ×3; vượt biên thì thử chiều ngược.
    Trả (θ mới, % thực tế đổi trung bình) hoặc None nếu không đổi được."""
    for sign in (1, -1):
        for mult in (1.0, 1.5, 2.0, 3.0):
            new = dict(theta)
            ratios = []
            for pid in unit.params:
                old = theta[pid]
                if old <= 0:
                    continue
                new[pid] = snap(schema, pid, old * (1 + sign * mult * pct / 100.0))
                if new[pid] != old:
                    ratios.append(new[pid] / old - 1)
            if ratios:
                return new, 100.0 * sum(ratios) / len(ratios)
    return None


# ---------------------------------------------------------------- tương tác thành phần × tag

@dataclass
class TagEffect:
    tag: str
    gamma: float          # log-odds khi tag bật (thêm vào hệ số chính)
    delta_pts: float      # điểm % tỉ lệ thắng tương ứng (xấp xỉ: 100·(σ(β_chính+γ) − σ(β_chính)))
    p: float
    n: int
    significant: bool


@dataclass
class UnitEffect:
    unit: str
    params: tuple[str, ...]
    pct: float            # % đổi thực tế
    e: float              # điểm Δ mỗi +1% (dương = tăng đơn vị làm thành phần mạnh hơn)
    z: float              # độ tin cậy của e (sai số theo hai lần đo độc lập – bảo thủ vì CRN làm chúng tương quan dương)
    reliable: bool        # |z| ≥ 2


@dataclass
class Attribution:
    component: str
    kind: str
    label: str
    delta: float
    main_delta: float | None            # Δ khi KHÔNG có tag nào của nó bật (None nếu không có phân tích tương tác)
    main_significant: bool
    tags: list[TagEffect] = field(default_factory=list)
    verdict: str = "component"          # component | tag | mixed | unknown | out_of_scope
    culprit: str | None = None          # tag chính khi verdict tag/mixed
    units: list[UnitEffect] = field(default_factory=list)
    note: str = ""


def interaction_pairs(schema: Schema, flagged: list[str], max_pairs: int = 60) -> list[tuple[str, str]]:
    """Cặp (thành phần bị gắn nhãn, tag của nó), chặn ở max_pairs (ưu tiên thành phần lệch nhiều) để mô hình không phình."""
    pairs = []
    for cid in flagged:
        pairs += [(cid, t) for t in schema.component(cid).tags]
    return pairs[:max_pairs]


def attribute_components(schema: Schema, m0: Measurement, m1: Measurement | None, flagged: list[str]) -> list[Attribution]:
    """Phán xét nguồn lệch từng thành phần. m0 = đo thường; m1 = đo có `interactions` (None → chỉ "component")."""
    s0 = m0.by_id()
    s1 = m1.by_id() if m1 else {}
    by_pair = {}
    if m1:
        for it in m1.interactions:
            by_pair.setdefault(it.component, []).append(it)
    out = []
    for cid in flagged:
        c0 = s0[cid]
        a = Attribution(cid, c0.kind, c0.label, c0.delta, None, False)
        if cid in s1 and by_pair.get(cid):
            c1 = s1[cid]
            a.main_delta = c1.delta
            a.main_significant = bool(c1.lo > 0 or c1.hi < 0)
            for it in by_pair[cid]:
                a.tags.append(TagEffect(it.tag, it.gamma, 100 * (_sig(c1.beta + it.gamma) - _sig(c1.beta)), it.p, it.n, it.significant))
            sign = 1 if c0.delta > 0 else -1
            same = [t for t in a.tags if t.significant and t.delta_pts * sign > 0]
            if same:
                a.culprit = max(same, key=lambda t: abs(t.delta_pts)).tag
            if not same:
                a.verdict = "component"        # tag bật hay không, thành phần vẫn lệch như nhau
            elif a.main_significant and c1.delta * sign >= abs(c0.delta) / 2:
                a.verdict = "mixed"            # tự lệch đáng kể và còn lệch thêm khi tag bật
            else:
                a.verdict = "tag"              # chỉ lệch khi tag bật
        elif m1 is not None and schema.component(cid).tags:
            a.verdict = "unknown"
            a.note = "không đủ dữ liệu để ước lượng tương tác"
        out.append(a)
    return out


def _sig(x: float) -> float:
    return 0.5 * (1.0 + math.tanh(0.5 * x))


# ---------------------------------------------------------------- độ đàn hồi

def elasticity(schema: Schema, theta_ref: dict[str, float], measure_at: MeasureAt, comps: list[str],
               allowed: set[str] | None = None, pct: float = PERTURB_PCT, max_units: int = 8,
               base: Measurement | None = None, log: Callable[[str], None] = lambda s: None,
               ) -> dict[str, list[UnitEffect]]:
    """Độ đàn hồi theo đơn vị tham số của các thành phần `comps` quanh θ_ref. `measure_at(overrides, exclude)` phải dùng CÙNG seed
    cho mọi lời gọi (CRN). Số lần chạy = 1 (nếu chưa có `base`) + số đơn vị nhiều nhất của một thành phần (≤ max_units)."""
    units = {c: units_of(schema, c, allowed)[:max_units] for c in comps}
    units = {c: u for c, u in units.items() if u}
    if not units:
        return {}
    if base is None:
        base = measure_at(diff(schema.values(), theta_ref), frozenset())
    b0 = base.by_id()
    result: dict[str, list[UnitEffect]] = {c: [] for c in units}
    for r in range(max(len(u) for u in units.values())):
        theta = dict(theta_ref)
        active: list[tuple[str, Unit, float]] = []
        for c, us in units.items():
            if r >= len(us):
                continue
            applied = apply_unit(schema, theta, us[r], pct)
            if applied is None:
                continue
            theta, actual = applied
            active.append((c, us[r], actual))
        if not active:
            continue
        theta = project(schema, theta_ref, theta, max_drift_pct=3.5 * pct)
        log(f"  độ đàn hồi: lượt {r + 1}, đổi {len(active)} đơn vị")
        m = measure_at(diff(schema.values(), theta), frozenset(c for c, _, _ in active))
        b1 = m.by_id()
        for c, u, actual in active:
            if abs(actual) < 1e-9:
                continue
            d = b1[c].delta - b0[c].delta
            z = (b1[c].beta - b0[c].beta) / math.hypot(b0[c].se, b1[c].se) if b0[c].se > 0 else 0.0
            result[c].append(UnitEffect(u.id, u.params, actual, d / actual, z, abs(z) >= 2.0))
    return result


def rank_units(effects: list[UnitEffect]) -> list[UnitEffect]:
    """Đơn vị tin cậy được trước, rồi theo |e| giảm dần."""
    return sorted(effects, key=lambda u: (not u.reliable, -abs(u.e)))


# ---------------------------------------------------------------- tổng hợp

def attribute(schema: Schema, theta_ref: dict[str, float], measure_at: MeasureAt, records, m0: Measurement,
              labels_flagged: tuple[str, ...] = (LABEL_OP, LABEL_WEAK), allowed: set[str] | None = None,
              max_flagged: int = 12, max_units: int = 8, max_pairs: int = 60, with_elasticity: bool = True,
              log: Callable[[str], None] = lambda s: None) -> list[Attribution]:
    """Quy trách nhiệm cho tối đa `max_flagged` thành phần bị gắn nhãn lệch nhiều nhất (m0 đo trên `records`)."""
    from .measure import measure   # tránh vòng import khi nạp

    flagged_all = sorted((c for c in m0.components if c.label in labels_flagged), key=lambda c: -abs(c.delta))
    flagged = [c.id for c in flagged_all[:max_flagged]]
    if not flagged:
        return []
    m1 = None
    pairs = interaction_pairs(schema, flagged, max_pairs)
    if pairs:
        m1 = measure(schema, records, None, m0.labels, interactions=pairs)
    out = attribute_components(schema, m0, m1, flagged)
    if with_elasticity:
        eff = elasticity(schema, theta_ref, measure_at, flagged, allowed, max_units=max_units, base=m0, log=log)
        for a in out:
            a.units = rank_units(eff.get(a.component, []))
            if not units_of(schema, a.component, allowed):
                a.verdict = "out_of_scope" if a.verdict == "component" else a.verdict
                a.note = "không có tham số nào được phép chỉnh (ngoài [tune].kinds hoặc bị khoá)"
    return out


def report_md(attrs: list[Attribution], title: str = "") -> str:
    lines = [f"# Quy trách nhiệm – {title}", ""]
    if not attrs:
        return "\n".join(lines + ["Không có thành phần OP/Yếu."]) + "\n"
    names = {"component": "chính thành phần", "tag": "tag của nó", "mixed": "cả hai", "unknown": "không rõ",
             "out_of_scope": "ngoài phạm vi chỉnh"}
    lines += ["| Thành phần | Nhãn | Δ | Δ khi không tag | Nguồn lệch | Tag thủ phạm | Tham số nên chỉnh (e = điểm Δ / +1%) |",
              "|---|---|---|---|---|---|---|"]
    for a in attrs:
        main = "–" if a.main_delta is None else f"{a.main_delta:+.1f}"
        top = [u for u in a.units if u.reliable][:3] or a.units[:1]
        ps = "; ".join(f"`{u.unit}` e={u.e:+.2f} (z {u.z:+.1f})" for u in top) or "–"
        lines.append(f"| `{a.component}` | {a.label} | {a.delta:+.1f} | {main} | {names[a.verdict]} | "
                     f"{'`' + a.culprit + '`' if a.culprit else '–'} | {ps} |")
    return "\n".join(lines) + "\n"
