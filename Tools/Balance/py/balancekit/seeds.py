"""Quy ước seed. Ván i của một lần chạy dùng seed S + i (ADAPTER_SPEC.md mục 2), nên hai lần chạy chỉ độc lập khi
dải [S, S + N) của chúng KHÔNG chồng nhau. Mỗi khối dưới đây rộng 1.000.000 ván; mục đích khác nhau → khối khác nhau.

  dev(k)      1.000.000 + k·10⁶   (k < 3)   chọn tham số, thử nghiệm khi phát triển
  report(k)   4.000.000 + k·10⁶             số đưa vào báo cáo
  holdout(k)  100.000.000 + k·10⁶           kiểm chứng đề xuất trên dữ liệu chưa dùng khi chỉnh
"""
from __future__ import annotations

BLOCK = 1_000_000
_BASE = {"dev": 1_000_000, "report": 4_000_000, "holdout": 100_000_000}


def block(purpose: str, k: int = 0) -> int:
    if purpose not in _BASE:
        raise ValueError(f"mục đích seed phải thuộc {list(_BASE)}")
    if k < 0 or (purpose == "dev" and k >= 3):
        raise ValueError("dev chỉ có khối 0–2 (khối 3 trở đi trùng report)")
    return _BASE[purpose] + k * BLOCK


def dev(k: int = 0) -> int:
    return block("dev", k)


def report(k: int = 0) -> int:
    return block("report", k)


def holdout(k: int = 0) -> int:
    return block("holdout", k)


def overlaps(a: tuple[int, int], b: tuple[int, int]) -> bool:
    """(seed, n) của hai lần chạy có dùng chung ván nào không."""
    return a[0] < b[0] + b[1] and b[0] < a[0] + a[1]
