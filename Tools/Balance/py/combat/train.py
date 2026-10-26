"""
Huấn luyện chính sách giao tranh L2 (GAME_DESIGN_TFT.md mục 7): MaskablePPO, một chính sách dùng chung cho mọi tướng,
giáo trình 1v1 → 3v3 → đội đầy đủ, đối thủ RuleBrain (L0) / UtilityBrain (L1) / checkpoint cũ của chính nó.

    uv run python -m combat.train --name v1 --steps 3000000
    uv run python -m combat.train --eval ../runs/combat-v1/policy.json      # chỉ đánh giá bằng combat-eval

Đầu ra `runs/combat-<name>/`: `train.jsonl` (đường cong học), `pool/ckpt_*.json`, `model.zip`, `policy.json` (trọng số cho
RlBrain C#), `policy.onnx` (đối chiếu), `eval.md` (combat-eval rule vs utility vs rl). Bản dùng trong game: `models/combat-<name>.json`.
"""
from __future__ import annotations

import argparse
import json
import random
import shutil
import subprocess
import sys
import time
from pathlib import Path

import numpy as np

from .env import SIM_DIR, TOOL_DIR, make_vec_env, sim_cmd

MODELS = TOOL_DIR / "models"


class Curriculum:
    """Chọn cỡ đội và đối thủ cho mỗi trận theo tiến độ huấn luyện (0..1)."""

    def __init__(self, self_play: float, seed: int, late_sizes: str | None = None, rule_share: float | None = None,
                 max_star: int = 2, real_share: float = 0.0, margin: float = 0.0):
        self.progress = 0.0
        self.pool: list[str] = []
        self.self_play = self_play
        self.rng = random.Random(seed)
        # "8:0.4,5:0.25,…" – phân bố cỡ đội sau giai đoạn khởi động (None = mặc định 8/5/3/1 = 60/20/10/10%).
        self.late_sizes = [(int(k), float(v)) for k, v in (x.split(":") for x in late_sizes.split(","))] if late_sizes else None
        self.rule_share = rule_share
        self.max_star = max_star
        self.real_share = real_share
        self.margin = margin

    def size(self) -> int:
        p, r = self.progress, self.rng.random()
        if p < 0.08:
            return 1
        if p < 0.25:
            return 1 if r < 0.3 else 3
        if self.late_sizes:
            acc = 0.0
            for size, w in self.late_sizes:
                acc += w
                if r < acc:
                    return size
            return self.late_sizes[-1][0]
        return 8 if r < 0.6 else 5 if r < 0.8 else 3 if r < 0.9 else 1

    def opponent(self) -> str:
        r = self.rng.random()
        if self.pool and r < self.self_play:
            return "rl:" + self.rng.choice(self.pool)
        # Đầu giáo trình đánh L0 nhiều hơn; về sau L1 là đối thủ chính.
        late_rule = 0.4 if self.rule_share is None else self.rule_share
        return "rule" if self.rng.random() < (0.7 if self.progress < 0.25 else late_rule) else "utility"

    def __call__(self) -> dict:
        ep = {"size": self.size(), "opponent": self.opponent(), "maxStar": self.max_star, "margin": self.margin}
        # Đội thật chỉ sau giai đoạn khởi động (đội thật thường đông, không hợp giáo trình 1v1).
        if self.progress >= 0.25 and self.rng.random() < self.real_share:
            ep["real"] = True
        return ep


# =====================================================================================
# Xuất chính sách
# =====================================================================================

def policy_layers(model) -> list[dict]:
    """Các lớp Linear của nhánh actor (policy_net → action_net) theo thứ tự, kèm hàm kích hoạt sau mỗi lớp."""
    import torch

    p = model.policy
    mods = list(p.mlp_extractor.policy_net) + [p.action_net]
    layers = []
    for i, m in enumerate(mods):
        if isinstance(m, torch.nn.Linear):
            nxt = mods[i + 1] if i + 1 < len(mods) else None
            act = "tanh" if isinstance(nxt, torch.nn.Tanh) else "none"
            if nxt is not None and not isinstance(nxt, (torch.nn.Tanh, torch.nn.Linear)):
                raise RuntimeError(f"kích hoạt {type(nxt).__name__} chưa hỗ trợ trong RlPolicy")
            layers.append({"in": m.in_features, "out": m.out_features, "act": act,
                           "w": m.weight.detach().cpu().numpy().astype(np.float32).ravel().tolist(),
                           "b": m.bias.detach().cpu().numpy().astype(np.float32).tolist()})
    return layers


