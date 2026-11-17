"""Greedy có hãm (đường cơ sở, AUTO_BALANCE.md §5.3.1). Mỗi vòng: chọn tối đa `max_components_per_round` thành phần lệch nhất,
mỗi cái một đơn vị tham số có độ đàn hồi tin cậy lớn nhất, đổi Δp = −hãm·Δ/e (kẹp ±max_step_pct), giữ nếu L giảm ≥ min_gain
trên CÙNG seed; không giữ được thì thử nửa bước, rồi từng thành phần riêng, rồi đóng băng thành phần đó tới khi θ đổi.
Chuyển ý từ BalanceSim/AutoBalance.cs (bản SAP) – bỏ phần riêng SAP."""
from __future__ import annotations

import math
from dataclasses import dataclass, field

from ..attribute import Unit, UnitEffect, apply_unit, rank_units
from ..constraints import project
from .objective import BudgetExhausted, Eval, Objective, severity


@dataclass
class OptResult:
    name: str
    best: Eval
    evals: int
    note: str = ""
    trace: list = field(default_factory=list)   # (ván, L tốt nhất, mô tả) từng bước


def run_greedy(obj: Objective, elast: dict[str, list[UnitEffect]], damp: float = 0.6, min_gain: float = 0.005,
               max_iters: int = 12, log=print, min_step: float = 2.0) -> OptResult:
    s = obj.s
    max_step = s.limits["max_step_pct"]
    max_comp = int(s.limits["max_components_per_round"])
    cur = obj.evaluate(obj.theta_ref)
    frozen: set[str] = set()
    trace = [(obj.games, cur.L, "gốc")]
    accepted = 0

    def moves(ev: Eval, scale: float, only: str | None = None) -> tuple[dict[str, float], list[str]]:
        d = severity(ev.meas, obj.cfg["deadzone"], obj.cfg["se_mult"])
        by = ev.meas.by_id()
        order = sorted((k for k in d if d[k] > 0 and k not in frozen and k in elast and (only is None or k == only)),
                       key=lambda k: -by[k].n * d[k] ** 2)
        theta, used = dict(ev.theta), []
        for k in order:
            if len(used) >= max_comp:
                break
            for u in rank_units(elast[k]):
                if abs(u.e) < 1e-9 or abs(u.z) < 1.0:   # |z| 1–2: dùng được nhưng chưa chắc; L trên CÙNG seed là cổng kiểm cuối
                    continue
                pct = max(-max_step, min(max_step, -damp * by[k].delta / u.e)) * scale
                if abs(pct) < min_step * scale:   # bước nhỏ hơn mức đo được là khớp nhiễu: nâng lên bước tối thiểu có nghĩa
                    pct = math.copysign(min_step * scale, pct)
                step_to = apply_unit(s, theta, Unit(u.unit, k, u.params, 0), pct)
                if step_to is None:
                    continue
                trial = project(s, obj.theta_ref, step_to[0])
                if trial == project(s, obj.theta_ref, theta):   # đơn vị đã chạm giới hạn (trôi/biên) → thử đơn vị kế tiếp
                    continue
                theta = trial
                used.append(k)
                break
        return project(s, obj.theta_ref, theta), used

    for it in range(1, max_iters + 1):
        try:
            accepted_now = False
            for scale in (1.0, 0.5):
                cand, used = moves(cur, scale)
                if not used or cand == cur.theta:
                    break
                ev = obj.evaluate(cand)
                if cur.L - ev.L >= min_gain:
                    log(f"  greedy vòng {it}: đổi {len(used)} thành phần ({', '.join(used)}), L {cur.L:.3f} → {ev.L:.3f}")
                    cur, accepted_now = ev, True
                    break
            if not accepted_now:   # thử từng thành phần riêng
                _, order = moves(cur, 1.0)
                for k in order:
                    cand, used = moves(cur, 1.0, only=k)
                    if not used or cand == cur.theta:
                        frozen.add(k)
                        continue
                    ev = obj.evaluate(cand)
                    if cur.L - ev.L >= min_gain:
                        log(f"  greedy vòng {it}: đổi riêng {k}, L {cur.L:.3f} → {ev.L:.3f}")
                        cur, accepted_now = ev, True
                        break
                    frozen.add(k)
            if not accepted_now:
                log(f"  greedy dừng ở vòng {it}: không còn bước nào giảm L ≥ {min_gain}")
                break
            frozen.clear()
            accepted += 1
            trace.append((obj.games, cur.L, f"vòng {it}"))
        except BudgetExhausted:
            log("  greedy dừng: hết ngân sách")
            break
    return OptResult("greedy", cur, obj.sims, f"{accepted} vòng được giữ", trace)
