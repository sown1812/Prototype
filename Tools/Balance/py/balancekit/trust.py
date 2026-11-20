"""Cổng tin cậy: một kết quả `measure` / `balance` chỉ được đóng dấu "tin được" khi chính game đó (đúng phiên bản schema)
đã qua các kiểm định bắt buộc của §5.4. Mục đích: không cần người soát lại từng con số – công cụ tự nói con số nào chưa đủ căn cứ.

Nguồn: `validate.json` do `balancekit validate` ghi (đường dẫn `[trust].validation` trong project.toml, mặc định
`Tools/Balance/reports/bk-validate/<game>/validate.json`). Kết quả kiểm định chỉ có giá trị với schema đã dùng khi kiểm định
(dấu vân tay `schema_fingerprint` trong meta): đổi thành phần, tham số, giới hạn hay biến kiểm soát → phải kiểm định lại.
Không biết game nào.
"""
from __future__ import annotations

import json
from dataclasses import asdict, dataclass, field
from pathlib import Path

PASS, SKIP = "đạt", "bỏ qua"
# mục phải "đạt" (hoặc được phép "bỏ qua" khi adapter không hỗ trợ) trước khi tin nhãn của `measure`
NEED_MEASURE = {"V1": False, "V2": True, "V3": False, "V6": False}   # id → được phép bỏ qua
# đề xuất của `balance` cần thêm khôi phục (V7) và ổn định (V8)
NEED_BALANCE = {**NEED_MEASURE, "V7": False, "V8": False}


@dataclass
class Trust:
    ok: bool
    source: str                                   # đường dẫn validate.json đã đọc ("" nếu không có)
    reasons: list[str] = field(default_factory=list)   # vì sao chưa tin được (rỗng khi ok)
    statuses: dict[str, str] = field(default_factory=dict)
    kinds_ok: list[str] = field(default_factory=list)  # nhóm `kind` mà V6 đã cài lệch và bắt đúng

    def kind_ok(self, kind: str) -> bool:
        """Nhãn của một thành phần chỉ tin được khi game qua kiểm định VÀ nhóm của nó đã được V6 kiểm (bắt đúng)."""
        return self.ok and kind in self.kinds_ok

    def banner(self) -> str:
        if self.ok:
            return (f"**Tin được** – game đã qua kiểm định bắt buộc ({', '.join(f'{k} {v}' for k, v in self.statuses.items())}; "
                    f"nguồn `{self.source}`). Nhóm đã kiểm bằng cài lệch (V6): {', '.join(self.kinds_ok) or 'không'}.")
        return "**CHƯA TIN ĐƯỢC** – " + "; ".join(self.reasons) + ". Nhãn và đề xuất dưới đây chỉ để tham khảo."

    def to_json(self) -> dict:
        return asdict(self)


def default_path(tools_dir: Path, game: str) -> Path:
    return tools_dir / "reports" / "bk-validate" / game / "validate.json"


def check(path: str | Path | None, fingerprint: str, need: dict[str, bool]) -> Trust:
    """Đọc validate.json, so dấu vân tay schema và trạng thái các mục bắt buộc."""
    if path is None:
        return Trust(False, "", ["chưa cấu hình nguồn kiểm định"])
    p = Path(path)
    if not p.is_file():
        return Trust(False, "", [f"chưa chạy `balancekit validate` cho game này (không có {p.as_posix()})"])
    try:
        doc = json.loads(p.read_text(encoding="utf-8"))
    except (OSError, ValueError) as e:
        return Trust(False, p.as_posix(), [f"không đọc được {p.name}: {e}"])
    reasons: list[str] = []
    fp = (doc.get("meta") or {}).get("schema_fingerprint")
    if not fp:
        reasons.append("kiểm định cũ không ghi dấu vân tay schema – chạy lại `balancekit validate`")
    elif fp != fingerprint:
        reasons.append("schema đã đổi sau lần kiểm định (dấu vân tay khác) – chạy lại `balancekit validate`")
    got = {r.get("id"): r.get("status") for r in doc.get("results") or []}
    v6 = next((r for r in doc.get("results") or [] if r.get("id") == "V6"), None)
    kinds_ok = list(((v6 or {}).get("details") or {}).get("kinds_ok") or [])
    if v6 and v6.get("status") == PASS and not kinds_ok:
        reasons.append("V6 bản cũ không ghi nhóm đã kiểm – chạy lại `balancekit validate`")
    statuses = {}
    for vid, may_skip in need.items():
        st = got.get(vid)
        statuses[vid] = st or "chưa chạy"
        if st == PASS or (may_skip and st == SKIP):
            continue
        reasons.append(f"{vid} {st or 'chưa chạy'}")
    return Trust(not reasons, p.as_posix(), reasons, statuses, kinds_ok)
