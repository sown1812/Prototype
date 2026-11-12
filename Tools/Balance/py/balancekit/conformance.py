"""check-adapter: kiểm một adapter đúng hợp đồng (ADAPTER_SPEC.md mục 7). Không biết game nào."""
from __future__ import annotations

import math
import time
from dataclasses import dataclass

from .adapter import AdapterClient, AdapterError
from .records import read_records
from .schema import Schema, SchemaError


@dataclass
class Check:
    id: str
    name: str
    status: str  # pass | fail | warn | skip
    detail: str = ""


def _changed_params(schema: Schema, k: int = 3) -> dict[str, float]:
    """Chọn ≤ k tham số mở, đổi đúng một bước trong biên – để kiểm override vào đúng chỗ."""
    out = {}
    for p in schema.unlocked():
        if len(out) >= k:
            break
        if p.value + p.step <= p.max:
            out[p.id] = round(p.value + p.step, 10)
        elif p.value - p.step >= p.min:
            out[p.id] = round(p.value - p.step, 10)
    return out


def _rejects(client: AdapterClient, overrides: dict[str, float]) -> tuple[bool, str]:
    """Adapter phải thoát mã ≠ 0 ở cả describe lẫn simulate khi overrides sai."""
    from .overrides import save_overrides
    import tempfile
    from pathlib import Path

    with tempfile.TemporaryDirectory(prefix="bk-rej-") as d:
        f = save_overrides(Path(d) / "bad.json", overrides)
        p1 = client.call("describe", "--overrides", str(f))
        p2 = client.call("simulate", "--seed", "1", "--n", "1", "--out", str(Path(d) / "o"), "--overrides", str(f))
    bad = [n for n, p in (("describe", p1), ("simulate", p2)) if p.returncode == 0]
    return (not bad, f"vẫn chạy thành công ở: {', '.join(bad)}" if bad else "")


