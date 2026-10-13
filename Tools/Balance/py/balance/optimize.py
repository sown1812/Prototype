"""
B9 – tối ưu toàn cục (Optuna CMA-ES / TPE) + lọc trước bằng surrogate + đồng tiến hoá meta.

    # tối ưu một lần (bot nhanh), kiểm định holdout bằng SearchAgent
    uv run python -m balance.optimize run --config ../configs/base.json --name v3-cma --trials 120

    # đồng tiến hoá: tối ưu (bot nhanh) ↔ kiểm định bằng agent mạnh tự gom bóng theo meta mới, lặp tới khi ổn định
    uv run python -m balance.optimize coevolve --config ../configs/base.json --name v3-coevo --rounds 3 --trials 80

Biến tối ưu: δ nguyên ∈ [−max_delta, max_delta] cho công/máu của các quân đang lệch (và Value kỹ năng riêng của chúng).
Hàm mục tiêu = hàm lỗi của AutoBalance (Σ[(wr−0.5)² − SE²] + tier + hoà, đã trừ nhiễu mẫu) + γ·Σ|δ| (giữ gần thiết kế gốc).
Mọi lần đánh giá chạy đúng BalanceSim (code luật chơi thật) trên cùng bộ seed (CRN); kết quả cuối kiểm định trên seed khác.
Surrogate: hồi quy ridge δ → tỉ lệ thắng từng quân (độ nhạy tuyến tính) học từ các lần sim đã chạy; mỗi bước sampler đề xuất
vài ứng viên, surrogate chấm điểm, chỉ ứng viên tốt nhất được sim thật, phần còn lại báo PRUNED cho sampler.
"""
from __future__ import annotations

import argparse
import hashlib
import json
import math
import subprocess
import sys
import time
from dataclasses import dataclass, field
from datetime import date
from pathlib import Path

import numpy as np

from .advisor import SIM_DIR, SIM_EXE, TOOL_DIR

MIN_SAMPLES = 300
DRAW_TARGET = 0.10
BAND = 0.05
HOLDOUT_SEED = 5_550_001   # agent mạnh: chọn vòng giữ/bỏ (coevolve) hoặc kiểm định (run)
FINAL_SEED = 8_880_013     # kiểm định cuối của coevolve – chưa dùng để chọn gì


# ---------- đánh giá bằng BalanceSim ----------

@dataclass
class Evaluator:
    agents: str
    games: int
    seed: int
    warmup: int = 200
    work: Path = field(default_factory=lambda: TOOL_DIR / "runs" / "optimize-cache")
    calls: int = 0
    hits: int = 0
    seconds: float = 0.0
    _cache: dict = field(default_factory=dict)

    def summary(self, cfg: dict) -> dict:
        key = hashlib.sha1((json.dumps(cfg, sort_keys=True) + f"|{self.agents}|{self.games}|{self.seed}|{self.warmup}")
                           .encode()).hexdigest()[:16]
        if key in self._cache:
            self.hits += 1
            return self._cache[key]
        out = self.work / key
        if not (out / "summary.json").exists():
            out.mkdir(parents=True, exist_ok=True)
            (out / "config-in.json").write_text(json.dumps(cfg, ensure_ascii=False), encoding="utf-8")
            cmd = [str(SIM_EXE)] if SIM_EXE.exists() else ["dotnet", "run", "-c", "Release", "--"]
            cmd += ["run", "--config", str(out / "config-in.json"), "--games", str(self.games), "--seed", str(self.seed),
                    "--agents", self.agents, "--warmup", str(self.warmup), "--out", str(out)]
            t = time.perf_counter()
            res = subprocess.run(cmd, cwd=SIM_DIR, capture_output=True, text=True, encoding="utf-8", errors="replace")
            if res.returncode != 0:
                raise RuntimeError(f"BalanceSim lỗi: {res.stderr[-600:] or res.stdout[-600:]}")
            self.seconds += time.perf_counter() - t
            (out / "games.jsonl").unlink(missing_ok=True)  # chỉ cần summary – tiết kiệm đĩa
            self.calls += 1
        s = json.loads((out / "summary.json").read_text(encoding="utf-8"))
        self._cache[key] = s
        return s


