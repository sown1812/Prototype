"""Quy trình `balancekit balance`: đo gốc → quy trách nhiệm → tối ưu (greedy | cmaes | bayes) → kiểm chứng trên holdout → đề xuất.
Lõi chỉ ĐỀ XUẤT (proposal.json dùng được làm --overrides); người duyệt mới chép số vào game (AUTO_BALANCE.md §1.2, §10)."""
from __future__ import annotations

import json
import math
import time
from dataclasses import asdict, dataclass, field
from pathlib import Path
from typing import Callable

import numpy as np

from ..adapter import AdapterClient
from ..attribute import Attribution, attribute, units_of
from ..constraints import diff, project, violations
from ..feel import feel_rows, noise_tolerances
from ..measure import LABEL_OP, LABEL_WEAK, Measurement
from ..overrides import save_overrides
from ..seeds import dev, holdout
from .greedy import OptResult, run_greedy
from .objective import DEFAULTS, Objective, main_term, severity, sys_penalty
from .search import Space, run_bayes, run_cmaes

OPTIMIZERS = ("greedy", "cmaes", "bayes")
DEFAULT_CFG = {"n_eval": 600, "n_holdout": 1500, "budget": 20000, "components": 8, "units_per_comp": 2, "max_flagged": 12,
               "max_units": 8, "damp": 0.6, "min_gain": 0.005, "max_iters": 12, "sigma0": 0.3, "min_step": 2.0}


@dataclass
class Criterion:
    id: str
    text: str
    base: float | None
    new: float | None
    ok: bool


@dataclass
class Acceptance:
    passed: bool
    criteria: list[Criterion]
    noise_floor: float
    flagged_before: list[str]
    flagged_after: list[str]
    new_labels: list[str]
    remaining: list[dict]       # thành phần còn lệch + lý do (cần sửa thiết kế / ngoài phạm vi / chưa đủ ngân sách)
    feel: list = field(default_factory=list)   # FeelRow (dung sai theo nhiễu nền) dùng cho A5


@dataclass
class BalanceResult:
    game: str
    optimizer: str
    seed: int
    n_eval: int
    n_holdout: int
    budget: int
    games_used: int
    seconds: float
    theta_ref: dict
    theta_best: dict
    proposal: dict            # tham số đổi so với θ_ref (giá trị tuyệt đối)
    changed_components: list[str]
    L_base: float
    L_best: float
    parts_base: dict
    parts_best: dict
    attributions: list[Attribution]
    trace: list
    acceptance: Acceptance | None
    note: str = ""
    meas_before: Measurement | None = None     # holdout
    meas_after: Measurement | None = None
    feel: list = field(default_factory=list)
    cfg: dict = field(default_factory=dict)


def _stat(m: Measurement):
    mn = m.labels["min_n"]
    ds = [c.delta for c in m.components if c.n >= mn]
    return (max((abs(x) for x in ds), default=0.0), float(np.std(ds)) if ds else 0.0)


