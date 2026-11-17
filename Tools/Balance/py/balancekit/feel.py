"""Nhóm chỉ số cảm nhận (AUTO_BALANCE.md §5.5). Không biết game nào.

Δ của từng thành phần cho biết "ai lệch"; các chỉ số cảm nhận cho biết "người chơi có thấy ván chơi tốt không" – một bản số liệu
có thể cân từng thành phần mà vẫn làm game tệ đi (vd mọi đội cùng một kiểu, thắng sớm là thắng cả ván). Hai nguồn:

- LÕI tự tính từ records (mọi game có): `diversity`, `healthy_share`, `top_share`, `counter_coverage`.
- ADAPTER khai báo trong schema `metrics[]` với `group: "feel"` (cần dữ liệu dòng thời gian ván mà lõi không thấy: tuyết lăn,
  lội ngược dòng, độ dài trận…), kèm `better` (chiều tốt hơn) và `target` nếu có căn cứ.

Chưa có dữ liệu người chơi để chốt khoảng mục tiêu tuyệt đối → quy tắc mặc định là KHÔNG XẤU ĐI so với bản gốc quá dung sai
(`tolerance`, tương đối). Có `target` thì phải nằm trong target. Đây là proxy, không thay được chơi thử (ghi trong báo cáo).
"""
from __future__ import annotations

import math
from collections import Counter
from dataclasses import dataclass

from .records import Record, Side
from .schema import Schema
from .stats import Z95, entropy

# id → (nhãn, chiều tốt hơn). Lõi tính; adapter không được khai báo trùng id.
CORE_FEEL = {
    "diversity": ("Đa dạng chiến thuật: exp(entropy) chữ ký phe thắng", "higher"),
    "healthy_share": ("Tỉ lệ thành phần đủ dữ liệu không bị OP/Yếu", "higher"),
    "top_share": ("Độc chiếm: tỉ lệ thắng của chữ ký phổ biến nhất", "lower"),
    "counter_coverage": ("Khắc chế: tỉ lệ chữ ký phổ biến có chữ ký khác thắng được", "higher"),
}
DEFAULT_TOLERANCE = 0.10        # xấu đi tương đối tối đa so với gốc
COUNTER_MIN_PAIRS = 100         # số trận tối thiểu giữa hai chữ ký để tính khắc chế
COUNTER_WINRATE = 0.55          # và tỉ lệ thắng ≥ mức này, cận dưới CI 95% > 50%


def tag_ids(schema: Schema) -> set[str]:
    return {t for c in schema.components for t in c.tags}


def signatures(schema: Schema, records: list[Record]):
    """Hàm chữ ký phe: tag nặng nhất (nếu schema có tag), không thì thành phần nặng nhất. Hoà trọng số → tag HIẾM hơn trong dữ liệu
    (nét đặc trưng của đội), rồi theo id – không để thứ tự tên quyết định (tránh thiên lệch về id đứng đầu bảng chữ cái)."""
    tags = tag_ids(schema)
    freq: Counter = Counter()
    for r in records:
        for s in r.sides:
            for c in s.x:
                freq[c] += 1

    def sig(s: Side) -> str | None:
        pool = {c: w for c, w in s.x.items() if c in tags} or s.x
        if not pool:
            return None
        return min(pool, key=lambda c: (-pool[c], freq[c], c))
    return sig


def diversity_and_top(schema: Schema, records: list[Record], sig) -> tuple[float, float]:
    cnt: Counter = Counter()
    for r in records:
        winners = ([r.sides[r.winner]] if r.kind == "duel" and r.winner is not None
                   else [s for s, k in zip(r.sides, r.ranks or ()) if k == 1])
        for s in winners:
            k = sig(s)
            if k is not None:
                cnt[k] += 1
    if not cnt:
        return float("nan"), float("nan")
    return float(math.exp(entropy(cnt.values()))), max(cnt.values()) / sum(cnt.values())


def counter_coverage(records: list[Record], sig) -> float | None:
    """Trong các chữ ký phổ biến (≥ nửa phần chia đều), tỉ lệ chữ ký có ít nhất một chữ ký khác thắng được nó có ý nghĩa.
    Chỉ dùng record duel (cần đối đầu trực tiếp); chữ ký chưa đủ số trận với bất kỳ đối thủ nào không được tính (None nếu không chữ ký nào đủ). Trò chơi có "đáp án" cho mọi chiến thuật → gần 1; một chiến thuật bất bại → thấp."""
    use: Counter = Counter()
    wins: Counter = Counter()   # (a, b) → điểm của a khi gặp b
    games: Counter = Counter()
    for r in records:
        if r.kind != "duel":
            continue
        a, b = sig(r.sides[0]), sig(r.sides[1])
        if a is None or b is None:
            continue
        use[a] += 1
        use[b] += 1
        if a == b:
            continue
        sa = 0.5 if r.winner is None else 1.0 - r.winner
        wins[(a, b)] += sa
        wins[(b, a)] += 1.0 - sa
        games[(a, b)] += 1
        games[(b, a)] += 1
    if not use:
        return None
    total = sum(use.values())
    k = len(use)
    popular = [s for s, c in use.items() if c / total >= 1.0 / (2 * k)]
    if not popular:
        return None
    covered = judged = 0
    for p in popular:
        enough = False   # chỉ xét chữ ký có ít nhất một đối thủ đủ số trận; thiếu dữ liệu ≠ "không ai khắc chế"
        hit = False
        for s in use:
            n = games[(s, p)]
            if s == p or n < COUNTER_MIN_PAIRS:
                continue
            enough = True
            wr = wins[(s, p)] / n
            if wr >= COUNTER_WINRATE and wr - Z95 * math.sqrt(0.25 / n) > 0.5:
                hit = True
                break
        judged += enough
        covered += enough and hit
    return covered / judged if judged else None


