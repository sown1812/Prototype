"""Thống kê của lõi: hồi quy logistic so cặp (Bradley–Terry) có phạt L2, sai số cụm, Wilson, BH. Chỉ cần numpy.

Thiết kế cho dữ liệu lớn: mỗi PHE là một hàng đặc trưng F[s]; mỗi CẶP (i, j) là một hàng hồi quy x = F[i] − F[j].
Không dựng ma trận cặp đầy đủ – tính gradient/Hessian theo khối (ván 8 người sinh 28 cặp/ván).
"""
from __future__ import annotations

import math
from dataclasses import dataclass

import numpy as np

Z95 = 1.959963984540054


def sigmoid(x):
    return 0.5 * (1.0 + np.tanh(0.5 * x))


def wilson(k: float, n: float, z: float = Z95) -> tuple[float, float, float]:
    if n <= 0:
        return float("nan"), float("nan"), float("nan")
    p = k / n
    d = 1 + z * z / n
    c = (p + z * z / (2 * n)) / d
    h = z * math.sqrt(p * (1 - p) / n + z * z / (4 * n * n)) / d
    return p, c - h, c + h


def norm_p_two_sided(z: float) -> float:
    return math.erfc(abs(z) / math.sqrt(2.0))


def benjamini_hochberg(p: list[float], q: float = 0.05) -> list[bool]:
    """Đánh dấu phép thử có ý nghĩa sau hiệu chỉnh BH (kiểm soát tỉ lệ phát hiện sai ở mức q)."""
    m = len(p)
    if m == 0:
        return []
    order = sorted(range(m), key=lambda i: p[i])
    k_max = 0
    for rank, i in enumerate(order, 1):
        if p[i] <= q * rank / m:
            k_max = rank
    sig = [False] * m
    for rank, i in enumerate(order, 1):
        sig[i] = rank <= k_max
    return sig


def entropy(counts) -> float:
    c = np.asarray([v for v in counts if v > 0], float)
    if c.size == 0:
        return 0.0
    q = c / c.sum()
    return float(-(q * np.log(q)).sum())


@dataclass
class PairFit:
    coef: np.ndarray        # [intercept, đặc trưng của F...]
    cov: np.ndarray         # hiệp phương sai (sandwich theo cụm nếu có groups)
    n_pairs: int
    n_groups: int
    iterations: int
    converged: bool

    def contrast(self, c: np.ndarray) -> tuple[float, float]:
        return float(c @ self.coef), float(math.sqrt(max(float(c @ self.cov @ c), 0.0)))


def fit_pairs(F: np.ndarray, I: np.ndarray, J: np.ndarray, y: np.ndarray, w: np.ndarray,
              groups: np.ndarray, lam: np.ndarray, *, chunk: int = 200_000, max_iter: int = 60,
              tol: float = 1e-9) -> PairFit:
    """
    P(i thắng j) = σ(b₀ + β·(F[i] − F[j])). Cực tiểu −Σ w[y log p + (1−y) log(1−p)] + ½ Σ lam·β² bằng Newton + line search.
    y ∈ [0, 1] (0,5 = hoà). lam có độ dài 1 + F.shape[1] (phần tử 0 cho hệ số chặn, thường 0).
    Hiệp phương sai: sandwich H⁻¹ (Σ_g s_g s_gᵀ) H⁻¹ · G/(G−1) theo cụm `groups` (vd seed ván).
    """
    n, p = len(I), F.shape[1] + 1
    beta = np.zeros(p)
    lam = np.asarray(lam, float)

    def blocks():
        for a in range(0, n, chunk):
            b = min(n, a + chunk)
            X = np.empty((b - a, p))
            X[:, 0] = 1.0
            np.subtract(F[I[a:b]], F[J[a:b]], out=X[:, 1:])
            yield a, b, X

    def objective(bv):
        tot = 0.0
        for a, b, X in blocks():
            z = X @ bv
            tot += float(np.sum(w[a:b] * (np.logaddexp(0.0, z) - y[a:b] * z)))
        return tot + 0.5 * float(np.sum(lam * bv * bv))

    def grad_hess(bv):
        g = lam * bv
        H = np.diag(lam).astype(float)
        for a, b, X in blocks():
            mu = sigmoid(X @ bv)
            g += X.T @ (w[a:b] * (mu - y[a:b]))
            H += (X * (w[a:b] * mu * (1 - mu))[:, None]).T @ X
        return g, H

    f = objective(beta)
    converged, it = False, 0
    for it in range(1, max_iter + 1):
        g, H = grad_hess(beta)
        step = np.linalg.solve(H + 1e-10 * np.eye(p), g)
        t = 1.0
        while True:
            cand = beta - t * step
            fc = objective(cand)
            if fc <= f - 1e-4 * t * float(g @ step) or t < 1e-8:
                break
            t *= 0.5
        beta, f_old, f = cand, f, fc
        if abs(f_old - f) < tol * (1 + abs(f)) and np.max(np.abs(t * step)) < 1e-7:
            converged = True
            break

    _, H = grad_hess(beta)
    Hinv = np.linalg.pinv(H)
    uniq, codes = np.unique(groups, return_inverse=True)
    S = np.zeros((len(uniq), p))
    for a, b, X in blocks():
        mu = sigmoid(X @ beta)
        np.add.at(S, codes[a:b], X * (w[a:b] * (y[a:b] - mu))[:, None])
    G = len(uniq)
    cov = Hinv @ (S.T @ S * (G / max(G - 1, 1))) @ Hinv
    return PairFit(beta, cov, n, G, it, converged)