def load_policy_layers(model, path: Path) -> None:
    """Ngược với policy_layers: chép trọng số actor từ policy JSON (RlPolicy) vào model – value net giữ nguyên."""
    import torch

    layers = json.loads(path.read_text(encoding="utf-8"))["layers"]
    p = model.policy
    linears = [m for m in list(p.mlp_extractor.policy_net) + [p.action_net] if isinstance(m, torch.nn.Linear)]
    if len(linears) != len(layers):
        raise RuntimeError(f"{path}: {len(layers)} lớp, model có {len(linears)}")
    with torch.no_grad():
        for m, l in zip(linears, layers):
            if (m.out_features, m.in_features) != (l["out"], l["in"]):
                raise RuntimeError(f"{path}: lớp {l['in']}→{l['out']} không khớp {m.in_features}→{m.out_features}")
            m.weight.copy_(torch.tensor(l["w"], dtype=torch.float32).reshape(l["out"], l["in"]))
            m.bias.copy_(torch.tensor(l["b"], dtype=torch.float32))


def numpy_forward(layers: list[dict], obs: np.ndarray) -> np.ndarray:
    x = obs.astype(np.float32)
    for l in layers:
        w = np.asarray(l["w"], dtype=np.float32).reshape(l["out"], l["in"])
        x = x @ w.T + np.asarray(l["b"], dtype=np.float32)
        if l["act"] == "tanh":
            x = np.tanh(x)
    return x


def export_policy(model, spec: dict, path: Path, onnx: bool = False) -> Path:
    """Ghi JSON cho RlBrain (kiểm tra khớp logit PyTorch trên 1000 quan sát ngẫu nhiên); onnx=True ghi thêm .onnx cạnh đó."""
    import torch

    layers = policy_layers(model)
    probe = np.random.default_rng(0).normal(0, 1, size=(1000, spec["obsDim"])).astype(np.float32)
    with torch.no_grad():
        obs_t = torch.as_tensor(probe)
        feats = model.policy.extract_features(obs_t, model.policy.pi_features_extractor)
        want = model.policy.action_net(model.policy.mlp_extractor.forward_actor(feats)).numpy()
    got = numpy_forward(layers, probe)
    if not np.allclose(want, got, atol=1e-4):
        raise RuntimeError(f"trọng số xuất lệch PyTorch (max {np.abs(want - got).max():.2e})")
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(json.dumps({"obsDim": spec["obsDim"], "actionCount": spec["actionCount"], "layers": layers}), encoding="utf-8")

    if onnx:
        policy = model.policy

        class Logits(torch.nn.Module):
            def __init__(self):
                super().__init__()
                self.p = policy

            def forward(self, obs):
                f = self.p.extract_features(obs, self.p.pi_features_extractor)
                return self.p.action_net(self.p.mlp_extractor.forward_actor(f))

        dummy = torch.zeros(1, spec["obsDim"], dtype=torch.float32)
        with torch.no_grad():
            try:
                torch.onnx.export(Logits().eval(), dummy, str(path.with_suffix(".onnx")), input_names=["obs"], output_names=["logits"],
                                  dynamic_axes={"obs": {0: "batch"}, "logits": {0: "batch"}}, dynamo=False, opset_version=17)
            except TypeError:
                torch.onnx.export(Logits().eval(), (dummy,), str(path.with_suffix(".onnx")), input_names=["obs"],
                                  output_names=["logits"], dynamo=True)
    return path


# =====================================================================================
# Đánh giá
# =====================================================================================

