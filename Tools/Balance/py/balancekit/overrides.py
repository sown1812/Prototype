"""Overrides = bộ số đề xuất (giá trị tuyệt đối theo id tham số). ADAPTER_SPEC.md mục 4."""
from __future__ import annotations

import json
import math
from pathlib import Path

from .schema import BK_VERSION, Schema


class OverrideError(ValueError):
    def __init__(self, errors: list[str]):
        super().__init__("; ".join(errors))
        self.errors = errors


def check_overrides(schema: Schema, values: dict[str, float]) -> list[str]:
    """Lỗi theo đúng luật adapter phải từ chối: id lạ, tham số khoá, ngoài biên, không phải số."""
    err = []
    for pid, v in values.items():
        if not schema.has_param(pid):
            err.append(f"tham số không tồn tại: {pid}")
            continue
        p = schema.param(pid)
        if not isinstance(v, (int, float)) or isinstance(v, bool) or not math.isfinite(v):
            err.append(f"{pid}: giá trị phải là số hữu hạn")
        elif p.locked and v != p.value:
            err.append(f"{pid}: tham số bị khoá")
        elif not p.min <= v <= p.max:
            err.append(f"{pid}: {v} ngoài [{p.min}, {p.max}]")
    return err


def apply_overrides(schema: Schema, values: dict[str, float]) -> dict[str, float]:
    """θ = θ₀ của schema thay bằng overrides; sai luật → OverrideError."""
    err = check_overrides(schema, values)
    if err:
        raise OverrideError(err)
    theta = schema.values()
    theta.update({k: float(v) for k, v in values.items()})
    return theta


def snap(schema: Schema, pid: str, value: float) -> float:
    """Làm tròn về bội của step và kẹp vào [min, max] (lõi dùng khi đề xuất số)."""
    p = schema.param(pid)
    v = round(value / p.step) * p.step
    v = min(max(v, p.min), p.max)
    return float(round(v, 10))


def load_overrides(path: str | Path) -> dict[str, float]:
    doc = json.loads(Path(path).read_text(encoding="utf-8"))
    if not isinstance(doc, dict) or doc.get("bk_version") != BK_VERSION or not isinstance(doc.get("params"), dict):
        raise OverrideError([f"{path}: cần {{\"bk_version\": {BK_VERSION}, \"params\": {{...}}}}"])
    return doc["params"]


def save_overrides(path: str | Path, values: dict[str, float]) -> Path:
    path = Path(path)
    path.parent.mkdir(parents=True, exist_ok=True)
    doc = {"bk_version": BK_VERSION, "params": {k: values[k] for k in sorted(values)}}
    path.write_text(json.dumps(doc, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    return path
