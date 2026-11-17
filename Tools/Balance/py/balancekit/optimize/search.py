"""CMA-ES và tối ưu Bayes (GP + Expected Improvement) trên không gian đã rút gọn (AUTO_BALANCE.md §5.3.2–3). Chỉ cần numpy.

Không gian: với mỗi thành phần lệch nhất (tối đa `components`), `units_per_comp` đơn vị tham số có độ đàn hồi lớn nhất; toạ độ
x ∈ [−1, 1] ↔ nhân tham số với (1 + x·trôi tối đa) rồi `project` (mọi ràng buộc schema). Bắt đầu ở x = 0 (= bản gốc).
Thiết kế lệch so với bản đầu của tài liệu: Optuna TPE → GP + EI tự cài bằng numpy (lõi không phụ thuộc gói ngoài; cùng giao diện)."""
from __future__ import annotations

import math

import numpy as np

from ..attribute import Unit, UnitEffect, apply_unit, rank_units
from ..constraints import project
from .greedy import OptResult
from .objective import BudgetExhausted, Objective, severity


class Space:
    def __init__(self, obj: Objective, elast: dict[str, list[UnitEffect]], components: int = 8, units_per_comp: int = 2):
        s = obj.s
        self.obj = obj
        d = severity(obj.base.meas, obj.cfg["deadzone"], obj.cfg["se_mult"])
        by = obj.base.meas.by_id()
        order = sorted((k for k in d if d[k] > 0 and k in elast), key=lambda k: -by[k].n * d[k] ** 2)
        self.units: list[tuple[str, Unit]] = []
        for k in order[:components]:
            ranked = [u for u in rank_units(elast[k]) if abs(u.e) > 1e-9][:units_per_comp]
            self.units += [(k, Unit(u.unit, k, u.params, 0)) for u in ranked]
        self.dim = len(self.units)
        self.drift = s.limits["max_drift_pct"]

    def decode(self, x: np.ndarray) -> dict[str, float]:
        s, o = self.obj.s, self.obj
        theta = dict(o.theta_ref)
        for xi, (_, u) in zip(np.clip(x, -1, 1), self.units):
            if abs(xi) < 1e-9:
                continue
            r = apply_unit(s, theta, u, float(xi) * self.drift)
            if r is not None:
                theta = r[0]
        return project(s, o.theta_ref, theta)


class CMAES:
    """(μ/μ_w, λ)-CMA-ES chuẩn (Hansen), đủ cho d ≲ 30."""

    def __init__(self, dim: int, sigma0: float = 0.3, seed: int = 0, popsize: int | None = None):
        self.n = dim
        self.lam = popsize or 4 + int(3 * math.log(dim))
        self.mu = self.lam // 2
        w = np.log(self.mu + 0.5) - np.log(np.arange(1, self.mu + 1))
        self.w = w / w.sum()
        self.mueff = 1.0 / float((self.w ** 2).sum())
        n = dim
        self.cc = (4 + self.mueff / n) / (n + 4 + 2 * self.mueff / n)
        self.cs = (self.mueff + 2) / (n + self.mueff + 5)
        self.c1 = 2 / ((n + 1.3) ** 2 + self.mueff)
        self.cmu = min(1 - self.c1, 2 * (self.mueff - 2 + 1 / self.mueff) / ((n + 2) ** 2 + self.mueff))
        self.damps = 1 + 2 * max(0.0, math.sqrt((self.mueff - 1) / (n + 1)) - 1) + self.cs
        self.chi = math.sqrt(n) * (1 - 1 / (4 * n) + 1 / (21 * n * n))
        self.mean = np.zeros(n)
        self.sigma = sigma0
        self.C = np.eye(n)
        self.pc = np.zeros(n)
        self.ps = np.zeros(n)
        self.gen = 0
        self.rng = np.random.default_rng(seed)

    def ask(self) -> np.ndarray:
        vals, vecs = np.linalg.eigh(self.C)
        vals = np.maximum(vals, 1e-20)
        self._B, self._D = vecs, np.sqrt(vals)
        z = self.rng.standard_normal((self.lam, self.n))
        self._y = (z * self._D) @ self._B.T
        return self.mean + self.sigma * self._y

    def tell(self, f: np.ndarray) -> None:
        idx = np.argsort(f)[: self.mu]
        y = self._y[idx]
        yw = self.w @ y
        n = self.n
        self.mean = self.mean + self.sigma * yw
        invsqrt = self._B @ np.diag(1 / self._D) @ self._B.T
        self.ps = (1 - self.cs) * self.ps + math.sqrt(self.cs * (2 - self.cs) * self.mueff) * (invsqrt @ yw)
        self.gen += 1
        hsig = np.linalg.norm(self.ps) / math.sqrt(1 - (1 - self.cs) ** (2 * self.gen)) / self.chi < 1.4 + 2 / (n + 1)
        self.pc = (1 - self.cc) * self.pc + (math.sqrt(self.cc * (2 - self.cc) * self.mueff) * yw if hsig else 0)
        rank_mu = sum(wi * np.outer(yi, yi) for wi, yi in zip(self.w, y))
        self.C = ((1 - self.c1 - self.cmu) * self.C
                  + self.c1 * (np.outer(self.pc, self.pc) + (0 if hsig else self.cc * (2 - self.cc)) * self.C)
                  + self.cmu * rank_mu)
        self.sigma *= math.exp((self.cs / self.damps) * (np.linalg.norm(self.ps) / self.chi - 1))
        self.sigma = min(self.sigma, 1.0)


