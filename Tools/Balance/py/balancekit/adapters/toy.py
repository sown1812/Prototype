"""Toy – game tổng hợp có ĐÁP ÁN, adapter mẫu của BalanceKit (ADAPTER_SPEC.md).

Mỗi thành phần có đóng góp thật β (log-odds) tính từ tham số:  β = Σ aₚ·(giá trị / giá trị công bằng − 1).
Ở bộ số công bằng mọi β = 0; bộ số gốc θ₀ cố ý lệch vài thành phần (`PLANTED`) để lõi có thứ cần tìm.
Lõi BalanceKit KHÔNG gọi `truth()` – chỉ test và thực nghiệm dùng để chấm lõi.

Ba cấu hình, cấu trúc khác nhau:
- `pick`: 1v1, mỗi phe chọn 1 nhân vật trong 16 (kiểu chọn tướng). Không biến kiểm soát.
- `deck`: 1v1, mỗi phe 8 thẻ trong 24 + mốc tag (≥ 3 thẻ cùng tag). Biến kiểm soát `level`: cấp cao thì nhiều thẻ hiếm
  hơn và tự mạnh hơn → tỉ lệ thắng thô của thẻ hiếm bị thổi phồng dù β = 0.
- `ffa`: 8 người, đội 6 quân trong 30 (giá 1–5), mốc tag @2/@4. Sức mạnh có phần "đúng thiết kế" κ·giá trị đội; biến kiểm
  soát `value` = tổng giá. Tái hiện bẫy thiên lệch sống sót của TFT: quân đắt trông OP khi nhìn top thô.

Chạy:  python -m balancekit.adapters.toy --preset deck describe
       python -m balancekit.adapters.toy --preset deck simulate --seed 1000 --n 2000 --out runs/x [--overrides f] [--policy greedy | normal,greedy (xoay vòng theo ghế)]
       python -m balancekit.adapters.toy --preset deck truth [--overrides f]
"""
from __future__ import annotations

import argparse
import json
import math
import sys
from dataclasses import dataclass, field
from pathlib import Path

import numpy as np

from balancekit.overrides import OverrideError, apply_overrides, load_overrides
from balancekit.schema import BK_VERSION, parse_schema

PRESETS = ("pick", "deck", "ffa")


@dataclass
class PSpec:
    name: str        # hậu tố id tham số: "<component>.<name>"
    fair: float
    sens: float      # aₚ: log-odds khi giá trị gấp đôi mức công bằng
    step: float
    locked: bool = False


@dataclass
class CSpec:
    id: str
    kind: str
    params: list[PSpec]
    tags: list[str] = field(default_factory=list)
    cost: int = 1    # deck: độ hiếm 1–3; ffa: giá 1–5
    label: str = ""


@dataclass
class Game:
    preset: str
    title: str
    comps: list[CSpec]
    planted: dict[str, float]        # id tham số → hệ số nhân so với mức công bằng ở θ₀
    covariates: list[str]
    metrics: list[dict]
    constraints: list[dict] = field(default_factory=list)
    outcomes: tuple[str, ...] = ("duel",)