def evaluate(policy: Path, out: Path, pairs: int = 200, seed: int = 1) -> str:
    """combat-eval rule vs utility vs rl trên bộ đề cố định; trả nội dung report.md."""
    cmd = sim_cmd() + ["combat-eval", "--brains", f"rule,utility,rl:{policy.resolve()}", "--pairs", str(pairs),
                       "--seed", str(seed), "--out", str(out.resolve())]
    res = subprocess.run(cmd, cwd=SIM_DIR, capture_output=True, text=True, encoding="utf-8", errors="replace")
    if res.returncode != 0:
        raise RuntimeError(res.stderr[-800:] or res.stdout[-800:])
    return (out / "report.md").read_text(encoding="utf-8")


# =====================================================================================
# Huấn luyện
# =====================================================================================

def train(a) -> int:
    import torch
    from sb3_contrib import MaskablePPO
    from stable_baselines3.common.callbacks import BaseCallback

    torch.set_num_threads(max(1, min(4, torch.get_num_threads())))
    run_dir = TOOL_DIR / "runs" / f"combat-{a.name}"
    run_dir.mkdir(parents=True, exist_ok=True)
    cur = Curriculum(a.self_play, a.seed, a.late_sizes, a.rule_share, a.max_star, a.real_share, a.margin)
    env = make_vec_env(a.envs, cur, a.seed)
    spec = env.sim_spec
    # Giảm tuyến tính lr → lr_final (SB3 truyền phần tiến độ còn lại 1 → 0).
    lr = a.lr if a.lr_final is None else (lambda left: a.lr_final + (a.lr - a.lr_final) * left)
    if a.resume:
        model = MaskablePPO.load(a.resume, env=env, learning_rate=lr, ent_coef=a.ent, n_steps=a.n_steps,
                                 batch_size=a.batch, n_epochs=4, gamma=a.gamma)
        cur.pool = [str(p.resolve()) for p in sorted((Path(a.resume).parent / "pool").glob("ckpt_*.json"))[-6:]]
    else:
        model = MaskablePPO("MlpPolicy", env, learning_rate=lr, n_steps=a.n_steps, batch_size=a.batch, n_epochs=4,
                            gamma=a.gamma, gae_lambda=0.95, ent_coef=a.ent, clip_range=0.2, seed=a.seed, verbose=0,
                            policy_kwargs={"net_arch": [int(x) for x in a.net.split(",")]})
    if a.init_policy:
        load_policy_layers(model, a.init_policy)
        print(f"Actor khởi tạo từ {a.init_policy}", file=sys.stderr)
    log_f = (run_dir / "train.jsonl").open("a" if a.resume and not a.init_policy else "w", encoding="utf-8")

    class Progress(BaseCallback):
        def __init__(self):
            super().__init__()
            self.outcomes: list[int] = []
            self.next_log = a.log_every
            self.next_pool = a.pool_every
            self.t0 = time.perf_counter()

        def _on_training_start(self) -> None:
            self.start = self.num_timesteps
            self.next_log = self.start + a.log_every
            self.next_pool = self.start + a.pool_every

        def _on_step(self) -> bool:
            cur.progress = min(1.0, a.start_progress + (1 - a.start_progress) * (self.num_timesteps - self.start) / a.steps)
            for info in self.locals["infos"]:
                if "outcome" in info:
                    self.outcomes.append(info["outcome"])
            if self.num_timesteps >= self.next_log and self.outcomes:
                last = self.outcomes[-1000:]
                row = {"steps": self.num_timesteps, "progress": round(cur.progress, 3), "win": last.count(1) / len(last),
                       "draw": last.count(0) / len(last), "episodes": len(self.outcomes),
                       "fps": round((self.num_timesteps - self.start) / (time.perf_counter() - self.t0)), "pool": len(cur.pool)}
                log_f.write(json.dumps(row) + "\n")
                log_f.flush()
                print(f"  {row['steps']:>9} bước · thắng {row['win']:.0%} (1000 trận gần nhất, đối thủ trộn) · "
                      f"{row['fps']} bước/s · pool {row['pool']}", file=sys.stderr, flush=True)
                self.next_log += a.log_every
            if self.num_timesteps >= self.next_pool:
                ck = export_policy(self.model, spec, run_dir / "pool" / f"ckpt_{self.num_timesteps}.json")
                cur.pool = (cur.pool + [str(ck.resolve())])[-6:]
                self.next_pool += a.pool_every
            return True

    print(f"Huấn luyện combat-{a.name}: obs {spec['obsDim']}, {spec['actionCount']} hành động, {a.envs} env, "
          f"{a.steps:,} bước, mạng {a.net}", file=sys.stderr)
    # Actor mới (--init-policy) = buổi học mới: đếm lại từ 0 để lịch lr và tên checkpoint bắt đầu đúng.
    model.learn(total_timesteps=a.steps, callback=Progress(), reset_num_timesteps=not a.resume or a.init_policy is not None)
    env.close()
    log_f.close()
    model.save(run_dir / "model.zip")
    policy = export_policy(model, spec, run_dir / "policy.json", onnx=True)
    MODELS.mkdir(exist_ok=True)
    shutil.copy(policy, MODELS / f"combat-{a.name}.json")
    print(f"→ {policy}", file=sys.stderr)
    if a.eval_pairs:
        report = evaluate(policy, run_dir / "eval", a.eval_pairs)
        (run_dir / "eval.md").write_text(report, encoding="utf-8")
        print(report, file=sys.stderr)
    return 0