def check_adapter(client: AdapterClient, seed: int = 1000, n: int = 40) -> tuple[list[Check], Schema | None]:
    checks: list[Check] = []
    t0 = time.perf_counter()

    # C1 – schema
    try:
        schema = client.describe()
        checks.append(Check("C1", "describe → schema đúng luật", "pass",
                            f"{schema.game}: {len(schema.components)} thành phần, {len(schema.params)} tham số "
                            f"({len(schema.unlocked())} mở), {len(schema.constraints)} ràng buộc, "
                            f"chính sách {schema.policies}, kết quả {schema.outcomes}"))
    except SchemaError as e:
        checks.append(Check("C1", "describe → schema đúng luật", "fail", "; ".join(e.errors[:8])))
        return checks, None
    except AdapterError as e:
        checks.append(Check("C1", "describe → schema đúng luật", "fail", str(e)))
        return checks, None

    # C2 – describe --overrides
    ov = _changed_params(schema)
    try:
        s2 = client.describe(ov)
        wrong = [pid for pid, p in ((p.id, p) for p in s2.params)
                 if not math.isclose(p.value, ov.get(pid, schema.param(pid).value), abs_tol=1e-9)]
        checks.append(Check("C2", "describe --overrides phản ánh đúng số", "fail" if wrong else "pass",
                            f"lệch: {wrong[:5]}" if wrong else f"đổi {len(ov)} tham số: {list(ov)}"))
    except (AdapterError, SchemaError) as e:
        checks.append(Check("C2", "describe --overrides phản ánh đúng số", "fail", str(e)))

    # C3 – từ chối override sai
    cases = {"id lạ": {"__bk_khong_ton_tai__": 1.0}}
    p0 = schema.unlocked()[0] if schema.unlocked() else None
    if p0:
        cases["ngoài biên"] = {p0.id: p0.max + 10 * p0.step + 1}
    locked = [p for p in schema.params if p.locked]
    if locked:
        lp = locked[0]
        cases["tham số khoá"] = {lp.id: lp.value + lp.step if lp.value + lp.step <= lp.max else lp.value - lp.step}
    fails = []
    for name, bad in cases.items():
        ok, why = _rejects(client, bad)
        if not ok:
            fails.append(f"{name}: {why}")
    checks.append(Check("C3", "từ chối override sai", "fail" if fails else "pass",
                        "; ".join(fails) if fails else f"đã thử: {', '.join(cases)}"))

    # C4 – simulate đúng luật
    seen: dict[str, int] = {c.id: 0 for c in schema.components}
    first = None
    try:
        t = time.perf_counter()
        r1 = client.simulate(seed, n, ov)
        dt = time.perf_counter() - t
        recs, err = read_records(schema, r1.records_path)
        if not err and not recs:
            err = ["không có record nào"]
        if not err and any(not (seed <= r.seed < seed + n) for r in recs):
            err = [f"có record mang seed ngoài [{seed}, {seed + n})"]
        for r in recs:
            for s in r.sides:
                for cid in s.x:
                    seen[cid] += 1
        first = r1.records_path.read_bytes()
        checks.append(Check("C4", "simulate → records + metrics đúng luật", "fail" if err else "pass",
                            "; ".join(err[:5]) if err else
                            f"{n} ván → {len(recs)} record ({n / dt:,.0f} ván/giây kể cả khởi động)"))
    except AdapterError as e:
        checks.append(Check("C4", "simulate → records + metrics đúng luật", "fail", str(e)))

    # C5 – tất định
    if first is not None:
        again = client.simulate(seed, n, ov).records_path.read_bytes()
        checks.append(Check("C5", "tất định: chạy lại giống từng byte", "pass" if again == first else "fail",
                            "" if again == first else "hai lần chạy cùng seed + overrides cho records khác nhau"))
        # C6 – chia nhỏ
        k = max(1, n // 3)
        a = client.simulate(seed, k, ov).records_path.read_bytes()
        b = client.simulate(seed + k, n - k, ov).records_path.read_bytes()
        ok = a + b == first
        checks.append(Check("C6", f"chia nhỏ: ({seed},{n}) = ({seed},{k}) + ({seed + k},{n - k})",
                            "pass" if ok else "fail",
                            "" if ok else "ván i phải chỉ dùng seed S+i; ghép hai lần chạy nhỏ không ra lần chạy lớn"))
    else:
        checks += [Check("C5", "tất định", "skip", "C4 lỗi"), Check("C6", "chia nhỏ", "skip", "C4 lỗi")]

    # C7 – mọi chính sách
    bad = []
    for pol in schema.policies:
        try:
            r = client.simulate(seed, max(4, n // 4), None, policy=pol)
            recs, err = read_records(schema, r.records_path)
            if err:
                bad.append(f"{pol}: {err[0]}")
            for rec in recs:
                for s in rec.sides:
                    for cid in s.x:
                        seen[cid] += 1
        except AdapterError as e:
            bad.append(f"{pol}: {e}")
    checks.append(Check("C7", "mọi chính sách chạy được", "fail" if bad else "pass",
                        "; ".join(bad) if bad else ", ".join(schema.policies)))

    # C8 – độ phủ (cảnh báo)
    never = [c for c, k in seen.items() if k == 0]
    checks.append(Check("C8", "độ phủ thành phần trong mẫu thử", "warn" if never else "pass",
                        f"{len(never)}/{len(seen)} chưa xuất hiện với n={n} (vd {never[:5]}) – tăng --n để chắc"
                        if never else f"cả {len(seen)} thành phần đều xuất hiện"))
    checks.append(Check("--", "thời gian", "pass", f"{time.perf_counter() - t0:.1f} giây"))
    return checks, schema


def format_checks(checks: list[Check]) -> str:
    mark = {"pass": "OK", "fail": "LỖI", "warn": "CẢNH BÁO", "skip": "BỎ QUA"}
    lines = ["| # | Kiểm tra | Kết quả | Chi tiết |", "|---|---|---|---|"]
    for c in checks:
        lines.append(f"| {c.id} | {c.name} | {mark[c.status]} | {c.detail.replace('|', '/')} |")
    return "\n".join(lines)