def _game(preset: str) -> Game:
    if preset == "pick":
        comps = [CSpec(f"c{i:02d}", "hero", [PSpec("atk", 50, 2.5, 1), PSpec("hp", 500, 2.0, 5, locked=(i == 16))],
                       label=f"Nhân vật {i}") for i in range(1, 17)]
        planted = {"c03.atk": 1.12, "c07.hp": 0.86, "c11.atk": 1.06, "c11.hp": 1.06, "c14.atk": 0.92}
        return Game(preset, "Toy – chọn 1 nhân vật, đấu 1v1", comps, planted, [],
                    [{"id": "draw_rate", "label": "Tỉ lệ hoà", "target": [0.0, 0.05]}])
    if preset == "deck":
        tags = ["fire", "water", "earth", "air", "light", "dark"]
        comps = [CSpec(f"k{i:02d}", "card", [PSpec("power", 10, 3.0, 0.5, locked=(i == 24))],
                       tags=[f"tag:{tags[(i - 1) % 6]}@3"], cost=1 + (i - 1) // 8, label=f"Thẻ {i}")
                 for i in range(1, 25)]
        comps += [CSpec(f"tag:{t}@3", "tag", [PSpec("power", 10, 2.0, 0.5)], label=f"{t} ≥ 3") for t in tags]
        planted = {"k02.power": 1.15, "k09.power": 0.85, "k17.power": 1.10, "tag:earth@3.power": 1.20,
                   "tag:dark@3.power": 0.85}
        return Game(preset, "Toy – bộ 8 thẻ, đấu 1v1", comps, planted, ["level"],
                    [{"id": "draw_rate", "label": "Tỉ lệ hoà", "target": [0.0, 0.05]},
                     {"id": "tag_active_rate", "label": "Tỉ lệ bộ có mốc tag", "target": [0.3, 0.9]}])
    if preset == "ffa":
        tags = [f"t{j}" for j in range(1, 9)]
        comps = []
        for i in range(1, 31):
            cost = 1 + (i - 1) // 6
            my = [tags[(i - 1) % 8]] + ([tags[(i + 2) % 8]] if i % 3 == 0 else [])
            comps.append(CSpec(f"u{i:02d}", "unit",
                               [PSpec("atk", 40 + 10 * cost, 2.0, 1), PSpec("hp", 400 + 150 * cost, 1.5, 5, locked=(i == 30))],
                               tags=[f"tag:{t}@2" for t in my] + [f"tag:{t}@4" for t in my], cost=cost, label=f"Quân {i}"))
        for t in tags:
            for k in (2, 4):
                comps.append(CSpec(f"tag:{t}@{k}", "tag", [PSpec("power", 10 * k, 1.5, 0.5)], label=f"{t} ≥ {k}"))
        planted = {"u04.atk": 1.15, "u13.hp": 0.85, "u27.atk": 1.10, "u29.hp": 1.12,
                   "tag:t3@2.power": 1.20, "tag:t3@4.power": 1.20, "tag:t6@4.power": 0.85, "tag:t6@2.power": 0.85}
        cons = [{"type": "tie", "params": [f"tag:{t}@2.power", f"tag:{t}@4.power"]} for t in tags]
        cons.append({"type": "order", "params": [f"u{i:02d}.hp" for i in (1, 7, 13, 19, 25)]})
        return Game(preset, "Toy – 8 người, đội 6 quân, xếp hạng", comps, planted, ["value"],
                    [{"id": "mean_team_value", "label": "Giá trị đội TB", "target": None},
                     {"id": "tag4_rate", "label": "Tỉ lệ đội có mốc @4", "target": [0.1, 0.6]}],
                    cons, ("ffa",))
    raise ValueError(f"preset phải thuộc {PRESETS}")


# ---------------------------------------------------------------- schema / đáp án

def schema_doc(g: Game, theta: dict[str, float] | None = None) -> dict:
    params = []
    for c in g.comps:
        for p in c.params:
            pid = f"{c.id}.{p.name}"
            v0 = round(p.fair * g.planted.get(pid, 1.0) / p.step) * p.step
            params.append({"id": pid, "component": c.id, "value": round(theta[pid] if theta else v0, 10),
                           "min": round(p.fair * 0.5, 10), "max": round(p.fair * 1.5, 10), "step": p.step,
                           "locked": p.locked, "group": p.name, "power": 1})
    return {"bk_version": BK_VERSION, "game": f"toy-{g.preset}", "title": g.title,
            "components": [{"id": c.id, "kind": c.kind, "tags": c.tags, "label": c.label} for c in g.comps],
            "params": params, "constraints": g.constraints,
            "limits": {"max_step_pct": 10, "max_drift_pct": 25, "max_components_per_round": 4},
            "covariates": [{"id": v} for v in g.covariates], "metrics": g.metrics,
            "policies": ["normal", "greedy"], "default_policy": "normal",
            "outcomes": list(g.outcomes), "capabilities": ["mixed_policies"]}


def resolve(preset: str, overrides: dict[str, float] | None = None) -> tuple[Game, dict[str, float]]:
    g = _game(preset)
    schema = parse_schema(schema_doc(g))
    return g, apply_overrides(schema, overrides or {})


def truth(preset: str, overrides: dict[str, float] | None = None) -> dict[str, float]:
    """β thật của từng thành phần (log-odds, 0 = cân bằng). Chỉ cho test/thực nghiệm chấm lõi."""
    g, theta = resolve(preset, overrides)
    return {c.id: sum(p.sens * (theta[f"{c.id}.{p.name}"] / p.fair - 1.0) for p in c.params) for c in g.comps}


# ---------------------------------------------------------------- mô phỏng

def _sigmoid(x: float) -> float:
    return 0.5 * (1.0 + math.tanh(0.5 * x))


def _softmax_pick(rng, weights: np.ndarray, k: int) -> list[int]:
    p = weights / weights.sum()
    return sorted(rng.choice(len(weights), size=k, replace=False, p=p).tolist())


class Sim:
    KAPPA = 0.25   # ffa: sức mạnh "đúng thiết kế" mỗi vàng của đội
    GAMMA = 0.30   # deck: sức mạnh mỗi cấp
    GREEDY = 6.0   # chính sách greedy chọn theo exp(GREEDY·β thật): đủ "giỏi" để thang chính sách (V9) có thật

    def __init__(self, preset: str, theta_over: dict[str, float] | None, policy: str):
        self.g, _ = resolve(preset, theta_over)
        self.beta = truth(preset, theta_over)
        self.policy = policy
        self.pols = policy.split(",")  # mixed_policies: ghế i dùng chính sách thứ i mod k
        self.units = [c for c in self.g.comps if c.kind != "tag"]
        self.ub = np.array([self.beta[c.id] for c in self.units])
        self.cost = np.array([c.cost for c in self.units], dtype=float)
        self.greedy = self.pols[0] == "greedy"

    def _seat(self, i: int) -> str:
        self.greedy = self.pols[i % len(self.pols)] == "greedy"
        return self.pols[i % len(self.pols)]

    def _weights(self, base: np.ndarray, idx=None) -> np.ndarray:
        """Chính sách greedy (người chơi giỏi) ưu tiên thành phần mạnh thật; normal chọn theo base."""
        ub = self.ub if idx is None else self.ub[idx]
        return base * np.exp(self.GREEDY * ub) if self.greedy else base

    # --- pick
    def pick(self, rng):
        if len(set(self.pols)) == 1:
            w = self._weights(np.ones(len(self.units)))
            a, b = rng.choice(len(self.units), size=2, replace=True, p=w / w.sum())
        else:
            ab = []
            for seat in (0, 1):
                self._seat(seat)
                w = self._weights(np.ones(len(self.units)))
                ab.append(int(rng.choice(len(self.units), p=w / w.sum())))
            a, b = ab
        sides = [{"x": {self.units[i].id: 1}, "cov": {}} for i in (a, b)]
        return sides, [self.ub[a], self.ub[b]], {}

    # --- deck
    def deck_side(self, rng):
        level = int(rng.integers(1, 4))
        tags = [c.id for c in self.g.comps if c.kind == "tag"]
        tw = np.exp(self.GREEDY * np.array([self.beta[t] for t in tags])) if self.greedy else np.ones(len(tags))
        main = tags[int(rng.choice(len(tags), p=tw / tw.sum()))]
        base = (self.cost ** (level - 1)) / 1.0
        chosen: list[int] = []
        if rng.random() < 0.6:
            pool = [i for i, c in enumerate(self.units) if main in c.tags]
            chosen = _softmax_pick(rng, self._weights(base[pool], pool), 3)
            chosen = [pool[i] for i in chosen]
        rest = [i for i in range(len(self.units)) if i not in chosen]
        extra = _softmax_pick(rng, self._weights(base[rest], rest), 8 - len(chosen))
        chosen = sorted(chosen + [rest[i] for i in extra])
        x = {self.units[i].id: 1 for i in chosen}
        count: dict[str, int] = {}
        for i in chosen:
            for t in self.units[i].tags:
                count[t] = count.get(t, 0) + 1
        active = sorted(t for t, k in count.items() if k >= 3)
        x.update({t: 1 for t in active})
        s = float(self.ub[chosen].sum()) + sum(self.beta[t] for t in active) + self.GAMMA * level
        return {"x": dict(sorted(x.items())), "cov": {"level": level}}, s, bool(active)

    def deck(self, rng):
        self._seat(0)
        a, sa, ta = self.deck_side(rng)
        self._seat(1)
        b, sb, tb = self.deck_side(rng)
        return [a, b], [sa, sb], {"tag_active": [ta, tb]}

    # --- ffa
    def ffa_side(self, rng):
        r = float(rng.uniform(-1.0, 1.0))            # tài nguyên: đội giàu mua quân đắt hơn
        base = np.exp(1.2 * r * (self.cost - 3.0))
        # bot theo đuổi một tag chính (như bot TFT xếp đội theo tộc/hệ); greedy chọn tag mạnh thật
        tags2 = sorted({t for c in self.units for t in c.tags if t.endswith("@2")})
        tw = (np.exp(self.GREEDY * np.array([self.beta[t] + self.beta[t[:-2] + "@4"] for t in tags2]))
              if self.greedy else np.ones(len(tags2)))
        main = tags2[int(rng.choice(len(tags2), p=tw / tw.sum()))]
        base = base * np.array([4.0 if main in c.tags else 1.0 for c in self.units])
        chosen = _softmax_pick(rng, self._weights(base), 6)
        x = {self.units[i].id: 1 for i in chosen}
        count: dict[str, int] = {}
        for i in chosen:
            for t in self.units[i].tags:
                if t.endswith("@2"):
                    count[t[:-2]] = count.get(t[:-2], 0) + 1
        active = []
        for t, k in count.items():
            if k >= 4:
                active.append(f"{t}@4")
            elif k >= 2:
                active.append(f"{t}@2")
        x.update({t: 1 for t in active})
        value = float(self.cost[chosen].sum())
        s = self.KAPPA * value + float(self.ub[chosen].sum()) + sum(self.beta[t] for t in active)
        return {"x": dict(sorted(x.items())), "cov": {"value": value}}, s, any(t.endswith("@4") for t in active)

    def ffa(self, rng):
        sides, ss, t4 = zip(*(self.ffa_side(rng) for i in range(8) if self._seat(i)))
        return list(sides), list(ss), {"tag4": list(t4), "value": [s["cov"]["value"] for s in sides]}

    def game(self, seed: int) -> tuple[dict, dict]:
        rng = np.random.default_rng(seed)
        sides, strength, info = getattr(self, self.g.preset)(rng)
        for i, s in enumerate(sides):
            s["policy"] = self.pols[i % len(self.pols)]
        if self.g.preset == "ffa":
            score = np.array(strength) + rng.gumbel(size=len(strength))
            order = np.argsort(-score, kind="stable")
            ranks = [0] * len(score)
            for pos, i in enumerate(order):
                ranks[int(i)] = pos + 1
            return {"seed": seed, "kind": "ffa", "sides": sides, "outcome": {"ranks": ranks}}, info
        draw_p = 0.02 if self.g.preset == "pick" else 0.01
        u = rng.random()
        if u < draw_p:
            out = {"draw": True}
        else:
            out = {"winner": 0 if rng.random() < _sigmoid(strength[0] - strength[1]) else 1}
        return {"seed": seed, "kind": "duel", "sides": sides, "outcome": out}, info


def simulate(preset: str, seed: int, n: int, out: Path, overrides: dict[str, float] | None, policy: str) -> None:
    sim = Sim(preset, overrides, policy)
    lines, draws, tag_active, tag4, values = [], 0, [], [], []
    for i in range(n):
        rec, info = sim.game(seed + i)
        lines.append(json.dumps(rec, sort_keys=True, separators=(",", ":")))
        draws += bool(rec["outcome"].get("draw"))
        tag_active += info.get("tag_active", [])
        tag4 += info.get("tag4", [])
        values += info.get("value", [])
    if preset == "ffa":
        metrics = {"mean_team_value": float(np.mean(values)) if values else None,
                   "tag4_rate": float(np.mean(tag4)) if tag4 else None}
    else:
        metrics = {"draw_rate": draws / n if n else None}
        if preset == "deck":
            metrics["tag_active_rate"] = float(np.mean(tag_active)) if tag_active else None
    _, theta = resolve(preset, overrides)
    out.mkdir(parents=True, exist_ok=True)
    (out / "records.jsonl").write_text("".join(l + "\n" for l in lines), encoding="utf-8", newline="\n")
    doc = {"bk_version": BK_VERSION, "seed": seed, "n": n, "policy": policy, "metrics": metrics,
           "effective": dict(sorted(theta.items()))}
    (out / "metrics.json").write_text(json.dumps(doc, indent=1, ensure_ascii=False) + "\n", encoding="utf-8")


def main(argv: list[str] | None = None) -> int:
    ap = argparse.ArgumentParser(prog="toy", description="BalanceKit Toy adapter")
    ap.add_argument("--preset", choices=PRESETS, required=True)
    sub = ap.add_subparsers(dest="cmd", required=True)
    d = sub.add_parser("describe")
    d.add_argument("--overrides")
    s = sub.add_parser("simulate")
    s.add_argument("--seed", type=int, required=True)
    s.add_argument("--n", type=int, required=True)
    s.add_argument("--out", required=True)
    s.add_argument("--overrides")
    s.add_argument("--policy", default="normal")
    t = sub.add_parser("truth")
    t.add_argument("--overrides")
    a = ap.parse_args(argv)
    try:
        ov = load_overrides(a.overrides) if a.overrides else None
        g, theta = resolve(a.preset, ov)
        if a.cmd == "describe":
            sys.stdout.buffer.write(json.dumps(schema_doc(g, theta), ensure_ascii=False, indent=1).encode("utf-8"))
        elif a.cmd == "simulate":
            bad = [x for x in a.policy.split(",") if x not in ("normal", "greedy")]
            if bad:
                raise OverrideError([f"chính sách lạ {', '.join(bad)}"])
            if a.seed < 0 or a.n < 0:
                raise OverrideError(["seed và n phải ≥ 0"])
            simulate(a.preset, a.seed, a.n, Path(a.out), ov, a.policy)
        else:
            sys.stdout.buffer.write(json.dumps(truth(a.preset, ov), indent=1).encode("utf-8"))
    except (OverrideError, ValueError, OSError) as e:
        print(f"toy: {e}", file=sys.stderr)
        return 2
    return 0


if __name__ == "__main__":
    sys.exit(main())
