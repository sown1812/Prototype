"""
Khởi tạo chính sách L2 bằng học bắt chước UtilityBrain (L1) trước khi PPO tinh chỉnh.

PPO từ số 0 (combat-v1, 5M bước) chững ở mức dưới L0: chính sách học "lượn" lúc hồi đòn (đi gấp 6 lần L0). Ở đây
server trả kèm hành động của UtilityBrain ở mỗi quyết định (`teacher`); ta lái môi trường bằng hành động thầy (thêm
`--eps` hành động ngẫu nhiên cho đa dạng trạng thái, nhãn vẫn là của thầy), học actor bằng cross-entropy có mask và
critic bằng return chiết khấu, rồi lưu thành model MaskablePPO để `combat.train --resume` học tiếp.

    uv run python -m combat.bc --name bc1 --samples 1000000
    uv run python -m combat.train --name v2 --resume ../runs/combat-bc1/model.zip --lr 1e-4 --ent 0.003 --steps 5000000
"""
from __future__ import annotations

import argparse
import json
import sys
import time

import numpy as np

from .env import TOOL_DIR, make_vec_env
from .train import Curriculum, evaluate, export_policy


def collect(env, samples: int, eps: float, gamma: float, seed: int, student=None):
    """Lái bằng hành động thầy, hoặc bằng học trò (`student`, DAgger) – nhãn luôn là của thầy."""
    rng = np.random.default_rng(seed)
    n = env.num_envs
    steps = samples // n
    obs_buf = np.zeros((steps, n, env.observation_space.shape[0]), dtype=np.float16)
    mask_buf = np.zeros((steps, n, env.action_space.n), dtype=bool)
    label = np.zeros((steps, n), dtype=np.int64)
    rew = np.zeros((steps, n), dtype=np.float32)
    done = np.zeros((steps, n), dtype=bool)
    obs = env.reset()
    wins = []
    t0 = time.perf_counter()
    for t in range(steps):
        masks = env.action_masks()
        teach = env.teacher
        obs_buf[t], mask_buf[t], label[t] = obs, masks, teach
        if student is None:
            acts = teach.copy()
        else:
            acts, _ = student.predict(obs, action_masks=masks, deterministic=True)
            acts = np.asarray(acts, dtype=np.int64)
        for i in range(n):
            if acts[i] < 0 or rng.random() < eps:
                acts[i] = rng.choice(np.flatnonzero(masks[i]))
        env.step_async(acts)
        obs, r, d, infos = env.step_wait()
        rew[t], done[t] = r, d
        wins += [info["outcome"] for info in infos if "outcome" in info]
    # Return chiết khấu theo từng env (reset khi xong trận); bước cuối chưa xong lấy 0 – sai số nhỏ với buffer dài.
    ret = np.zeros_like(rew)
    acc = np.zeros(n, dtype=np.float32)
    for t in range(steps - 1, -1, -1):
        acc = rew[t] + gamma * acc * (~done[t])
        ret[t] = acc
    who = "thầy" if student is None else "học trò"
    print(f"thu {steps * n:,} mẫu trong {time.perf_counter() - t0:.0f}s · {who} lái, thắng {wins.count(1) / max(1, len(wins)):.0%} "
          f"({len(wins)} trận) · nhãn hợp lệ {np.mean(label >= 0):.1%}", file=sys.stderr)
    flat = lambda a: a.reshape(steps * n, *a.shape[2:])
    return flat(obs_buf), flat(mask_buf), flat(label), flat(ret)


