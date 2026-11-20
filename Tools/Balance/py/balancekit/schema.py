"""schema.json của adapter: đọc, kiểm luật (ADAPTER_SPEC.md mục 3) và truy vấn. Không biết game nào."""
from __future__ import annotations

import fnmatch
import hashlib
import json
import math
from dataclasses import dataclass, field

BK_VERSION = 1
OUTCOME_KINDS = ("duel", "ffa")
CONSTRAINT_TYPES = ("order", "tie")
BASELINES = ("auto", "mean", "absent")
METRIC_GROUPS = ("system", "feel")   # system: chỉ số hệ thống có mục tiêu; feel: proxy cảm nhận người chơi (AUTO_BALANCE.md §5.5)
METRIC_BETTER = ("higher", "lower")
CAPABILITIES = ("mixed_policies", "pairs", "clone")  # khả năng tuỳ chọn đã biết; lạ thì bỏ qua (adapter mới hơn lõi)
DEFAULT_LIMITS = {"max_step_pct": 10.0, "max_drift_pct": 25.0, "max_components_per_round": 4}


class SchemaError(ValueError):
    """Schema sai luật; `errors` là danh sách mọi lỗi tìm được (không dừng ở lỗi đầu)."""

    def __init__(self, errors: list[str]):
        super().__init__("; ".join(errors))
        self.errors = errors


@dataclass(frozen=True)
class Component:
    id: str
    kind: str
    tags: tuple[str, ...] = ()
    label: str = ""


@dataclass(frozen=True)
class Param:
    id: str
    component: str
    value: float
    min: float
    max: float
    step: float
    locked: bool = False
    group: str = ""
    power: int = 0   # +1: lớn hơn → mạnh hơn; −1: ngược lại; 0: không khai báo (V6 không dùng)


@dataclass(frozen=True)
class Constraint:
    type: str
    params: tuple[str, ...]


@dataclass(frozen=True)
class Metric:
    id: str
    label: str = ""
    target: tuple[float, float] | None = None
    group: str = "system"
    better: str | None = None   # chiều "tốt hơn" của chỉ số cảm nhận khi chưa có target: bản đề xuất không được xấu đi


@dataclass
class Schema:
    game: str
    title: str
    components: list[Component]
    params: list[Param]
    constraints: list[Constraint]
    limits: dict
    covariates: list[str]
    metrics: list[Metric]
    policies: list[str]
    default_policy: str
    outcomes: list[str]
    capabilities: list[str] = field(default_factory=list)
    baselines: dict[str, str] = field(default_factory=dict)  # kind → "mean" | "absent" (thiếu = tự quyết)
    raw: dict = field(default_factory=dict, repr=False)

    def __post_init__(self):
        self._components = {c.id: c for c in self.components}
        self._params = {p.id: p for p in self.params}

    def component(self, cid: str) -> Component:
        return self._components[cid]

    def param(self, pid: str) -> Param:
        return self._params[pid]

    def has_component(self, cid: str) -> bool:
        return cid in self._components

    def has_param(self, pid: str) -> bool:
        return pid in self._params

    def values(self) -> dict[str, float]:
        """θ hiện tại của schema (θ₀ nếu describe không có overrides)."""
        return {p.id: p.value for p in self.params}

    def params_of(self, cid: str) -> list[Param]:
        return [p for p in self.params if p.component == cid]

    def fingerprint(self) -> str:
        """Dấu vân tay của schema (thành phần, tham số + giá trị, giới hạn, biến kiểm soát…): kết quả kiểm định chỉ có giá trị
        với đúng dấu vân tay này (trust.py)."""
        blob = json.dumps(self.raw or {}, sort_keys=True, ensure_ascii=False, separators=(",", ":"))
        return hashlib.sha256(blob.encode("utf-8")).hexdigest()[:16]

    def unlocked(self) -> list[Param]:
        return [p for p in self.params if not p.locked]

    def has(self, capability: str) -> bool:
        return capability in self.capabilities

    def tunable(self, kinds: list[str] | None = None) -> list[Param]:
        """Tham số tối ưu được phép đổi: chưa khoá và thuộc thành phần có `kind` khớp một mẫu (fnmatch, vd "unit_*").
        `kinds` rỗng/None = mọi tham số chưa khoá. Thành phần ngoài phạm vi vẫn được đo, chỉ không bị chỉnh.
        Mẫu không khớp `kind` nào là lỗi (thường do gõ sai) → ValueError."""
        if not kinds:
            return self.unlocked()
        all_kinds = {c.kind for c in self.components}
        bad = [k for k in kinds if not fnmatch.filter(all_kinds, k)]
        if bad:
            raise ValueError(f"[tune].kinds không khớp kind nào: {bad} (có: {sorted(all_kinds)})")
        ok = {c.id for c in self.components if any(fnmatch.fnmatchcase(c.kind, k) for k in kinds)}
        return [p for p in self.params if not p.locked and p.component in ok]