def run_cmaes(obj: Objective, space: Space, seed: int = 0, sigma0: float = 0.3, log=print) -> OptResult:
    base = obj.evaluate(obj.theta_ref)
    if space.dim == 0:
        return OptResult("cmaes", base, obj.sims, "không có thành phần để chỉnh", [(obj.games, base.L, "gốc")])
    es = CMAES(space.dim, sigma0, seed)
    trace = [(obj.games, base.L, "gốc")]
    try:
        while True:
            if not obj.can_afford(es.lam):
                log("  cmaes dừng: không đủ ngân sách cho một thế hệ nữa")
                break
            X = es.ask()
            f = np.array([obj.evaluate(space.decode(x)).L + 0.05 * float(np.abs(np.clip(x, -1, 1) - x).sum()) for x in X])
            es.tell(f)
            trace.append((obj.games, obj.best.L, f"thế hệ {es.gen}"))
            log(f"  cmaes thế hệ {es.gen}: L tốt nhất {obj.best.L:.3f}, σ {es.sigma:.2f}")
    except BudgetExhausted:
        log("  cmaes dừng: hết ngân sách")
    return OptResult("cmaes", obj.best, obj.sims, f"{es.gen} thế hệ × {es.lam}", trace)


# ---------------------------------------------------------------- Bayes (GP + EI)

def _rbf(A: np.ndarray, B: np.ndarray, ls: float) -> np.ndarray:
    d2 = ((A[:, None, :] - B[None, :, :]) ** 2).sum(-1)
    return np.exp(-0.5 * d2 / (ls * ls))


class GP:
    """GP đẳng hướng, nhân RBF, nhiễu nhỏ; chiều dài chọn bằng log-likelihood biên trên lưới."""

    def __init__(self, noise: float = 1e-4):
        self.noise = noise

    def fit(self, X: np.ndarray, y: np.ndarray):
        self.X = X
        self.mu, self.sd = float(y.mean()), float(y.std()) or 1.0
        z = (y - self.mu) / self.sd
        best = None
        for ls in (0.3, 0.5, 0.8, 1.2, 2.0):
            K = _rbf(X, X, ls) + self.noise * np.eye(len(X))
            try:
                L = np.linalg.cholesky(K)
            except np.linalg.LinAlgError:
                continue
            a = np.linalg.solve(L.T, np.linalg.solve(L, z))
            ll = -0.5 * float(z @ a) - float(np.log(np.diag(L)).sum())
            if best is None or ll > best[0]:
                best = (ll, ls, L, a)
        if best is None:
            raise np.linalg.LinAlgError("GP: không phân rã được ma trận hiệp phương sai")
        self.ls, self.L, self.alpha = best[1], best[2], best[3]
        return self

    def predict(self, Xs: np.ndarray) -> tuple[np.ndarray, np.ndarray]:
        Ks = _rbf(Xs, self.X, self.ls)
        mu = Ks @ self.alpha
        v = np.linalg.solve(self.L, Ks.T)
        var = np.maximum(1.0 - (v ** 2).sum(0), 1e-12)
        return mu * self.sd + self.mu, np.sqrt(var) * self.sd


def _ei(mu: np.ndarray, sd: np.ndarray, best: float) -> np.ndarray:
    z = (best - mu) / sd
    cdf = 0.5 * (1 + np.vectorize(math.erf)(z / math.sqrt(2)))
    pdf = np.exp(-0.5 * z * z) / math.sqrt(2 * math.pi)
    return (best - mu) * cdf + sd * pdf


def run_bayes(obj: Objective, space: Space, seed: int = 0, n_init: int | None = None, log=print) -> OptResult:
    base = obj.evaluate(obj.theta_ref)
    if space.dim == 0:
        return OptResult("bayes", base, obj.sims, "không có thành phần để chỉnh", [(obj.games, base.L, "gốc")])
    rng = np.random.default_rng(seed)
    d = space.dim
    X, y = [np.zeros(d)], [base.L]
    trace = [(obj.games, base.L, "gốc")]
    n_init = n_init or max(6, d + 2)
    try:
        for k in range(10_000):
            if not obj.can_afford(1):
                log("  bayes dừng: hết ngân sách")
                break
            if k < n_init:
                x = rng.uniform(-0.7, 0.7, d)
            else:
                gp = GP().fit(np.array(X), np.array(y))
                cand = np.vstack([rng.uniform(-1, 1, (1500, d)),
                                  np.clip(X[int(np.argmin(y))] + 0.15 * rng.standard_normal((500, d)), -1, 1)])
                mu, sd = gp.predict(cand)
                x = cand[int(np.argmax(_ei(mu, sd, min(y))))]
            e = obj.evaluate(space.decode(x))
            X.append(x)
            y.append(e.L)
            trace.append((obj.games, obj.best.L, f"lần {k + 1}"))
    except BudgetExhausted:
        log("  bayes dừng: hết ngân sách")
    return OptResult("bayes", obj.best, obj.sims, f"{len(X) - 1} lần đánh giá ({n_init} đầu ngẫu nhiên)", trace)
