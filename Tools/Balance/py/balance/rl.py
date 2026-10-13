"""
B8 – RL agent: MaskablePPO trên môi trường BalanceSim (chế độ `serve`, đúng code luật chơi), tự đấu với checkpoint cũ,
xuất ONNX để BalanceSim chạy agent `rl:<model.onnx>` ở mọi lệnh (run / autobalance / optimize / validate).

    uv run python -m balance.rl train --config ../configs/base.json --name v1 --steps 2000000
    uv run python -m balance.rl eval ../models/rl-v1.onnx --games 1000          # hạng TB vs heuristic, vs search

Đầu ra: runs/rl/<name>/ (pool checkpoint, log), models/rl-<name>.onnx + .json (unitIds, obsDim, actionCount).
Policy chỉ nhìn trạng thái của chính mình (bàn, shop, đồ ăn, vàng, máu, vòng) – giống người chơi trong pha chuẩn bị.
"""
from __future__ import annotations

import argparse
import json
import random
import subprocess
import sys
import time
from pathlib import Path

import numpy as np

from .advisor import SIM_DIR, SIM_EXE, TOOL_DIR

MODELS = TOOL_DIR / "models"
LOW_TIER = ["random", "heuristic0"]


# =====================================================================================
# Môi trường vector hoá qua BalanceSim serve
# =====================================================================================

class Opponents:
    """Chọn 3 đối thủ cho mỗi ván: bot heuristic là chính, ít bot yếu, và checkpoint cũ của chính mình (self-play)."""

    def __init__(self, self_play: float, seed: int = 0, low_tier: float = 0.15):
        self.pool: list[str] = []
        self.self_play = self_play
        self.low_tier = low_tier
        self.rng = random.Random(seed)

    def add(self, onnx_path: Path):
        self.pool.append(f"rls:{onnx_path}")
        self.pool = self.pool[-8:]  # giữ 8 checkpoint gần nhất

    def sample(self) -> list[str]:
        out = []
        for _ in range(3):
            r = self.rng.random()
            if self.pool and r < self.self_play:
                out.append(self.rng.choice(self.pool))
            elif r < self.self_play + self.low_tier:
                out.append(self.rng.choice(LOW_TIER))
            else:
                out.append("heuristic")
        return out