def _num(v) -> bool:
    return isinstance(v, (int, float)) and not isinstance(v, bool) and math.isfinite(v)


def parse_schema(doc: dict) -> Schema:
    """Kiểm toàn bộ luật rồi dựng `Schema`; sai → `SchemaError` liệt kê mọi lỗi."""
    err: list[str] = []
    if not isinstance(doc, dict):
        raise SchemaError(["schema phải là một object JSON"])
    if doc.get("bk_version") != BK_VERSION:
        err.append(f"bk_version phải là {BK_VERSION} (nhận {doc.get('bk_version')!r})")
    game = doc.get("game")
    if not isinstance(game, str) or not game:
        err.append("game phải là chuỗi khác rỗng")

    comps: list[Component] = []
    seen: set[str] = set()
    for i, c in enumerate(doc.get("components") or []):
        cid = c.get("id") if isinstance(c, dict) else None
        if not isinstance(cid, str) or not cid:
            err.append(f"components[{i}]: id phải là chuỗi khác rỗng")
            continue
        if cid in seen:
            err.append(f"component trùng id: {cid}")
        seen.add(cid)
        tags = c.get("tags") or []
        if not isinstance(tags, list) or not all(isinstance(t, str) for t in tags):
            err.append(f"component {cid}: tags phải là danh sách chuỗi")
            tags = []
        comps.append(Component(cid, str(c.get("kind") or ""), tuple(tags), str(c.get("label") or "")))
    if not comps:
        err.append("components rỗng")
    for c in comps:
        for t in c.tags:
            if t not in seen:
                err.append(f"component {c.id}: tag {t} không phải id thành phần")
            elif t == c.id:
                err.append(f"component {c.id}: tự gắn tag chính nó")

    params: list[Param] = []
    pseen: set[str] = set()
    for i, p in enumerate(doc.get("params") or []):
        if not isinstance(p, dict):
            err.append(f"params[{i}] không phải object")
            continue
        pid = p.get("id")
        if not isinstance(pid, str) or not pid:
            err.append(f"params[{i}]: id phải là chuỗi khác rỗng")
            continue
        if pid in pseen:
            err.append(f"param trùng id: {pid}")
        pseen.add(pid)
        if p.get("component") not in seen:
            err.append(f"param {pid}: component {p.get('component')!r} không tồn tại")
        bad = [k for k in ("value", "min", "max", "step") if not _num(p.get(k))]
        if bad:
            err.append(f"param {pid}: {', '.join(bad)} phải là số hữu hạn")
            continue
        if not p["min"] <= p["value"] <= p["max"]:
            err.append(f"param {pid}: value {p['value']} ngoài [{p['min']}, {p['max']}]")
        if p["step"] <= 0:
            err.append(f"param {pid}: step phải > 0")
        if p.get("power", 0) not in (-1, 0, 1) or isinstance(p.get("power"), bool):
            err.append(f"param {pid}: power phải là 1, -1 hoặc không có")
        params.append(Param(pid, p["component"], float(p["value"]), float(p["min"]), float(p["max"]),
                            float(p["step"]), bool(p.get("locked", False)), str(p.get("group") or ""),
                            int(p.get("power", 0)) if p.get("power", 0) in (-1, 0, 1) else 0))
    if not params:
        err.append("params rỗng")

    cons: list[Constraint] = []
    for i, c in enumerate(doc.get("constraints") or []):
        t = c.get("type") if isinstance(c, dict) else None
        ids = c.get("params") if isinstance(c, dict) else None
        if t not in CONSTRAINT_TYPES:
            err.append(f"constraints[{i}]: type phải thuộc {CONSTRAINT_TYPES}")
            continue
        if not isinstance(ids, list) or len(ids) < 2:
            err.append(f"constraints[{i}]: cần ≥ 2 tham số")
            continue
        missing = [x for x in ids if x not in pseen]
        if missing:
            err.append(f"constraints[{i}]: tham số không tồn tại {missing}")
        cons.append(Constraint(t, tuple(ids)))

    limits = dict(DEFAULT_LIMITS)
    for k, v in (doc.get("limits") or {}).items():
        if k not in DEFAULT_LIMITS:
            err.append(f"limits: khoá lạ {k}")
        elif not _num(v) or v <= 0:
            err.append(f"limits.{k} phải là số > 0")
        else:
            limits[k] = v

    covs = []
    for i, c in enumerate(doc.get("covariates") or []):
        cid = c.get("id") if isinstance(c, dict) else None
        if not isinstance(cid, str) or not cid or cid in covs:
            err.append(f"covariates[{i}]: id thiếu hoặc trùng")
            continue
        covs.append(cid)

    metrics = []
    for i, m in enumerate(doc.get("metrics") or []):
        mid = m.get("id") if isinstance(m, dict) else None
        if not isinstance(mid, str) or not mid:
            err.append(f"metrics[{i}]: id thiếu")
            continue
        tg = m.get("target")
        if tg is not None and not (isinstance(tg, list) and len(tg) == 2 and all(_num(x) for x in tg) and tg[0] <= tg[1]):
            err.append(f"metric {mid}: target phải là [min, max] hoặc null")
            tg = None
        grp = m.get("group", "system")
        if grp not in METRIC_GROUPS:
            err.append(f"metric {mid}: group phải thuộc {METRIC_GROUPS}")
            grp = "system"
        better = m.get("better")
        if better is not None and better not in METRIC_BETTER:
            err.append(f"metric {mid}: better phải là {METRIC_BETTER} hoặc không có")
            better = None
        metrics.append(Metric(mid, str(m.get("label") or ""), tuple(tg) if tg else None, grp, better))

    policies = doc.get("policies") or []
    if not policies or not all(isinstance(p, str) and p for p in policies) or len(set(policies)) != len(policies):
        err.append("policies phải là danh sách ≥ 1 chuỗi không trùng")
        policies = [str(p) for p in policies] or ["default"]
    default_policy = doc.get("default_policy", policies[0])
    if default_policy not in policies:
        err.append(f"default_policy {default_policy!r} không thuộc policies")

    baselines: dict[str, str] = {}
    kinds_seen = {c.kind for c in comps}
    for i, k in enumerate(doc.get("kinds") or []):
        kid = k.get("id") if isinstance(k, dict) else None
        if kid not in kinds_seen:
            err.append(f"kinds[{i}]: id {kid!r} không phải kind của thành phần nào")
            continue
        b = k.get("baseline", "auto")
        if b not in BASELINES:
            err.append(f"kinds[{i}]: baseline phải thuộc {BASELINES}")
            continue
        if b != "auto":
            baselines[kid] = b

    outcomes = doc.get("outcomes") or []
    if not outcomes or any(o not in OUTCOME_KINDS for o in outcomes):
        err.append(f"outcomes phải là tập con khác rỗng của {OUTCOME_KINDS}")

    if err:
        raise SchemaError(err)
    return Schema(game, str(doc.get("title") or game), comps, params, cons, limits, covs, metrics,
                  list(policies), default_policy, list(outcomes), list(doc.get("capabilities") or []), baselines, raw=doc)