def accept(client: AdapterClient, theta_ref: dict, theta: dict, cfg: dict, kinds, labels, policy, k: int, allowed: set[str],
           log: Callable[[str], None]) -> tuple[Acceptance, Measurement, Measurement]:
    """Tiêu chí chấp nhận §5.4 trên seed holdout(k) (+ holdout(k+1) để đo nhiễu nền của L)."""
    s = client.schema
    ho = lambda kk: Objective(client, theta_ref, holdout(kk), cfg["n_holdout"], kinds, labels, cfg, policy, log)
    A, B = ho(k), ho(k + 1)
    ov_ref, ov_new = diff(s.values(), theta_ref), diff(s.values(), theta)
    m0, m1, mb = A.measure_at(ov_ref), A.measure_at(ov_new), B.measure_at(ov_ref)
    dz, sm = cfg["deadzone"], cfg["se_mult"]
    main0, main1, mainb = (main_term(m, dz, sm) for m in (m0, m1, mb))
    noise = abs(main0 - mainb)
    f0 = {c.id for c in m0.flagged()}
    f1 = {c.id for c in m1.flagged()}
    new = sorted(f1 - f0)
    mx0, sd0 = _stat(m0)
    mx1, sd1 = _stat(m1)
    # nhãn "mới" chỉ tính khi thành phần thật sự lệch THÊM (z của Δβ cùng chiều nhãn, |z| > 1,96); nhãn lật do nhiễu (bản gốc chạy lại trên
    # hai khối seed cũng lật vài nhãn – V3) chỉ báo cáo, không làm trượt
    a0, a1 = m0.by_id(), m1.by_id()
    real_new = []
    for cid in new:
        z = (a1[cid].beta - a0[cid].beta) / math.hypot(a0[cid].se, a1[cid].se)
        if (a1[cid].label == LABEL_OP and z > 1.96) or (a1[cid].label == LABEL_WEAK and z < -1.96):
            real_new.append(cid)
    tols = noise_tolerances(m0.system, mb.system, cfg["tolerance"])
    rows = feel_rows(m0.system, m1.system, tols)
    bad_feel = [r.id for r in rows if not r.ok]
    sysp = sys_penalty(m0.system, m1.system, cfg["tolerance"])
    # thành phần NGOÀI phạm vi chỉnh ([tune].kinds / khoá) mà gốc đã lệch: tối ưu có thể "bù" bằng cách đổi thành phần đi cùng
    # nó (vd giảm tướng hay dùng một món đồ OP) – đúng số liệu nhưng sai chỗ → không tự đạt, ghi rõ để người thiết kế quyết
    out_scope = sorted(cid for cid in f0 if not units_of(s, cid, allowed))
    crit = [
        Criterion("A1", "Số thành phần OP/Yếu giảm (hoặc gốc không có)", len(f0), len(f1), len(f1) < len(f0) or len(f0) == 0),
        Criterion("A2", f"Không có nhãn OP/Yếu mới thật sự (thành phần lệch thêm có ý nghĩa); {len(new) - len(real_new)} nhãn mới còn lại là nhiễu lật nhãn",
                  0, len(real_new), not real_new),
        Criterion("A3", "Δ lớn nhất (theo giá trị tuyệt đối) không tăng", mx0, mx1, mx1 <= mx0 + 1e-9),
        Criterion("A4", "độ lệch chuẩn Δ không tăng", sd0, sd1, sd1 <= sd0 + 1e-9),
        Criterion("A5", "chỉ số cảm nhận không xấu đi quá dung sai (≥ 10% và ≥ 1,5× nhiễu nền của chính chỉ số): " + (", ".join(bad_feel) or "không có"),
                  None, len(bad_feel), not bad_feel),
        Criterion("A6", "chỉ số hệ thống không xấu đi so với mục tiêu", 0.0, sysp, sysp == 0.0),
        Criterion("A7", "cải thiện vượt nhiễu nền (main giảm hơn mức dao động giữa hai khối seed của bản gốc)", main0, main1,
                  (main0 - main1) > noise or main0 == 0.0),
        Criterion("A8", "không có thành phần ngoài phạm vi chỉnh bị gắn nhãn OP/Yếu ở gốc (nếu có, tối ưu có thể bù sai chỗ): "
                  + (", ".join(out_scope) or "không có"), None, len(out_scope), not out_scope),
    ]
    # thành phần còn lệch sau chỉnh: lý do
    rem = []
    drift = s.limits["max_drift_pct"] / 100.0
    by1 = m1.by_id()
    for cid in sorted(f1, key=lambda c: -abs(by1[c].delta)):
        us = units_of(s, cid, allowed)
        if not us:
            reason = "ngoài phạm vi chỉnh (không có tham số được phép đổi)"
        else:
            at_limit = []
            for u in us:
                for pid in u.params:
                    p, v, v0 = s.param(pid), theta[pid], theta_ref[pid]
                    hit_drift = v0 > 0 and abs(v / v0 - 1) >= drift - p.step / max(v0, 1e-9)
                    at_limit.append(hit_drift or v <= p.min or v >= p.max)
            reason = ("cần sửa thiết kế: đã chạm giới hạn chỉnh nhưng vẫn lệch" if at_limit and all(at_limit)
                      else "chưa xử lý hết (hết ngân sách hoặc độ đàn hồi chưa đủ tin cậy)")
        rem.append({"id": cid, "label": by1[cid].label, "delta": by1[cid].delta, "reason": reason})
    acc = Acceptance(all(c.ok for c in crit), crit, noise, sorted(f0), sorted(f1), real_new, rem, rows)
    return acc, m0, m1