def main(argv=None) -> int:
    for stream in (sys.stdout, sys.stderr):
        try:
            stream.reconfigure(encoding="utf-8")
        except AttributeError:
            pass
    ap = argparse.ArgumentParser(prog="combat.train")
    ap.add_argument("--name", default="v1")
    ap.add_argument("--steps", type=int, default=3_000_000)
    ap.add_argument("--envs", type=int, default=32)
    ap.add_argument("--n-steps", type=int, default=256)
    ap.add_argument("--batch", type=int, default=4096)
    ap.add_argument("--lr", type=float, default=3e-4)
    ap.add_argument("--ent", type=float, default=0.01)
    ap.add_argument("--gamma", type=float, default=0.99)
    ap.add_argument("--net", default="128,128")
    ap.add_argument("--self-play", type=float, default=0.2, help="xác suất đối thủ là checkpoint cũ")
    ap.add_argument("--pool-every", type=int, default=300_000)
    ap.add_argument("--late-sizes", help='phân bố cỡ đội sau khởi động, vd "8:0.4,5:0.25,3:0.2,2:0.15"')
    ap.add_argument("--rule-share", type=float, help="tỉ lệ đối thủ L0 trong phần không tự đấu sau khởi động (mặc định 0.4)")
    ap.add_argument("--max-star", type=int, default=2, help="sao tối đa mỗi đội (ngẫu nhiên 1..max)")
    ap.add_argument("--real-share", type=float, default=0.0, help="tỉ lệ trận dùng cặp đội thật từ ván 8 bot (sau khởi động)")
    ap.add_argument("--margin", type=float, default=0.0, help="thưởng thêm theo phần sao còn sống cuối trận (thắng +, thua −)")
    ap.add_argument("--log-every", type=int, default=50_000)
    ap.add_argument("--seed", type=int, default=1)
    ap.add_argument("--eval-pairs", type=int, default=200)
    ap.add_argument("--resume", help="model.zip để học tiếp (vd từ combat.bc)")
    ap.add_argument("--init-policy", type=Path, help="policy JSON (vd models/combat-l2.json) chép đè actor sau --resume")
    ap.add_argument("--lr-final", type=float, help="giảm tuyến tính learning rate tới giá trị này cuối buổi học")
    ap.add_argument("--start-progress", type=float, default=0.0, help="bắt đầu giáo trình ở mức này (0..1) – 0.25 bỏ qua 1v1/3v3")
    ap.add_argument("--eval", type=Path, help="chỉ đánh giá policy.json bằng combat-eval")
    a = ap.parse_args(argv)
    if a.eval:
        print(evaluate(a.eval, a.eval.parent / "eval", a.eval_pairs))
        return 0
    return train(a)


if __name__ == "__main__":
    raise SystemExit(main())
