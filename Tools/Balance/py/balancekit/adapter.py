"""Gọi adapter qua tiến trình con theo ADAPTER_SPEC.md mục 1 + đọc projects/<game>.toml."""
from __future__ import annotations

import json
import os
import subprocess
import sys
import tempfile
import tomllib
from dataclasses import dataclass, field
from pathlib import Path

from .overrides import save_overrides
from .records import Record, check_metrics, read_records
from .schema import Schema, parse_schema


class AdapterError(RuntimeError):
    """Adapter thoát với mã ≠ 0 hoặc trả dữ liệu sai luật."""

    def __init__(self, msg: str, returncode: int | None = None, stderr: str = ""):
        super().__init__(msg)
        self.returncode = returncode
        self.stderr = stderr


@dataclass
class Project:
    name: str
    command: list[str]
    cwd: Path
    settings: dict = field(default_factory=dict)  # các bảng khác trong .toml (ngưỡng nhãn, seed…) cho mô-đun sau

    @staticmethod
    def load(path: str | Path) -> "Project":
        path = Path(path).resolve()
        doc = tomllib.loads(path.read_text(encoding="utf-8"))
        ad = doc.get("adapter") or {}
        cmd = ad.get("command")
        if not isinstance(cmd, list) or not cmd or not all(isinstance(c, str) for c in cmd):
            raise ValueError(f"{path}: [adapter].command phải là danh sách chuỗi")
        cwd = (path.parent / ad["cwd"]).resolve() if ad.get("cwd") else path.parent
        settings = {k: v for k, v in doc.items() if k not in ("name", "adapter")}
        return Project(str(doc.get("name") or path.stem), cmd, cwd, settings)

    @property
    def tune_kinds(self) -> list[str] | None:
        """[tune].kinds – mẫu `kind` mà tối ưu được chỉnh (dùng với `Schema.tunable`); thiếu = mọi tham số chưa khoá."""
        kinds = (self.settings.get("tune") or {}).get("kinds")
        if kinds is not None and (not isinstance(kinds, list) or not all(isinstance(k, str) for k in kinds)):
            raise ValueError("[tune].kinds phải là danh sách chuỗi")
        return kinds or None


@dataclass
class SimResult:
    records_path: Path
    metrics: dict
    effective: dict[str, float]

    def records(self, schema: Schema) -> list[Record]:
        recs, err = read_records(schema, self.records_path)
        if err:
            raise AdapterError("records.jsonl sai luật: " + "; ".join(err[:5]))
        return recs


class AdapterClient:
    """Lõi chỉ nói chuyện với game qua lớp này. `{python}` trong lệnh = trình thông dịch đang chạy lõi."""

    def __init__(self, command: list[str], cwd: str | Path | None = None, timeout: float | None = None):
        self.command = [sys.executable if c == "{python}" else c for c in command]
        self.cwd = Path(cwd) if cwd else None
        self.timeout = timeout
        self._schema: Schema | None = None
        self._tmp = tempfile.TemporaryDirectory(prefix="bk-")

    @staticmethod
    def from_project(project: Project, timeout: float | None = None) -> "AdapterClient":
        return AdapterClient(project.command, project.cwd, timeout)

    def close(self):
        self._tmp.cleanup()

    def __enter__(self):
        return self

    def __exit__(self, *exc):
        self.close()

    # ---- tiến trình con ----
    def call(self, *args: str) -> subprocess.CompletedProcess:
        """Chạy lệnh thô, KHÔNG ném lỗi theo mã thoát (check-adapter cần xem mã thoát)."""
        try:
            return subprocess.run([*self.command, *args], cwd=self.cwd, capture_output=True, timeout=self.timeout)
        except FileNotFoundError as e:
            raise AdapterError(f"không chạy được adapter {self.command[0]!r}: {e}") from e

    def _run(self, *args: str) -> subprocess.CompletedProcess:
        p = self.call(*args)
        if p.returncode != 0:
            err = p.stderr.decode("utf-8", "replace").strip()
            raise AdapterError(f"adapter {' '.join(args[:1])} thoát mã {p.returncode}: {err[-500:]}", p.returncode, err)
        return p

    def _overrides_args(self, overrides: dict[str, float] | None) -> list[str]:
        if not overrides:
            return []
        fd, name = tempfile.mkstemp(suffix=".json", dir=self._tmp.name)
        os.close(fd)  # Windows: không đóng thì không xoá được thư mục tạm
        f = Path(name)
        save_overrides(f, overrides)
        return ["--overrides", str(f)]

    # ---- hợp đồng ----
    def describe_raw(self, overrides: dict[str, float] | None = None) -> dict:
        p = self._run("describe", *self._overrides_args(overrides))
        try:
            return json.loads(p.stdout.decode("utf-8"))
        except (UnicodeDecodeError, json.JSONDecodeError) as e:
            raise AdapterError(f"describe không in JSON hợp lệ ra stdout: {e}") from e

    def describe(self, overrides: dict[str, float] | None = None) -> Schema:
        s = parse_schema(self.describe_raw(overrides))
        if overrides is None:
            self._schema = s
        return s

    @property
    def schema(self) -> Schema:
        if self._schema is None:
            self.describe()
        return self._schema

    def simulate(self, seed: int, n: int, overrides: dict[str, float] | None = None,
                 policy: str | None = None, out: str | Path | None = None, check: bool = True) -> SimResult:
        out = Path(out) if out else Path(tempfile.mkdtemp(dir=self._tmp.name))
        out.mkdir(parents=True, exist_ok=True)
        args = ["simulate", "--seed", str(seed), "--n", str(n), "--out", str(out), *self._overrides_args(overrides)]
        if policy:
            args += ["--policy", policy]
        self._run(*args)
        rp, mp = out / "records.jsonl", out / "metrics.json"
        if not rp.exists() or not mp.exists():
            raise AdapterError(f"simulate không ghi đủ records.jsonl + metrics.json vào {out}")
        metrics = json.loads(mp.read_text(encoding="utf-8"))
        if check:
            expected = self.schema.values()
            expected.update(overrides or {})
            err = check_metrics(self.schema, metrics, seed, n, expected)
            if err:
                raise AdapterError("; ".join(err))
        return SimResult(rp, metrics, {k: float(v) for k, v in (metrics.get("effective") or {}).items()})