def win_loss(s: dict) -> float:
    """Hàm lỗi giống AutoBalance.Loss (C#) – đã trừ phần lệch do nhiễu mẫu, ≈ 0 khi cân bằng."""
    l = 0.0
    for u in s["units"]:
        wr, se, n = u.get("battleWinRate"), u.get("battleSe"), u.get("battleN", 0)
        if n >= MIN_SAMPLES and wr is not None and se is not None and not math.isnan(wr) and not math.isnan(se):
            l += (wr - 0.5) ** 2 - se ** 2
    l += sum((t - 0.5) ** 2 for t in s.get("tierWinRate", {}).values())
    l += 2 * max(0.0, s["drawRate"] - DRAW_TARGET) ** 2
    return l


def flagged_units(s: dict) -> list[str]:
    out = []
    for u in s["units"]:
        wr, se, n = u.get("battleWinRate"), u.get("battleSe"), u.get("battleN", 0)
        if n >= MIN_SAMPLES and wr is not None and not math.isnan(wr) and abs(wr - 0.5) > max(BAND, 1.96 * (se or 0)):
            out.append(u["id"])
    return out


# ---------- không gian tìm kiếm ----------

@dataclass
class Param:
    name: str           # "unit:rat:attack" | "ability:buy_buff_random:value"
    base: int
    lo: int
    hi: int

    def apply(self, cfg: dict, value: int):
        kind, ident, fld = self.name.split(":")
        if kind == "unit":
            next(u for u in cfg["units"] if u["id"] == ident)[fld] = value
        else:
            cfg["abilities"][ident][fld] = value


def build_space(cfg: dict, units: list[str], max_delta: int) -> list[Param]:
    params = []
    users = {}
    for u in cfg["units"]:
        users.setdefault(u.get("ability") or "", []).append(u["id"])
    for uid in units:
        u = next((x for x in cfg["units"] if x["id"] == uid), None)
        if u is None or u.get("locked"):
            continue
        for fld in ("attack", "health"):
            params.append(Param(f"unit:{uid}:{fld}", u[fld], max(1, u[fld] - max_delta), u[fld] + max_delta))
        ab = u.get("ability") or ""
        a = cfg["abilities"].get(ab)
        # Chỉ chỉnh kỹ năng riêng của quân này (kỹ năng dùng chung ảnh hưởng quân khác) và có Value > 0.
        # Value > 20 là giá trị đặc biệt (vd 100 = hạ gục ngay) chứ không phải số để tinh chỉnh.
        if a and not a.get("locked") and 0 < a["value"] <= 20 and users.get(ab) == [uid]:
            params.append(Param(f"ability:{ab}:value", a["value"], max(1, a["value"] - 1), a["value"] + 1))
    return params


def apply(cfg: dict, params: list[Param], values: dict[str, int], version: str) -> dict:
    c = json.loads(json.dumps(cfg))
    c["version"] = version
    for p in params:
        p.apply(c, values.get(p.name, p.base))
    return c


def l1(params: list[Param], values: dict[str, int]) -> int:
    return sum(abs(values.get(p.name, p.base) - p.base) for p in params)


# ---------- surrogate: độ nhạy tuyến tính ----------