def make_vec_env(config: Path, n_envs: int, opponents: Opponents, seed: int = 1):
    from gymnasium import spaces
    from stable_baselines3.common.vec_env import VecEnv

    class SimVecEnv(VecEnv):
        def __init__(self):
            cmd = [str(SIM_EXE)] if SIM_EXE.exists() else ["dotnet", "run", "-c", "Release", "--"]
            self.proc = subprocess.Popen(cmd + ["serve", "--config", str(config), "--envs", str(n_envs)], cwd=SIM_DIR,
                                         stdin=subprocess.PIPE, stdout=subprocess.PIPE, text=True, encoding="utf-8")
            spec = self._call({"cmd": "spec"})
            self.sim_spec = spec
            obs_space = spaces.Box(-np.inf, np.inf, shape=(spec["obsDim"],), dtype=np.float32)
            super().__init__(n_envs, obs_space, spaces.Discrete(spec["actionCount"]))
            self._seed_counter = seed * 1_000_003
            self._masks = None
            self._actions = None

        def _call(self, obj):
            self.proc.stdin.write(json.dumps(obj) + "\n")
            self.proc.stdin.flush()
            line = self.proc.stdout.readline()
            if not line:
                raise RuntimeError("BalanceSim serve đã thoát")
            r = json.loads(line)
            if "error" in r:
                raise RuntimeError(r["error"])
            return r

        def _next_seeds(self):
            s = list(range(self._seed_counter, self._seed_counter + self.num_envs))
            self._seed_counter += self.num_envs
            return s

        def reset(self):
            r = self._call({"cmd": "reset", "seeds": self._next_seeds(), "opponents": [opponents.sample() for _ in range(self.num_envs)]})
            self._masks = np.asarray(r["mask"], dtype=bool)
            return np.asarray(r["obs"], dtype=np.float32)

        def step_async(self, actions):
            self._actions = [int(a) for a in actions]

        def step_wait(self):
            r = self._call({"cmd": "step", "actions": self._actions, "seeds": self._next_seeds(),
                            "opponents": [opponents.sample() for _ in range(self.num_envs)]})
            obs = np.asarray(r["obs"], dtype=np.float32)
            self._masks = np.asarray(r["mask"], dtype=bool)
            dones = np.asarray(r["done"], dtype=bool)
            infos = [{} for _ in range(self.num_envs)]
            for i, d in enumerate(dones):
                if d:
                    # obs đã là của ván mới (server tự reset); SB3 cần terminal_observation – dùng obs mới (thưởng cuối đã tính).
                    infos[i] = {"terminal_observation": obs[i], "placement": r["placement"][i]}
            return obs, np.asarray(r["reward"], dtype=np.float32), dones, infos

        def action_masks(self):
            return self._masks

        def env_method(self, method_name, *args, indices=None, **kwargs):
            if method_name == "action_masks":
                return list(self._masks)
            raise NotImplementedError(method_name)

        def get_attr(self, attr_name, indices=None):
            return [None] * self.num_envs

        def set_attr(self, attr_name, value, indices=None):
            pass

        def env_is_wrapped(self, wrapper_class, indices=None):
            return [False] * self.num_envs

        def close(self):
            try:
                self.proc.stdin.write('{"cmd":"close"}\n')
                self.proc.stdin.flush()
                self.proc.wait(timeout=10)
            except Exception:
                self.proc.kill()

        def seed(self, seed=None):
            return [None] * self.num_envs

    return SimVecEnv()


# =====================================================================================
# Xuất ONNX
# =====================================================================================

def export_onnx(model, spec: dict, path: Path) -> Path:
    import torch

    policy = model.policy

    class Logits(torch.nn.Module):
        def __init__(self):
            super().__init__()
            self.p = policy

        def forward(self, obs):
            features = self.p.extract_features(obs, self.p.pi_features_extractor)
            return self.p.action_net(self.p.mlp_extractor.forward_actor(features))

    path.parent.mkdir(parents=True, exist_ok=True)
    m = Logits().eval()
    dummy = torch.zeros(1, spec["obsDim"], dtype=torch.float32)
    with torch.no_grad():
        try:
            torch.onnx.export(m, dummy, str(path), input_names=["obs"], output_names=["logits"],
                              dynamic_axes={"obs": {0: "batch"}, "logits": {0: "batch"}}, dynamo=False, opset_version=17)
        except TypeError:  # torch không còn exporter cũ
            torch.onnx.export(m, (dummy,), str(path), input_names=["obs"], output_names=["logits"], dynamo=True)
    # Kiểm tra file ONNX cho cùng logits với policy PyTorch (bộ chạy tham chiếu của onnx) – BalanceSim/C# dùng đúng file này.
    from onnx.reference import ReferenceEvaluator

    probe = torch.randn(4, spec["obsDim"], dtype=torch.float32).abs()
    with torch.no_grad():
        want = m(probe).numpy()
    got = ReferenceEvaluator(str(path)).run(None, {"obs": probe.numpy()})[0]
    if not np.allclose(want, got, atol=1e-4):
        raise RuntimeError(f"ONNX lệch PyTorch (max {np.abs(want - got).max():.2e}) – không dùng file {path}")
    path.with_suffix(".json").write_text(json.dumps({"unitIds": spec["unitIds"], "obsDim": spec["obsDim"],
                                                     "actionCount": spec["actionCount"]}), encoding="utf-8")
    return path


# =====================================================================================
# Đánh giá bằng BalanceSim
# =====================================================================================