def core_feel(schema: Schema, records: list[Record], components) -> dict[str, float | None]:
    """`components` = ComponentStat đã dán nhãn (cho healthy_share)."""
    sig = signatures(schema, records)
    div, top = diversity_and_top(schema, records, sig)
    testable = [c for c in components if c.label != "ít dữ liệu"]
    healthy = (sum(1 for c in testable if c.label not in ("OP", "Yếu")) / len(testable)) if testable else None
    return {"diversity": div, "healthy_share": healthy, "top_share": top, "counter_coverage": counter_coverage(records, sig)}


# ---------------------------------------------------------------- so sánh hai bản (chấp nhận đề xuất, hàm lỗi)

@dataclass
class FeelRow:
    id: str
    label: str
    base: float | None
    new: float | None
    better: str | None
    target: tuple[float, float] | None
    rel_change: float | None   # (new − base)/max(|base|, ε); dương = tăng
    worse: float               # mức xấu đi tương đối (≥ 0); 0 = không xấu đi
    ok: bool                   # trong dung sai (và trong target nếu có)
    tol: float = DEFAULT_TOLERANCE   # dung sai đã dùng cho chỉ số này


def _outside(v: float, tg: tuple[float, float]) -> float:
    return max(tg[0] - v, v - tg[1], 0.0)


def feel_rows(base: dict, new: dict, tolerance: float | dict[str, float] = DEFAULT_TOLERANCE) -> list[FeelRow]:
    """`base`/`new` = Measurement.system. Chỉ xét mục group == "feel" có giá trị ở cả hai.
    Có target: xấu đi = vào/ra khỏi target (khoảng cách ra ngoài tăng so với gốc, đo theo độ rộng target).
    Không target: xấu đi theo chiều `better`, tương đối so với |gốc| (sàn ε = 0,05 để gốc ≈ 0 không làm tỉ lệ nổ)."""
    rows = []
    default_tol = tolerance if isinstance(tolerance, (int, float)) else DEFAULT_TOLERANCE
    for k, s in new.items():
        if s.get("group") != "feel" or k not in base:
            continue
        tolerance = tolerance_of(tolerance, k, default_tol)
        v0, v1 = base[k]["value"], s["value"]
        tg = tuple(s["target"]) if s.get("target") else None
        if v0 is None or v1 is None or (isinstance(v0, float) and math.isnan(v0)) or (isinstance(v1, float) and math.isnan(v1)):
            rows.append(FeelRow(k, s.get("label", k), v0, v1, s.get("better"), tg, None, 0.0, True, tolerance))
            continue
        rel = (v1 - v0) / max(abs(v0), 0.05)
        if tg:
            width = max(tg[1] - tg[0], 1e-9)
            worse = max(_outside(v1, tg) - _outside(v0, tg), 0.0) / width
            ok = _outside(v1, tg) == 0.0 or worse <= tolerance
        elif s.get("better") in ("higher", "lower"):
            worse = max(-rel if s["better"] == "higher" else rel, 0.0)
            ok = worse <= tolerance
        else:
            worse, ok = 0.0, True
        rows.append(FeelRow(k, s.get("label", k), v0, v1, s.get("better"), tg, rel, worse, ok, tolerance))
    return rows


def feel_penalty(rows: list[FeelRow], tolerance: float | None = None) -> float:
    """Phần phạt cho hàm lỗi: Σ max(0, xấu đi − dung sai)². 0 khi mọi chỉ số cảm nhận còn trong dung sai (mỗi dòng mang dung sai riêng)."""
    return float(sum(max(r.worse - (r.tol if tolerance is None else tolerance), 0.0) ** 2 for r in rows))


def tolerance_of(tolerance, key: str, default: float = DEFAULT_TOLERANCE) -> float:
    return float(tolerance.get(key, default)) if isinstance(tolerance, dict) else float(tolerance)


def noise_tolerances(a: dict, b: dict, base_tol: float = DEFAULT_TOLERANCE, mult: float = 1.5) -> dict[str, float]:
    """Dung sai theo từng chỉ số cảm nhận = max(dung sai chung, mult × nhiễu nền), nhiễu nền = chênh tương đối giữa hai lần chạy
    CÙNG bộ số trên hai khối seed (A/A). Chỉ số rời rạc/ít mẫu (vd khắc chế đếm trên ~20 chữ ký) có nhiễu lớn → dung sai rộng hơn."""
    out = {}
    for k, sa in a.items():
        sb = b.get(k)
        if sa.get("group") == "feel" and sb and sa["value"] is not None and sb["value"] is not None:
            out[k] = max(base_tol, mult * abs(sa["value"] - sb["value"]) / max(abs(sa["value"]), 0.05))
    return out