class LinearResponse:
    """δ → tỉ lệ thắng từng quân, ridge nhiều đầu ra. Dự đoán hàm lỗi cho ứng viên chưa sim."""

    def __init__(self, params: list[Param], unit_ids: list[str], alpha: float = 2.0):
        self.params, self.units, self.alpha = params, unit_ids, alpha
        self.X, self.Y, self.extra = [], [], []
        self.se2 = 0.0

    def add(self, values: dict[str, int], s: dict):
        wr = {u["id"]: u for u in s["units"]}
        self.X.append([values.get(p.name, p.base) - p.base for p in self.params])
        self.Y.append([wr[u]["battleWinRate"] if u in wr and wr[u].get("battleWinRate") is not None else 0.5 for u in self.units])
        # Phần không giải thích bằng quân (tier, hoà, −SE²) giữ nguyên theo lần gần nhất.
        self.extra.append(win_loss(s) - sum((y - 0.5) ** 2 for y in self.Y[-1]))

    @property
    def ready(self) -> bool:
        return len(self.X) >= max(8, len(self.params) // 3)

    def predict_loss(self, values: dict[str, int]) -> float:
        X = np.asarray(self.X, float)
        Y = np.asarray(self.Y, float)
        x0 = X.mean(axis=0)
        y0 = Y.mean(axis=0)
        A = (X - x0).T @ (X - x0) + self.alpha * np.eye(X.shape[1])
        W = np.linalg.solve(A, (X - x0).T @ (Y - y0))
        x = np.asarray([values.get(p.name, p.base) - p.base for p in self.params], float)
        y = y0 + (x - x0) @ W
        return float(((y - 0.5) ** 2).sum() + np.mean(self.extra))


# ---------- tối ưu ----------

@dataclass
class Result:
    values: dict
    loss: float
    objective: float
    trials: list
    base_loss: float
    params: list


def optimize(cfg: dict, ev: Evaluator, params: list[Param], trials: int, sampler: str, gamma: float, prescreen: int,
             seed: int, log, sigma0: float = 0.6) -> Result:
    base_s = ev.summary(cfg)
    base_loss = win_loss(base_s)
    unit_ids = [u["id"] for u in base_s["units"] if u.get("battleN", 0) >= MIN_SAMPLES]
    surrogate = LinearResponse(params, unit_ids)
    surrogate.add({}, base_s)
    state = {"best": ({}, base_loss, base_loss), "n": 0, "rows": []}

    def evaluate(v: dict[str, int]) -> float:
        s = ev.summary(apply(cfg, params, v, "opt"))
        loss = win_loss(s)
        obj = loss + gamma * l1(params, v)
        surrogate.add(v, s)
        state["n"] += 1
        changed = {k: x for k, x in v.items() if x != next(p.base for p in params if p.name == k)}
        state["rows"].append({"trial": state["n"], "loss": loss, "objective": obj, "l1": l1(params, v),
                              "changes": changed, "draw": s["drawRate"]})
        if obj < state["best"][2]:
            state["best"] = (v, loss, obj)
            log(f"  #{state['n']:>3} lỗi {loss:.4f} (mục tiêu {obj:.4f}, {l1(params, v)} điểm) ★")
        elif state["n"] % 20 == 0:
            log(f"  #{state['n']:>3} tốt nhất {state['best'][1]:.4f} · {ev.calls} sim, {ev.seconds:.0f}s")
        return obj

    def predicted(v):
        return surrogate.predict_loss(v) + gamma * l1(params, v)

    if sampler == "cmaes":
        # CMA-ES có margin cho biến nguyên (CMAwM), trong không gian δ quanh điểm gốc. Mỗi thế hệ sinh prescreen×λ
        # ứng viên, surrogate chọn λ tốt nhất để sim thật (tiền chọn lọc – surrogate-assisted ES).
        import cmaes

        lo = np.array([p.lo - p.base for p in params], float)
        hi = np.array([p.hi - p.base for p in params], float)
        opt = cmaes.CMAwM(mean=np.zeros(len(params)), sigma=sigma0, bounds=np.stack([lo, hi], axis=1),
                          steps=np.ones(len(params)), seed=seed)
        to_vals = lambda x: {p.name: int(round(p.base + xi)) for p, xi in zip(params, x)}
        stale = 0
        while state["n"] < trials:
            calls_before = ev.calls
            k = prescreen if surrogate.ready else 1
            pool = [opt.ask() for _ in range(opt.population_size * k)]
            if k > 1:
                pool.sort(key=lambda xs: predicted(to_vals(xs[0])))
            chosen = pool[:opt.population_size]
            opt.tell([(x_tell, evaluate(to_vals(x_eval))) for x_eval, x_tell in chosen])
            # Cả thế hệ chỉ gặp lại điểm đã sim (CMA hội tụ về một điểm nguyên) → dừng sớm.
            stale = stale + 1 if ev.calls == calls_before else 0
            if stale >= 3:
                log(f"  CMA-ES hội tụ (3 thế hệ không có điểm mới) – dừng ở {state['n']} lượt, {ev.calls} sim")
                break
    else:
        import optuna

        optuna.logging.set_verbosity(optuna.logging.WARNING)
        study = optuna.create_study(direction="minimize",
                                    sampler=optuna.samplers.TPESampler(seed=seed, n_startup_trials=10, multivariate=True))
        study.enqueue_trial({p.name: p.base for p in params})
        while state["n"] < trials:
            cands = [study.ask() for _ in range(prescreen if surrogate.ready else 1)]
            vals = [{p.name: t.suggest_int(p.name, p.lo, p.hi) for p in params} for t in cands]
            pick = int(np.argmin([predicted(v) for v in vals])) if len(cands) > 1 else 0
            for i, t in enumerate(cands):
                if i != pick:
                    study.tell(t, state=optuna.trial.TrialState.PRUNED)  # bị surrogate loại – không tốn sim
            study.tell(cands[pick], evaluate(vals[pick]))

    best = state["best"]
    return Result(best[0], best[1], best[2], state["rows"], base_loss, params)


def holdout(cfg: dict, best_cfg: dict, agents: str, games: int, warmup: int, seed: int = HOLDOUT_SEED) -> dict:
    ev = Evaluator(agents, games, seed, warmup)
    a, b = ev.summary(cfg), ev.summary(best_cfg)
    noise = sum(u["battleSe"] ** 2 for u in a["units"] if u.get("battleN", 0) >= MIN_SAMPLES and u.get("battleSe") is not None)
    return {"agents": agents, "games": games, "base": win_loss(a), "best": win_loss(b), "noise_floor": noise,
            "draw": [a["drawRate"], b["drawRate"]], "flagged": [flagged_units(a), flagged_units(b)], "seed": seed,
            "units": {u["id"]: [next((x["battleWinRate"] for x in a["units"] if x["id"] == u["id"]), None), u["battleWinRate"]]
                      for u in b["units"]}}


# ---------- báo cáo ----------

def names(cfg: dict) -> dict:
    return {u["id"]: u.get("name", u["id"]) for u in cfg["units"]}


def change_lines(cfg: dict, res: Result) -> list[str]:
    nm = names(cfg)
    out = []
    for p in res.params:
        v = res.values.get(p.name, p.base)
        if v != p.base:
            kind, ident, fld = p.name.split(":")
            label = f"{nm.get(ident, ident)}.{ 'công' if fld == 'attack' else 'máu' if fld == 'health' else fld}" if kind == "unit" else f"kỹ năng {ident}.{fld}"
            out.append(f"`{label}` {p.base} → **{v}**")
    return out


def holdout_md(h: dict, cfg: dict) -> list[str]:
    nm = names(cfg)
    gain = h["base"] - h["best"]
    verdict = "✅ cải thiện vượt nhiễu" if gain > max(0.003, h["noise_floor"] * 0.25) else "⚠ chưa vượt nhiễu – không nên áp"
    if h["draw"][1] > h["draw"][0] + 0.02:
        verdict += f" · ⚠ hoà tăng {h['draw'][0]:.1%} → {h['draw'][1]:.1%} (hàm lỗi chỉ phạt nhẹ phần hoà > 10%)"
    L = [f"- **Holdout {h['agents']}** ({h['games']} ván, seed {h['seed']}): lỗi {h['base']:.4f} → **{h['best']:.4f}** "
         f"(nhiễu nền Σ SE² ≈ {h['noise_floor']:.4f}) · hoà {h['draw'][0]:.1%} → {h['draw'][1]:.1%} · {verdict}",
         f"  - Còn lệch: {', '.join(nm.get(u, u) for u in h['flagged'][1]) or 'không'} (trước: {', '.join(nm.get(u, u) for u in h['flagged'][0]) or 'không'})"]
    return L


def write_report(name: str, cfg: dict, sections: list[str]) -> Path:
    path = TOOL_DIR / "reports" / f"{name}-optimize.md"
    path.write_text("\n".join(sections) + "\n", encoding="utf-8")
    return path


# ---------- lệnh ----------

def cmd_run(a, log) -> int:
    cfg = json.loads(Path(a.config).read_text(encoding="utf-8"))
    ev = Evaluator(a.agents, a.games, a.seed, a.warmup)
    base_s = ev.summary(cfg)
    units = a.units.split(",") if a.units else flagged_units(base_s)
    if not units:
        log("Không có quân lệch – không cần tối ưu.")
        return 0
    params = build_space(cfg, units, a.max_delta)
    log(f"{len(params)} tham số từ {len(units)} quân lệch ({', '.join(names(cfg)[u] for u in units)}); "
        f"lỗi gốc {win_loss(base_s):.4f}")
    res = optimize(cfg, ev, params, a.trials, a.sampler, a.gamma, a.prescreen, a.seed, log, a.sigma)
    best_cfg = apply(cfg, params, res.values, a.name)
    (TOOL_DIR / "configs" / f"{a.name}.json").write_text(json.dumps(best_cfg, ensure_ascii=False, indent=2), encoding="utf-8")
    final_seeds = [FINAL_SEED + 101 * j for j in range(a.confirm_seeds)]
    checks = [paired(cfg, best_cfg, ag, g, a.warmup, final_seeds) for ag, g in ((a.agents, a.games), (a.confirm_agents, a.confirm_games))
              if ag and l1(params, res.values) > 0]
    ok = bool(checks) and all(c["gain"] > 0.003 and c["gain"] - 2 * c["se"] > 0 for c in checks)
    if not ok:
        (TOOL_DIR / "configs" / f"{a.name}.json").unlink(missing_ok=True)
    L = [f"# Tối ưu `{a.name}` – {date.today().isoformat()}", "",
         f"_B9 `balance.optimize run`: sampler {a.sampler}, {a.trials} lần sim ({a.agents}, {a.games} ván, seed {a.seed}), "
         f"lọc trước bằng surrogate ×{a.prescreen}, γ = {a.gamma}/điểm, ±{a.max_delta}. Tổng {ev.calls} sim, {ev.seconds:.0f}s._", "",
         f"- Lỗi (CRN, seed tối ưu): {res.base_loss:.4f} → **{res.loss:.4f}** với {l1(params, res.values)} điểm thay đổi",
         *[f"- **Kiểm định cuối {ag}** ({g} ván × seed {c['seeds']}): lỗi {c['a']:.4f} → **{c['b']:.4f}** "
           f"(giảm {c['gain']:+.4f} ± {2 * c['se']:.4f}) · hoà {c['draw'][0]:.1%} → {c['draw'][1]:.1%}"
           for c, (ag, g) in zip(checks, [(a.agents, a.games), (a.confirm_agents, a.confirm_games)])],
         f"- Kết luận: {'✅ đạt ở mọi agent – `configs/' + a.name + '.json`' if ok else '❌ không đạt – không ghi config, KHÔNG áp'}",
         "", "## Thay đổi đề xuất", "",
         *(f"- {x}" for x in change_lines(cfg, res) or ["(không có)"]), "",
         f"Config: `configs/{a.name}.json` – kiểm tra thêm `BalanceSim validate` rồi người duyệt trước khi Import vào Unity.", "",
         "## Nhật ký", "", "| # | Lỗi | Mục tiêu | Điểm đổi | Hoà |", "|---|---|---|---|---|"]
    L += [f"| {r['trial']} | {r['loss']:.4f} | {r['objective']:.4f} | {r['l1']} | {r['draw']:.1%} |" for r in res.trials]
    log(f"→ {write_report(a.name, cfg, L)}")
    return 0


def paired(cfg_a: dict, cfg_b: dict, agents: str, games: int, warmup: int, seeds: list[int]) -> dict:
    """So cặp trên nhiều seed (CRN mỗi seed): giảm lỗi trung bình và sai số chuẩn của chênh lệch."""
    la, lb, draws = [], [], []
    for sd in seeds:
        ev = Evaluator(agents, games, sd, warmup)
        sa, sb = ev.summary(cfg_a), ev.summary(cfg_b)
        la.append(win_loss(sa))
        lb.append(win_loss(sb))
        draws.append((sa["drawRate"], sb["drawRate"]))
    d = np.array(la) - np.array(lb)
    se = float(d.std(ddof=1) / np.sqrt(len(d))) if len(d) > 1 else float("inf")
    return {"a": float(np.mean(la)), "b": float(np.mean(lb)), "gain": float(d.mean()), "se": se, "seeds": seeds,
            "draw": [float(np.mean([x for x, _ in draws])), float(np.mean([y for _, y in draws]))]}


def cmd_coevolve(a, log) -> int:
    """
    Đồng tiến hoá: mỗi vòng tối ưu số bằng agent nhanh từ điểm của vòng trước, rồi đo bằng agent mạnh (SearchAgent tự gom
    bóng từ chính meta mới → "người chơi" thích nghi với bản cân bằng). Giữ vòng chỉ khi giảm lỗi TRUNG BÌNH trên K seed
    vượt min-gain và cận dưới (−2 SE của chênh lệch cặp) vẫn > 0 – một seed 600 ván quá nhiễu, chọn theo nó là quá khớp.
    Kiểm định cuối trên K seed khác hẳn (chưa dùng để chọn).
    """
    cfg0 = json.loads(Path(a.config).read_text(encoding="utf-8"))
    select_seeds = [HOLDOUT_SEED + 101 * j for j in range(a.confirm_seeds)]
    final_seeds = [FINAL_SEED + 101 * j for j in range(a.confirm_seeds)]
    cur = cfg0
    rows = [("0 (gốc)", None, None, [])]
    stable = 0
    for r in range(1, a.rounds + 1):
        ev = Evaluator(a.agents, a.games, a.seed + r, a.warmup)
        units = flagged_units(ev.summary(cur))
        if not units:
            log(f"Vòng {r}: agent nhanh không thấy quân lệch – dừng.")
            break
        params = build_space(cur, units, a.max_delta)
        log(f"Vòng {r}: {len(params)} tham số ({', '.join(names(cur)[u] for u in units)})")
        res = optimize(cur, ev, params, a.trials, a.sampler, a.gamma, a.prescreen, a.seed + r, log, a.sigma)
        changes = change_lines(cur, res)
        if not changes:
            log(f"Vòng {r}: không tìm được thay đổi – dừng.")
            break
        cand = apply(cur, params, res.values, f"{a.name}-r{r}")
        cmp_ = paired(cur, cand, a.confirm_agents, a.confirm_games, a.warmup, select_seeds)
        keep = cmp_["gain"] > a.min_gain and cmp_["gain"] - 2 * cmp_["se"] > 0
        log(f"Vòng {r}: {a.confirm_agents} {cmp_['a']:.4f} → {cmp_['b']:.4f} (giảm {cmp_['gain']:+.4f} ± {2 * cmp_['se']:.4f}) "
            f"{'GIỮ' if keep else 'BỎ'}")
        rows.append((str(r), res.loss, cmp_, changes if keep else ["(bỏ) " + x for x in changes]))
        if not keep:
            break
        stable = stable + 1 if cmp_["gain"] < a.eps else 0
        cur = cand
        if stable >= 2:
            log("Meta ổn định 2 vòng – dừng.")
            break
    final = paired(cfg0, cur, a.confirm_agents, a.confirm_games, a.warmup, final_seeds) if cur is not cfg0 else None
    ok = final is not None and final["gain"] > a.min_gain and final["gain"] - 2 * final["se"] > 0
    if cur is not cfg0:
        cur["version"] = a.name
        path = TOOL_DIR / "configs" / f"{a.name}.json"
        if ok:
            path.write_text(json.dumps(cur, ensure_ascii=False, indent=2), encoding="utf-8")
        else:
            path.unlink(missing_ok=True)  # không đạt kiểm định cuối → không để lại config dễ bị áp nhầm
    L = [f"# Đồng tiến hoá `{a.name}` – {date.today().isoformat()}", "",
         f"_B9 `balance.optimize coevolve`: tối ưu bằng {a.agents} ({a.games} ván, ≤ {a.trials} lượt/vòng, {a.sampler}); "
         f"giữ vòng khi {a.confirm_agents} ({a.confirm_games} ván × {a.confirm_seeds} seed, tự gom bóng theo meta mới) giảm lỗi "
         f"> {a.min_gain} và cận dưới 2 SE > 0._", "",
         "| Vòng | Lỗi agent nhanh | Agent mạnh: trước → sau (giảm ± 2SE) | Thay đổi |", "|---|---|---|---|"]
    for name, fast, c, ch in rows:
        strong_txt = "" if c is None else f"{c['a']:.4f} → {c['b']:.4f} ({c['gain']:+.4f} ± {2 * c['se']:.4f})"
        L.append(f"| {name} | {'' if fast is None else f'{fast:.4f}'} | {strong_txt} | {'<br>'.join(ch) or '–'} |")
    L.append("")
    if final:
        L += [f"**Kiểm định cuối** ({a.confirm_agents}, {a.confirm_games} ván × seed {final_seeds} – chưa dùng để chọn): "
              f"lỗi {final['a']:.4f} → **{final['b']:.4f}** (giảm {final['gain']:+.4f} ± {2 * final['se']:.4f}) · "
              f"hoà {final['draw'][0]:.1%} → {final['draw'][1]:.1%} · "
              + ("✅ đạt – `configs/" + a.name + ".json`" if ok else "❌ không đạt – không ghi config, KHÔNG áp")]
    else:
        L.append("Không có vòng nào được giữ – giữ nguyên bản cân bằng.")
    log(f"→ {write_report(a.name, cfg0, L)}")
    return 0


def main(argv=None) -> int:
    for stream in (sys.stdout, sys.stderr):
        try:
            stream.reconfigure(encoding="utf-8")
        except AttributeError:
            pass
    ap = argparse.ArgumentParser(prog="balance.optimize")
    sub = ap.add_subparsers(dest="cmd", required=True)
    for name in ("run", "coevolve"):
        p = sub.add_parser(name)
        p.add_argument("--config", required=True)
        p.add_argument("--name", required=True, help="tên phiên bản → configs/<name>.json, reports/<name>-optimize.md")
        p.add_argument("--agents", default="heuristic", help="agent khi tối ưu (nhanh)")
        p.add_argument("--games", type=int, default=2000)
        p.add_argument("--seed", type=int, default=31)
        p.add_argument("--warmup", type=int, default=200)
        p.add_argument("--trials", type=int, default=100, help="số lần sim thật (mỗi vòng với coevolve)")
        p.add_argument("--sampler", choices=["cmaes", "tpe"], default="cmaes")
        p.add_argument("--prescreen", type=int, default=4, help="số ứng viên surrogate chấm cho mỗi lần sim thật")
        p.add_argument("--sigma", type=float, default=0.6, help="bước khởi đầu của CMA-ES (đơn vị: điểm chỉ số)")
        p.add_argument("--gamma", type=float, default=0.0005, help="phạt mỗi điểm chỉ số thay đổi")
        p.add_argument("--max-delta", type=int, default=2)
        p.add_argument("--units", default="", help="id quân cần tối ưu (mặc định: quân đang lệch)")
        p.add_argument("--confirm-agents", default="search")
        p.add_argument("--confirm-games", type=int, default=600)
        p.add_argument("--confirm-seeds", type=int, default=3, help="số seed so cặp khi kiểm định (và khi giữ/bỏ vòng)")
        if name == "coevolve":
            p.add_argument("--rounds", type=int, default=3)
            p.add_argument("--min-gain", type=float, default=0.003)
            p.add_argument("--eps", type=float, default=0.002)
    a = ap.parse_args(argv)

    def log(msg):
        print(msg, file=sys.stderr, flush=True)

    return cmd_run(a, log) if a.cmd == "run" else cmd_coevolve(a, log)


if __name__ == "__main__":
    raise SystemExit(main())