def evaluate(model_path: Path, games: int, config: Path, vs: str = "heuristic", seed: int = 4242, sample: bool = True) -> dict:
    out = TOOL_DIR / "runs" / "rl" / "eval" / f"{model_path.stem}-{vs}-{games}{'-s' if sample else ''}"
    agents = ",".join([f"{'rls' if sample else 'rl'}:{model_path.resolve()}", vs, vs, vs])
    cmd = [str(SIM_EXE)] if SIM_EXE.exists() else ["dotnet", "run", "-c", "Release", "--"]
    cmd += ["run", "--config", str(config.resolve()), "--games", str(games), "--seed", str(seed), "--agents", agents,
            "--out", str(out), "--warmup", "200"]
    t = time.perf_counter()
    res = subprocess.run(cmd, cwd=SIM_DIR, capture_output=True, text=True, encoding="utf-8", errors="replace")
    if res.returncode != 0:
        raise RuntimeError(res.stderr[-800:] or res.stdout[-800:])
    s = json.loads((out / "summary.json").read_text(encoding="utf-8"))
    # Hạng theo ghế: ghế 0 (và 4k) là RL vì agents luân phiên theo ghế.
    games_rows = [json.loads(l) for l in (out / "games.jsonl").read_text(encoding="utf-8").splitlines() if l.strip()]
    rl_places = [p["placement"] for g in games_rows for p in g["players"] if p["agent"].startswith("rl:")]
    other = [p["placement"] for g in games_rows for p in g["players"] if not p["agent"].startswith("rl:")]
    return {"vs": vs, "games": games, "sample": sample, "rl_placement": float(np.mean(rl_places)), "rl_top1": rl_places.count(1) / len(rl_places),
            "others_placement": float(np.mean(other)), "seconds": time.perf_counter() - t,
            "ci95": 1.96 * float(np.std(rl_places)) / np.sqrt(len(rl_places))}


# =====================================================================================
# Huấn luyện
# =====================================================================================