def fit(model, obs, mask, label, ret, epochs: int, batch: int, lr: float, seed: int):
    import torch

    policy = model.policy
    opt = torch.optim.Adam(policy.parameters(), lr=lr)
    rng = np.random.default_rng(seed)
    valid = np.flatnonzero(label >= 0)
    for ep in range(epochs):
        rng.shuffle(valid)
        tot_ce = tot_v = acc = 0.0
        nb = 0
        for s in range(0, len(valid), batch):
            idx = valid[s:s + batch]
            o = torch.as_tensor(obs[idx].astype(np.float32))
            m = torch.as_tensor(mask[idx])
            y = torch.as_tensor(label[idx])
            g = torch.as_tensor(ret[idx])
            feats = policy.extract_features(o, policy.pi_features_extractor)
            lat_pi, lat_vf = policy.mlp_extractor(feats)
            logits = policy.action_net(lat_pi).masked_fill(~m, -1e8)
            ce = torch.nn.functional.cross_entropy(logits, y)
            v = policy.value_net(lat_vf).squeeze(-1)
            vl = torch.nn.functional.mse_loss(v, g)
            loss = ce + 0.5 * vl
            opt.zero_grad()
            loss.backward()
            torch.nn.utils.clip_grad_norm_(policy.parameters(), 0.5)
            opt.step()
            tot_ce += ce.item()
            tot_v += vl.item()
            acc += (logits.argmax(-1) == y).float().mean().item()
            nb += 1
        print(f"  epoch {ep + 1}/{epochs}: CE {tot_ce / nb:.3f} · khớp thầy {acc / nb:.1%} · value MSE {tot_v / nb:.4f}",
              file=sys.stderr, flush=True)


def main(argv=None) -> int:
    for stream in (sys.stdout, sys.stderr):
        try:
            stream.reconfigure(encoding="utf-8")
        except AttributeError:
            pass
    ap = argparse.ArgumentParser(prog="combat.bc")
    ap.add_argument("--name", default="bc1")
    ap.add_argument("--samples", type=int, default=1_000_000)
    ap.add_argument("--envs", type=int, default=32)
    ap.add_argument("--eps", type=float, default=0.1)
    ap.add_argument("--gamma", type=float, default=0.99)
    ap.add_argument("--epochs", type=int, default=6)
    ap.add_argument("--batch", type=int, default=4096)
    ap.add_argument("--lr", type=float, default=1e-3)
    ap.add_argument("--net", default="128,128")
    ap.add_argument("--seed", type=int, default=1)
    ap.add_argument("--eval-pairs", type=int, default=200)
    ap.add_argument("--dagger", type=int, default=2, help="số vòng DAgger sau vòng thầy lái (mỗi vòng thêm --samples mẫu)")
    a = ap.parse_args(argv)

    import torch
    from sb3_contrib import MaskablePPO

    torch.set_num_threads(max(1, min(8, torch.get_num_threads())))
    run_dir = TOOL_DIR / "runs" / f"combat-{a.name}"
    run_dir.mkdir(parents=True, exist_ok=True)
    cur = Curriculum(self_play=0.0, seed=a.seed)
    cur.progress = 1.0  # trộn cỡ đội như cuối giáo trình, đối thủ L0/L1
    env = make_vec_env(a.envs, cur, a.seed + 77)
    spec = env.sim_spec
    model = MaskablePPO("MlpPolicy", env, gamma=a.gamma, seed=a.seed, verbose=0,
                        policy_kwargs={"net_arch": [int(x) for x in a.net.split(",")]})
    data = collect(env, a.samples, a.eps, a.gamma, a.seed)
    fit(model, *data, epochs=a.epochs, batch=a.batch, lr=a.lr, seed=a.seed)
    for k in range(a.dagger):
        new = collect(env, a.samples, a.eps, a.gamma, a.seed + 1 + k, student=model)
        data = tuple(np.concatenate([old, add]) for old, add in zip(data, new))
        print(f"DAgger vòng {k + 1}: {len(data[0]):,} mẫu", file=sys.stderr)
        fit(model, *data, epochs=max(2, a.epochs // 2), batch=a.batch, lr=a.lr / 2, seed=a.seed + k)
    env.close()
    model.save(run_dir / "model.zip")
    policy = export_policy(model, spec, run_dir / "policy.json", onnx=True)
    print(f"→ {policy}", file=sys.stderr)
    if a.eval_pairs:
        report = evaluate(policy, run_dir / "eval", a.eval_pairs)
        (run_dir / "eval.md").write_text(report, encoding="utf-8")
        print(report, file=sys.stderr)
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
