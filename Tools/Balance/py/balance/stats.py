"""Thống kê dùng chung: khoảng Wilson, hồi quy logistic L2 (Newton) với sai số cluster-robust."""
from __future__ import annotations

from dataclasses import dataclass

import numpy as np

Z95 = 1.959963984540054
ELO = 400.0 / np.log(10.0)  # log-odds → điểm Elo


def wilson(k: float, n: float, z: float = Z95) -> tuple[float, float, float]:
    """Tỉ lệ k/n và khoảng tin cậy Wilson – đúng hơn khoảng Wald khi n nhỏ hoặc tỉ lệ gần 0/1."""
    if n <= 0:
        return float("nan"), float("nan"), float("nan")
    p = k / n
    d = 1 + z * z / n
    c = (p + z * z / (2 * n)) / d
    h = z * np.sqrt(p * (1 - p) / n + z * z / (4 * n * n)) / d
    return p, c - h, c + h


def sigmoid(x):
    return 0.5 * (1.0 + np.tanh(0.5 * x))  # ổn định số, không tràn exp


@dataclass
class LogitFit:
    coef: np.ndarray
    cov: np.ndarray
    names: list[str]
    n: int
    clusters: int
    loglik: float
    iterations: int

    def index(self, name: str) -> int:
        return self.names.index(name)

    def contrast(self, c: np.ndarray) -> tuple[float, float]:
        """Ước lượng và sai số chuẩn của tổ hợp tuyến tính c·β."""
        return float(c @ self.coef), float(np.sqrt(max(c @ self.cov @ c, 0.0)))

    def predict(self, X: np.ndarray) -> np.ndarray:
        return sigmoid(X @ self.coef)


def fit_logit(X: np.ndarray, y: np.ndarray, w: np.ndarray | None = None, *, l2: float = 1.0,
              penalize: np.ndarray | None = None, groups: np.ndarray | None = None,
              names: list[str] | None = None, max_iter: int = 100, tol: float = 1e-9) -> LogitFit:
    """
    Cực tiểu  −Σ wᵢ[yᵢ log pᵢ + (1−yᵢ) log(1−pᵢ)] + (λ/2) Σ_{j phạt} βⱼ²  bằng Newton + line search.

    Hiệp phương sai:
      - không có groups: H⁻¹ (xấp xỉ Laplace của posterior Gauss),
      - có groups (vd seed ván): sandwich H⁻¹ (Σ_g s_g s_gᵀ) H⁻¹ · G/(G−1) – các trận trong cùng một ván
        tương quan (cùng người chơi, cùng kho quân), coi chúng độc lập sẽ làm CI hẹp giả tạo.
    """
    n, p = X.shape
    w = np.ones(n) if w is None else np.asarray(w, float)
    pen = np.ones(p) if penalize is None else np.asarray(penalize, float)
    lam = l2 * pen
    beta = np.zeros(p)

    def objective(b):
        z = X @ b
        # log(1+e^z) ổn định: logaddexp
        nll = np.sum(w * (np.logaddexp(0.0, z) - y * z))
        return nll + 0.5 * np.sum(lam * b * b)

    f = objective(beta)
    it = 0
    for it in range(1, max_iter + 1):
        mu = sigmoid(X @ beta)
        g = X.T @ (w * (mu - y)) + lam * beta
        H = (X * (w * mu * (1 - mu))[:, None]).T @ X + np.diag(lam)
        step = np.linalg.solve(H + 1e-10 * np.eye(p), g)
        t = 1.0
        while True:
            cand = beta - t * step
            fc = objective(cand)
            if fc <= f - 1e-4 * t * (g @ step) or t < 1e-8:
                break
            t *= 0.5
        beta, f_old, f = cand, f, fc
        if abs(f_old - f) < tol * (1 + abs(f)) and np.max(np.abs(t * step)) < 1e-7:
            break

    mu = sigmoid(X @ beta)
    H = (X * (w * mu * (1 - mu))[:, None]).T @ X + np.diag(lam)
    Hinv = np.linalg.pinv(H)
    n_groups = 0
    if groups is None:
        cov = Hinv
    else:
        codes, uniq = _factorize(groups)
        n_groups = len(uniq)
        scores = X * (w * (y - mu))[:, None]
        S = np.zeros((n_groups, p))
        np.add.at(S, codes, scores)
        meat = S.T @ S * (n_groups / max(n_groups - 1, 1))
        cov = Hinv @ meat @ Hinv

    z = X @ beta
    loglik = -float(np.sum(w * (np.logaddexp(0.0, z) - y * z)))
    return LogitFit(beta, cov, names or [f"x{j}" for j in range(p)], n, n_groups, loglik, it)


def _factorize(values: np.ndarray) -> tuple[np.ndarray, np.ndarray]:
    uniq, codes = np.unique(values, return_inverse=True)
    return codes, uniq


def entropy(counts) -> float:
    c = np.asarray([v for v in counts if v > 0], float)
    if c.size == 0:
        return 0.0
    q = c / c.sum()
    return float(-(q * np.log(q)).sum())