def train(a) -> int:
    import torch
    from sb3_contrib import MaskablePPO
    from stable_baselines3.common.callbacks import BaseCallback
    from stable_baselines3.common.vec_env import VecMonitor

    torch.set_num_threads(max(1, min(4, torch.get_num_threads())))
    run_dir = TOOL_DIR / "runs" / "rl" / a.name
    run_dir.mkdir(parents=True, exist_ok=True)
    opponents = Opponents(a.self_play, a.seed, a.low_tier)
    env = VecMonitor(make_vec_env(Path(a.config).resolve(), a.envs, opponents, a.seed))
    spec = env.venv.sim_spec
    if a.resume:
        # Học tiếp từ model cũ (cùng không gian quan sát/hành động); pool self-play khởi đầu bằng checkpoint của nó.
        model = MaskablePPO.load(a.resume, env=env, learning_rate=a.lr, ent_coef=a.ent)
        for ck in sorted((Path(a.resume).parent / "pool").glob("ckpt_*.onnx"))[-4:]:
            opponents.add(ck)
    else:
        model = MaskablePPO("MlpPolicy", env, learning_rate=a.lr, n_steps=a.n_steps, batch_size=a.batch, n_epochs=4,
                            gamma=0.995, gae_lambda=0.95, ent_coef=a.ent, clip_range=0.2, seed=a.seed, verbose=0,
                            policy_kwargs={"net_arch": [int(x) for x in a.net.split(",")]})
    log_path = run_dir / "train.jsonl"
    log_f = log_path.open("w", encoding="utf-8")

    class Progress(BaseCallback):
        def __init__(self):
            super().__init__()
            self.places: list[int] = []
            self.next_pool = a.pool_every
            self.next_log = 50_000
            self.t0 = time.perf_counter()

        def _on_training_start(self) -> None:
            self.start = self.num_timesteps  # học tiếp: không tính bước của model cũ vào tốc độ

        def _on_step(self) -> bool:
            for info in self.locals["infos"]:
                if "placement" in info:
                    self.places.append(info["placement"])
            if self.num_timesteps >= self.next_log and self.places:
                row = {"steps": self.num_timesteps, "placement": float(np.mean(self.places[-500:])),
                       "top1": self.places[-500:].count(1) / len(self.places[-500:]), "episodes": len(self.places),
                       "fps": (self.num_timesteps - self.start) / (time.perf_counter() - self.t0), "pool": len(opponents.pool)}
                log_f.write(json.dumps(row) + "\n")
                log_f.flush()
                print(f"  {row['steps']:>8} bước · hạng TB {row['placement']:.2f} · top1 {row['top1']:.0%} · "
                      f"{row['fps']:.0f} bước/s · pool {row['pool']}", file=sys.stderr, flush=True)
                self.next_log += 50_000
            if self.num_timesteps >= self.next_pool:
                opponents.add(export_onnx(self.model, spec, run_dir / "pool" / f"ckpt_{self.num_timesteps}.onnx"))
                self.next_pool += a.pool_every
            return True

    print(f"Huấn luyện {a.name}: obs {spec['obsDim']}, {spec['actionCount']} hành động, {a.envs} env, {a.steps:,} bước",
          file=sys.stderr)
    model.learn(total_timesteps=a.steps, callback=Progress(), reset_num_timesteps=not a.resume)
    env.close()
    log_f.close()
    model.save(run_dir / "model.zip")
    final = export_onnx(model, spec, MODELS / f"rl-{a.name}.onnx")
    print(f"→ {final}", file=sys.stderr)
    if a.eval_games:
        for vs in ("heuristic", "search8"):
            r = evaluate(final, a.eval_games if vs == "heuristic" else max(100, a.eval_games // 5), Path(a.config), vs)
            print(json.dumps(r), file=sys.stderr)
            (run_dir / f"eval-{vs}.json").write_text(json.dumps(r, indent=1), encoding="utf-8")
    return 0


def main(argv=None) -> int:
    for stream in (sys.stdout, sys.stderr):
        try:
            stream.reconfigure(encoding="utf-8")
        except AttributeError:
            pass
    ap = argparse.ArgumentParser(prog="balance.rl")
    sub = ap.add_subparsers(dest="cmd", required=True)
    t = sub.add_parser("train")
    t.add_argument("--config", default=str(TOOL_DIR / "configs" / "base.json"))
    t.add_argument("--name", required=True)
    t.add_argument("--steps", type=int, default=2_000_000)
    t.add_argument("--envs", type=int, default=32)
    t.add_argument("--n-steps", type=int, default=256)
    t.add_argument("--batch", type=int, default=2048)
    t.add_argument("--lr", type=float, default=3e-4)
    t.add_argument("--ent", type=float, default=0.01)
    t.add_argument("--net", default="256,256")
    t.add_argument("--self-play", type=float, default=0.3, help="xác suất mỗi đối thủ là checkpoint cũ")
    t.add_argument("--pool-every", type=int, default=200_000)
    t.add_argument("--seed", type=int, default=1)
    t.add_argument("--eval-games", type=int, default=1000)
    t.add_argument("--resume", help="model.zip để học tiếp")
    t.add_argument("--low-tier", type=float, default=0.15, help="xác suất mỗi đối thủ là bot yếu (random/heuristic0)")
    e = sub.add_parser("eval")
    e.add_argument("model", type=Path)
    e.add_argument("--games", type=int, default=1000)
    e.add_argument("--vs", default="heuristic")
    e.add_argument("--config", default=str(TOOL_DIR / "configs" / "base.json"))
    a = ap.parse_args(argv)
    if a.cmd == "train":
        return train(a)
    print(json.dumps(evaluate(a.model, a.games, Path(a.config), a.vs), indent=1))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
