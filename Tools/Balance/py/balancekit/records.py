"""records.jsonl + metrics.json: đọc và kiểm theo schema (ADAPTER_SPEC.md mục 5–6)."""
from __future__ import annotations

import json
import math
from dataclasses import dataclass
from pathlib import Path

from .schema import BK_VERSION, Schema


@dataclass(frozen=True)
class Side:
    x: dict[str, float]
    cov: dict[str, float]
    policy: str | None


@dataclass(frozen=True)
class Record:
    seed: int
    kind: str           # "duel" | "ffa"
    sides: tuple[Side, ...]
    winner: int | None  # duel: 0/1, None nếu hoà
    ranks: tuple[int, ...] | None  # ffa: 1 = nhất


def _num(v) -> bool:
    return isinstance(v, (int, float)) and not isinstance(v, bool) and math.isfinite(v)


def check_record(schema: Schema, r: dict) -> list[str]:
    err: list[str] = []
    if not isinstance(r, dict):
        return ["record không phải object"]
    if not isinstance(r.get("seed"), int) or isinstance(r.get("seed"), bool):
        err.append("seed phải là số nguyên")
    kind = r.get("kind")
    if kind not in schema.outcomes:
        err.append(f"kind {kind!r} không thuộc schema.outcomes {schema.outcomes}")
    sides = r.get("sides")
    if not isinstance(sides, list) or len(sides) < 2:
        return err + ["sides phải có ≥ 2 phe"]
    if kind == "duel" and len(sides) != 2:
        err.append("duel phải có đúng 2 phe")
    for i, s in enumerate(sides):
        if not isinstance(s, dict) or not isinstance(s.get("x"), dict):
            err.append(f"sides[{i}].x phải là object")
            continue
        for cid, w in s["x"].items():
            if not schema.has_component(cid):
                err.append(f"sides[{i}].x: thành phần lạ {cid}")
            elif not _num(w) or w <= 0:
                err.append(f"sides[{i}].x.{cid}: trọng số phải > 0")
        cov = s.get("cov") or {}
        miss = [c for c in schema.covariates if not _num(cov.get(c))]
        if miss:
            err.append(f"sides[{i}].cov thiếu/sai {miss}")
        extra = [c for c in cov if c not in schema.covariates]
        if extra:
            err.append(f"sides[{i}].cov khoá lạ {extra}")
        pol = s.get("policy")
        if pol is not None and pol not in schema.policies:
            err.append(f"sides[{i}].policy {pol!r} không thuộc policies")
    out = r.get("outcome")
    if not isinstance(out, dict):
        return err + ["outcome phải là object"]
    if kind == "duel":
        if out.get("draw") is True:
            pass
        elif out.get("winner") not in (0, 1) or isinstance(out.get("winner"), bool):
            err.append("duel: outcome cần winner 0/1 hoặc draw true")
    elif kind == "ffa":
        ranks = out.get("ranks")
        if not isinstance(ranks, list) or len(ranks) != len(sides):
            err.append("ffa: ranks phải cùng độ dài sides")
        elif not all(isinstance(k, int) and not isinstance(k, bool) and 1 <= k <= len(sides) for k in ranks):
            err.append("ffa: ranks là số nguyên trong [1, số phe]")
        elif min(ranks) != 1:
            err.append("ffa: phải có phe hạng 1")
    return err


def to_record(r: dict) -> Record:
    sides = tuple(Side({k: float(v) for k, v in s["x"].items()},
                       {k: float(v) for k, v in (s.get("cov") or {}).items()}, s.get("policy"))
                  for s in r["sides"])
    out = r["outcome"]
    if r["kind"] == "duel":
        return Record(r["seed"], "duel", sides, None if out.get("draw") else int(out["winner"]), None)
    return Record(r["seed"], "ffa", sides, None, tuple(int(k) for k in out["ranks"]))


def read_records(schema: Schema, path: str | Path, max_errors: int = 20) -> tuple[list[Record], list[str]]:
    """Đọc và kiểm mọi dòng; trả (record hợp lệ, lỗi kèm số dòng). Seed phải không giảm."""
    recs: list[Record] = []
    err: list[str] = []
    last = None
    with open(path, encoding="utf-8") as f:
        for ln, line in enumerate(f, 1):
            if not line.strip():
                continue
            try:
                r = json.loads(line)
            except json.JSONDecodeError as e:
                err.append(f"dòng {ln}: JSON sai ({e.msg})")
                continue
            e = check_record(schema, r)
            if not e and last is not None and r["seed"] < last:
                e = [f"seed {r['seed']} nhỏ hơn dòng trước ({last}) – record phải theo seed tăng dần"]
            if e:
                err.extend(f"dòng {ln}: {x}" for x in e)
                if len(err) >= max_errors:
                    err.append("… dừng kiểm vì quá nhiều lỗi")
                    break
                continue
            last = r["seed"]
            recs.append(to_record(r))
    return recs, err


def check_metrics(schema: Schema, doc: dict, seed: int, n: int, expected: dict[str, float]) -> list[str]:
    err = []
    if not isinstance(doc, dict) or doc.get("bk_version") != BK_VERSION:
        return [f"metrics.json: bk_version phải là {BK_VERSION}"]
    if doc.get("seed") != seed or doc.get("n") != n:
        err.append(f"metrics.json: seed/n = {doc.get('seed')}/{doc.get('n')}, mong đợi {seed}/{n}")
    declared = {m.id for m in schema.metrics}
    m = doc.get("metrics")
    if not isinstance(m, dict):
        err.append("metrics.json: thiếu metrics")
    else:
        err += [f"metrics.json: chỉ số lạ {k}" for k in m if k not in declared]
        err += [f"metrics.json: {k} không phải số" for k, v in m.items() if v is not None and not _num(v)]
    eff = doc.get("effective")
    if not isinstance(eff, dict):
        err.append("metrics.json: thiếu effective")
    else:
        miss = [k for k in expected if k not in eff]
        if miss:
            err.append(f"metrics.json: effective thiếu {len(miss)} tham số (vd {miss[:3]})")
        wrong = [k for k, v in expected.items() if k in eff and not math.isclose(float(eff[k]), v, rel_tol=1e-9, abs_tol=1e-9)]
        if wrong:
            k = wrong[0]
            err.append(f"metrics.json: effective lệch {len(wrong)} tham số (vd {k}: {eff[k]} ≠ {expected[k]})")
    return err
