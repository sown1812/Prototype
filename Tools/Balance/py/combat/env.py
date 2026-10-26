"""
Môi trường giao tranh vector hoá qua `BalanceSim combat-serve` (JSON-lines). Một bước = một quyết định của một tướng phe học;
mọi tướng dùng chung một chính sách (parameter sharing). Quan sát / hành động / thưởng: GAME_DESIGN_TFT.md mục 7 và
`Assets/_Game/Scripts/Logic/Tft/Combat/CombatObs.cs` (173 số, 20 hành động có mask).
"""
from __future__ import annotations

import json
import subprocess
import sys
from pathlib import Path
from typing import Callable

import numpy as np

TOOL_DIR = Path(__file__).resolve().parents[2]
SIM_DIR = TOOL_DIR / "BalanceSim"
SIM_EXE = SIM_DIR / "bin" / "Release" / "net10.0" / ("BalanceSim.exe" if sys.platform == "win32" else "BalanceSim")

# Episode = {"size": số tướng mỗi bên, "opponent": "rule" | "utility" | "rl:<policy.json>", "maxStar": 1..3}
EpisodeFn = Callable[[], dict]


def sim_cmd() -> list[str]:
    return [str(SIM_EXE)] if SIM_EXE.exists() else ["dotnet", "run", "-c", "Release", "--"]


def make_vec_env(n_envs: int, episode: EpisodeFn, seed: int = 1):
    from gymnasium import spaces
    from stable_baselines3.common.vec_env import VecEnv

    class CombatVecEnv(VecEnv):
        def __init__(self):
            self.proc = subprocess.Popen(sim_cmd() + ["combat-serve", "--envs", str(n_envs)], cwd=SIM_DIR,
                                         stdin=subprocess.PIPE, stdout=subprocess.PIPE, text=True, encoding="utf-8")
            spec = self._call({"cmd": "spec"})
            self.sim_spec = spec
            obs_space = spaces.Box(-np.inf, np.inf, shape=(spec["obsDim"],), dtype=np.float32)
            super().__init__(n_envs, obs_space, spaces.Discrete(spec["actionCount"]))
            self._seed_counter = seed * 1_000_003
            self._masks = None
            self._actions = None
            self.teacher = None  # hành động UtilityBrain ở quyết định đang chờ (−1 = không biểu diễn được)

        def _call(self, obj):
            self.proc.stdin.write(json.dumps(obj) + "\n")
            self.proc.stdin.flush()
            line = self.proc.stdout.readline()
            if not line:
                raise RuntimeError("BalanceSim combat-serve đã thoát")
            r = json.loads(line)
            if "error" in r:
                raise RuntimeError(r["error"])
            return r

        def _next(self):
            s = list(range(self._seed_counter, self._seed_counter + self.num_envs))
            self._seed_counter += self.num_envs
            return {"seeds": s, "episodes": [episode() for _ in range(self.num_envs)]}

        def reset(self):
            r = self._call({"cmd": "reset", **self._next()})
            self._masks = np.asarray(r["mask"], dtype=bool)
            self.teacher = np.asarray(r["teacher"], dtype=np.int64)
            return np.asarray(r["obs"], dtype=np.float32)

        def step_async(self, actions):
            self._actions = [int(a) for a in actions]

        def step_wait(self):
            r = self._call({"cmd": "step", "actions": self._actions, **self._next()})
            obs = np.asarray(r["obs"], dtype=np.float32)
            self._masks = np.asarray(r["mask"], dtype=bool)
            self.teacher = np.asarray(r["teacher"], dtype=np.int64)
            dones = np.asarray(r["done"], dtype=bool)
            infos = [{} for _ in range(self.num_envs)]
            for i, d in enumerate(dones):
                if d:
                    # Server đã tự reset: obs là của trận mới; thưởng cuối đã nằm trong reward.
                    infos[i] = {"terminal_observation": obs[i], "outcome": r["outcome"][i]}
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

    return CombatVecEnv()
