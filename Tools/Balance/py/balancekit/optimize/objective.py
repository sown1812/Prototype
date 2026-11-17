"""Hàm lỗi L(θ) và đánh giá có đếm ngân sách (AUTO_BALANCE.md §5.3). Không biết game nào.

L(θ) = main/ref + λ_f·feel + λ_s·sys + λ_d·drift, trong đó
  main  = Σ wᵢ·dᵢ² / Σ wᵢ, wᵢ ∝ số lượt của thành phần, dᵢ = max(|Δᵢ| − max(vùng chết, 1·sai số Δᵢ), 0)
          (Δ nhỏ hơn nhiễu đo không bị phạt – không đuổi theo nhiễu; vùng chết mặc định 2 điểm = dải "Theo dõi")
  ref   = main của bản gốc (chuẩn hoá: L = 1 ở bản gốc; sàn 1 để gốc đã cân bằng không làm thang nổ)
  feel  = Σ max(0, xấu đi − dung sai)² trên chỉ số cảm nhận (feel.py), gồm cả đa dạng
  sys   = Σ ((khoảng cách ra ngoài target − khoảng cách ở gốc)⁺ / độ rộng target)² trên chỉ số hệ thống – chỉ phạt xấu đi
  drift = Σ |tỉ lệ đổi so với gốc| trên tham số đã đổi (ưu tiên đề xuất ít đổi, đổi nhỏ)
Ngân sách tính bằng SỐ VÁN mô phỏng (mọi lần chạy: đánh giá, độ đàn hồi, …); `Objective.games` là bộ đếm.
Mọi lời gọi dùng CÙNG khối seed → L là hàm tất định của θ (CRN); kiểm chứng trên khối seed khác (holdout) nằm ở balance.py.
"""
from __future__ import annotations

import json
import math
from dataclasses import dataclass, field
from typing import Callable

from ..adapter import AdapterClient
from ..constraints import diff
from ..feel import DEFAULT_TOLERANCE, feel_penalty, feel_rows
from ..measure import Measurement, measure
from ..records import Record, read_records
from ..schema import Schema
from ..stats import Z95

DEFAULTS = {
    "deadzone": 2.0,        # điểm Δ không bị phạt
    "se_mult": 1.0,         # và/hoặc bội số sai số Δ (lấy cái lớn hơn)
    "w_feel": 20.0,
    "w_sys": 5.0,
    "w_drift": 0.02,
    "tolerance": DEFAULT_TOLERANCE,
}


class BudgetExhausted(Exception):
    pass


@dataclass
class Eval:
    theta: dict[str, float]
    L: float
    parts: dict[str, float]
    meas: Measurement
    games: int                  # tổng số ván đã tiêu tới lúc đánh giá xong


def severity(m: Measurement, deadzone: float, se_mult: float) -> dict[str, float]:
    """dᵢ của từng thành phần đủ dữ liệu (0 nếu Δ không vượt vùng chết/nhiễu)."""
    mn = m.labels["min_n"]
    out = {}
    for c in m.components:
        if c.n < mn:
            continue
        se_d = (c.hi - c.lo) / (2 * Z95)
        out[c.id] = max(abs(c.delta) - max(deadzone, se_mult * se_d), 0.0)
    return out


def main_term(m: Measurement, deadzone: float, se_mult: float) -> float:
    d = severity(m, deadzone, se_mult)
    w = {c.id: c.n for c in m.components if c.id in d}
    tot = sum(w.values())
    return sum(w[k] * d[k] ** 2 for k in d) / tot if tot else 0.0


def sys_penalty(base: dict, new: dict, tolerance: float = 0.0) -> float:
    """Chỉ phạt phần xấu đi vượt `tolerance` × độ rộng target (nhiễu đo nhỏ không bị coi là xấu đi)."""
    pen = 0.0
    for k, s in new.items():
        if s.get("group", "system") != "system" or not s.get("target") or k not in base:
            continue
        lo, hi = s["target"]
        width = max(hi - lo, 1e-9)
        v0, v1 = base[k]["value"], s["value"]
        if v0 is None or v1 is None:
            continue
        out0, out1 = max(lo - v0, v0 - hi, 0.0), max(lo - v1, v1 - hi, 0.0)
        pen += max(max(out1 - out0, 0.0) / width - tolerance, 0.0) ** 2
    return pen