def balance(client: AdapterClient, optimizer: str, cfg: dict | None = None, tune_kinds: list[str] | None = None,
            kinds: list[str] | None = None, labels: dict | None = None, policy: str | None = None,
            seed: int | None = None, theta_start: dict | None = None, verify: bool = True, holdout_k: int = 0,
            log: Callable[[str], None] = print) -> BalanceResult:
    """cfg: khoá của DEFAULT_CFG + DEFAULTS (hàm lỗi). `theta_start` (V7): điểm xuất phát/"gốc" của bộ tối ưu khác θ₀ của schema."""
    if optimizer not in OPTIMIZERS:
        raise ValueError(f"optimizer phải thuộc {OPTIMIZERS}")
    c = {**DEFAULTS, **DEFAULT_CFG, **(cfg or {})}
    s = client.schema
    t0 = time.perf_counter()
    theta_ref = dict(theta_start) if theta_start else s.values()
    allowed = {p.id for p in s.tunable(tune_kinds)}
    seed = dev(0) if seed is None else seed
    obj = Objective(client, theta_ref, seed, c["n_eval"], kinds, labels, c, policy, log)
    obj.budget = c["budget"]
    log(f"[{optimizer}] đo bản gốc (seed {seed}, {c['n_eval']} ván, ngân sách {c['budget']} ván)")
    base = obj.evaluate(theta_ref)
    d = severity(base.meas, c["deadzone"], c["se_mult"])
    log(f"  gốc: {sum(1 for x in d.values() if x > 0)} thành phần lệch vượt nhiễu, L = {base.L:.3f}")

    attrs: list[Attribution] = []
    res: OptResult
    if not any(x > 0 for x in d.values()):
        res = OptResult(optimizer, base, obj.sims, "gốc đã cân bằng (không thành phần nào lệch vượt nhiễu)", [(obj.games, base.L, "gốc")])
    else:
        log("  quy trách nhiệm + độ đàn hồi …")
        attrs = attribute(s, theta_ref, obj.measure_at, obj.base_records, base.meas, allowed=allowed,
                          max_flagged=c["max_flagged"], max_units=c["max_units"], log=log)
        elast = {a.component: a.units for a in attrs if a.units}
        log(f"  đã tiêu {obj.games} ván; chạy {optimizer} …")
        if optimizer == "greedy":
            res = run_greedy(obj, elast, c["damp"], c["min_gain"], c["max_iters"], log, c["min_step"])
        else:
            sp = Space(obj, elast, c["components"], c["units_per_comp"])
            log(f"  không gian {sp.dim} chiều")
            res = (run_cmaes(obj, sp, seed % 100003, c["sigma0"], log) if optimizer == "cmaes"
                   else run_bayes(obj, sp, seed % 100003, None, log))
    best = res.best
    errs = violations(s, s.values() if theta_start is None else theta_ref, best.theta)
    if errs and theta_start is None:
        raise AssertionError("đề xuất vi phạm ràng buộc: " + "; ".join(errs[:3]))
    proposal = diff(theta_ref, best.theta)
    changed = sorted({s.param(k).component for k in proposal})
    acc = m0 = m1 = None
    if verify:
        log(f"  kiểm chứng trên holdout({holdout_k}) {c['n_holdout']} ván …")
        acc, m0, m1 = accept(client, theta_ref, best.theta, c, kinds, labels, policy, holdout_k, allowed, log)
    r = BalanceResult(s.game, optimizer, seed, c["n_eval"], c["n_holdout"], c["budget"], obj.games, time.perf_counter() - t0,
                      theta_ref, best.theta, proposal, changed, base.L, best.L, base.parts, best.parts, attrs, res.trace, acc,
                      res.note, m0, m1, acc.feel if acc else [], c)
    return r


def write_outputs(r: BalanceResult, schema, out: str | Path, extra_meta: dict | None = None) -> Path:
    out = Path(out)
    out.mkdir(parents=True, exist_ok=True)
    # proposal.json dùng được làm --overrides: chỉ tham số khác θ₀ của schema
    save_overrides(out / "proposal.json", diff(schema.values(), r.theta_best))
    doc = json.loads((out / "proposal.json").read_text(encoding="utf-8"))
    doc["meta"] = {"game": r.game, "optimizer": r.optimizer, "seed": r.seed, "n_eval": r.n_eval, "n_holdout": r.n_holdout,
                   "games_used": r.games_used, "passed": r.acceptance.passed if r.acceptance else None,
                   "changed_components": r.changed_components, **(extra_meta or {})}
    doc["changes"] = [{"param": k, "from": r.theta_ref[k], "to": v, "pct": 100 * (v / r.theta_ref[k] - 1) if r.theta_ref[k] else None}
                      for k, v in sorted(r.proposal.items())]
    (out / "proposal.json").write_text(json.dumps(doc, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    from ..report import build_doc, write_report
    d = build_doc(r, schema)
    (out / "balance.json").write_text(json.dumps(d, ensure_ascii=False, indent=1, default=float) + "\n", encoding="utf-8")
    write_report(d, out)
    return out
