"""Ràng buộc khai báo trong schema (ADAPTER_SPEC.md §3) áp lên một bộ số θ: biên, bước làm tròn, khoá, tổng trôi tối đa,
`tie` (đổi cùng tỉ lệ), `order` (giữ thứ tự). Bộ tối ưu nào cũng chỉ đề xuất qua `project`, nên mọi đề xuất hợp lệ theo định nghĩa.
Không biết game nào."""
from __future__ import annotations

from .schema import Schema


def _pav(values: list[float]) -> list[float]:
    """Hồi quy đẳng hướng (không giảm) bằng pool-adjacent-violators: điểm gần nhất thoả thứ tự."""
    blocks: list[list[float]] = []   # [tổng, số phần tử]
    for v in values:
        blocks.append([v, 1])
        while len(blocks) > 1 and blocks[-2][0] / blocks[-2][1] > blocks[-1][0] / blocks[-1][1]:
            s, c = blocks.pop()
            blocks[-1][0] += s
            blocks[-1][1] += c
    out: list[float] = []
    for s, c in blocks:
        out += [s / c] * c
    return out


def _snap(schema: Schema, pid: str, v: float) -> float:
    p = schema.param(pid)
    v = round(v / p.step) * p.step
    return float(round(min(max(v, p.min), p.max), 10))


def project(schema: Schema, theta0: dict[str, float], theta: dict[str, float], max_drift_pct: float | None = None) -> dict[str, float]:
    """Đưa θ về miền hợp lệ quanh θ₀: khoá → giữ nguyên; kẹp trong [min, max] và ±max_drift_pct so với θ₀; `tie` → cùng tỉ lệ
    (trung bình tỉ lệ của nhóm); `order` → đơn điệu không giảm (PAV); cuối cùng làm tròn theo bước. Hai lượt vì các ràng buộc
    có thể đẩy nhau. Làm tròn có thể làm tie lệch nhẹ (< 1 bước) và luôn kết thúc bằng kẹp biên nên không vượt biên."""
    drift = (schema.limits["max_drift_pct"] if max_drift_pct is None else max_drift_pct) / 100.0
    th = dict(theta0)
    th.update({k: float(v) for k, v in theta.items()})
    for _ in range(2):
        for p in schema.params:
            if p.locked:
                th[p.id] = theta0[p.id]
                continue
            lo, hi = p.min, p.max
            if theta0[p.id] > 0:
                lo, hi = max(lo, theta0[p.id] * (1 - drift)), min(hi, theta0[p.id] * (1 + drift))
            th[p.id] = min(max(th[p.id], lo), hi)
        for c in schema.constraints:
            ids = [i for i in c.params if not schema.param(i).locked]
            if c.type == "tie" and len(ids) > 1:
                ratio = sum(th[i] / theta0[i] for i in ids if theta0[i] > 0) / max(sum(1 for i in ids if theta0[i] > 0), 1)
                for i in ids:
                    if theta0[i] > 0:
                        th[i] = theta0[i] * ratio
            elif c.type == "order":
                seq = _pav([th[i] for i in c.params])
                for i, v in zip(c.params, seq):
                    if not schema.param(i).locked:
                        th[i] = v
    out = {}
    for p in schema.params:
        # tham số không bị đụng (hoặc đổi chưa tới nửa bước) giữ NGUYÊN số gốc: gốc không nằm trên lưới bước (vd 544 với bước 5)
        # thì làm tròn sẽ tạo "thay đổi" giả
        if p.locked or abs(th[p.id] - theta0[p.id]) < p.step / 2:
            out[p.id] = theta0[p.id]
        else:
            out[p.id] = _snap(schema, p.id, th[p.id])
    # làm tròn có thể phá order (hai giá trị gần nhau làm tròn ngược chiều): sửa lần cuối bằng cách nâng giá trị sau
    for c in schema.constraints:
        if c.type == "order":
            prev = None
            for i in c.params:
                if prev is not None and out[i] < out[prev] and not schema.param(i).locked:
                    out[i] = min(out[prev], schema.param(i).max)
                prev = i
    return out


def diff(theta0: dict[str, float], theta: dict[str, float], eps: float = 1e-9) -> dict[str, float]:
    """Chỉ các tham số khác θ₀ – dạng gọn để gửi làm overrides."""
    return {k: v for k, v in theta.items() if abs(v - theta0[k]) > eps}


def violations(schema: Schema, theta0: dict[str, float], theta: dict[str, float], max_drift_pct: float | None = None) -> list[str]:
    """Danh sách vi phạm (rỗng = hợp lệ) – dùng trong test và để kiểm bản đề xuất trước khi ghi."""
    drift = (schema.limits["max_drift_pct"] if max_drift_pct is None else max_drift_pct) / 100.0
    err = []
    for p in schema.params:
        v = theta[p.id]
        if p.locked and v != theta0[p.id]:
            err.append(f"{p.id}: tham số bị khoá")
        if not p.min - 1e-9 <= v <= p.max + 1e-9:
            err.append(f"{p.id}: {v} ngoài [{p.min}, {p.max}]")
        if theta0[p.id] > 0 and abs(v / theta0[p.id] - 1) > drift + p.step / theta0[p.id] + 1e-9:
            err.append(f"{p.id}: trôi {100 * (v / theta0[p.id] - 1):+.1f}% vượt ±{100 * drift:.0f}%")
    for c in schema.constraints:
        if c.type == "order":
            vals = [theta[i] for i in c.params]
            if any(a > b + 1e-9 for a, b in zip(vals, vals[1:])):
                err.append(f"order {c.params[0]}…: sai thứ tự")
    return err