class Objective:
    def __init__(self, client: AdapterClient, theta_ref: dict[str, float], seed: int, n: int, kinds: list[str] | None = None,
                 labels: dict | None = None, cfg: dict | None = None, policy: str | None = None,
                 log: Callable[[str], None] = print, base_system: dict | None = None):
        self.c = client
        self.s: Schema = client.schema
        self.theta0 = self.s.values()
        self.theta_ref = dict(theta_ref)
        self.seed, self.n = seed, n
        self.kinds, self.labels, self.policy, self.log = kinds, labels or {}, policy, log
        self.cfg = dict(DEFAULTS, **(cfg or {}))
        self.games = 0
        self.sims = 0
        self.history: list[tuple[int, float]] = []     # (ván đã tiêu, L tốt nhất tới giờ)
        self._runs: dict = {}
        self._evals: dict = {}
        self.base: Eval | None = None
        self.base_records: list[Record] | None = None
        self._ref = 1.0
        self._base_system = base_system
        self.best: Eval | None = None
        self.budget: int | None = None

    # ---- chạy mô phỏng có nhớ đệm + đếm ván
    def _key(self, overrides: dict, exclude=frozenset()):
        return (json.dumps(overrides, sort_keys=True), tuple(sorted(exclude)))

    def run(self, overrides: dict):
        k = json.dumps(overrides, sort_keys=True)
        if k not in self._runs:
            if self.budget is not None and self.games + self.n > self.budget:
                raise BudgetExhausted
            res = self.c.simulate(self.seed, self.n, overrides or None, self.policy)
            recs, err = read_records(self.s, res.records_path)
            if err:
                raise ValueError("records sai luật: " + "; ".join(err[:3]))
            if self.kinds:
                recs = [r for r in recs if r.kind in self.kinds]
            self.games += self.n
            self.sims += 1
            self._runs[k] = (recs, res.metrics)
            if len(self._runs) > 6:          # chỉ giữ vài lần chạy gần nhất (records lớn)
                self._runs.pop(next(iter(self._runs)))
        return self._runs[k]

    def measure_at(self, overrides: dict, exclude=frozenset()) -> Measurement:
        """Đo tại bộ số cho trước (dùng cho độ đàn hồi: không tính L)."""
        recs, metrics = self.run(overrides)
        return measure(self.s, recs, metrics, self.labels, exclude=set(exclude) or None)

    def can_afford(self, k: int = 1) -> bool:
        return self.budget is None or self.games + k * self.n <= self.budget

    # ---- đánh giá L
    def evaluate(self, theta: dict[str, float]) -> Eval:
        ov = diff(self.theta0, theta)
        key = json.dumps(ov, sort_keys=True)
        if key in self._evals:
            return self._evals[key]
        recs, metrics = self.run(ov)
        m = measure(self.s, recs, metrics, self.labels)
        if self.base is None:
            self.base_records = recs
        c = self.cfg
        main = main_term(m, c["deadzone"], c["se_mult"])
        if self.base is None and self._base_system is None:
            self._ref = max(main, 1.0)
            self._base_system = m.system
        rows = feel_rows(self._base_system, m.system, c["tolerance"])
        drift = sum(abs(theta[k] / self.theta_ref[k] - 1) for k in theta if self.theta_ref[k] > 0 and theta[k] != self.theta_ref[k])
        parts = {"main": main / self._ref, "feel": c["w_feel"] * feel_penalty(rows, c["tolerance"]),
                 "sys": c["w_sys"] * sys_penalty(self._base_system, m.system, c["tolerance"]), "drift": c["w_drift"] * drift}
        e = Eval(dict(theta), sum(parts.values()), parts, m, self.games)
        self._evals[key] = e
        if self.base is None:
            self.base = e
        if self.best is None or e.L < self.best.L:
            self.best = e
        self.history.append((self.games, self.best.L))
        return e
