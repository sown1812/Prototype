"""Chọn checkpoint L2: chấm mọi `pool/ckpt_*.json` của một lần học (và các policy so sánh) bằng combat-eval đấu L0 và L1.

    uv run python -m combat.select ../runs/combat-v4 --baseline ../models/combat-l2.json --seed 1 --pairs 200

Điểm = trung bình tỉ lệ thắng trước L0 và L1. Chọn trên bộ đề phát triển (seed 1); số báo cáo phải lấy trên bộ kiểm lại (seed 3)
vì chọn checkpoint trên chính bộ đề làm số bị lạc quan.
"""
from __future__ import annotations

import argparse
import re
import subprocess
import sys
from pathlib import Path

from .env import SIM_DIR, sim_cmd


def score(policy: Path, seed: int, pairs: int, out: Path, real: int = 0) -> tuple[float, float]:
    """(tỉ lệ thắng trước L0, trước L1) của policy; real > 0 = bộ đề cặp đội thật từ ngần ấy ván bot."""
    cmd = sim_cmd() + ["combat-eval", "--brains", f"rule,utility,rl:{policy.resolve()}", "--pairs", str(pairs), "--seed", str(seed),
                       "--out", str(out.resolve())] + (["--real", str(real)] if real else [])
    res = subprocess.run(cmd, cwd=SIM_DIR, capture_output=True, text=True, encoding="utf-8", errors="replace")
    if res.returncode != 0:
        raise RuntimeError(res.stderr[-800:] or res.stdout[-800:])
    rates = {}
    for line in (out / "report.md").read_text(encoding="utf-8").splitlines():
        m = re.match(r"\| (rule|utility) vs rl:\S+ \| \d+ \| ([\d.]+)%", line)
        if m:
            rates[m.group(1)] = 1 - float(m.group(2)) / 100
    return rates["rule"], rates["utility"]


def main(argv=None) -> int:
    for stream in (sys.stdout, sys.stderr):
        try:
            stream.reconfigure(encoding="utf-8")
        except AttributeError:
            pass
    ap = argparse.ArgumentParser(prog="combat.select")
    ap.add_argument("run", type=Path, help="runs/combat-<name>")
    ap.add_argument("--baseline", type=Path, action="append", default=[], help="policy so sánh (lặp được)")
    ap.add_argument("--seed", type=int, default=1)
    ap.add_argument("--pairs", type=int, default=200)
    ap.add_argument("--every", type=int, default=1, help="chỉ chấm 1 trong mỗi N checkpoint")
    ap.add_argument("--real", type=int, default=0, help="chấm trên cặp đội thật từ N ván bot (0 = đội ngẫu nhiên)")
    a = ap.parse_args(argv)

    ckpts = sorted(a.run.glob("pool/ckpt_*.json"), key=lambda p: int(p.stem.split("_")[1]))[::a.every]
    rows = []
    for p in a.baseline + ckpts:
        r0, r1 = score(p, a.seed, a.pairs, a.run / "select-eval", a.real)
        rows.append((p, r0, r1))
        print(f"{p.name:<22} vs L0 {r0:6.1%}  vs L1 {r1:6.1%}  TB {(r0 + r1) / 2:6.1%}", flush=True)
    best = max(rows[len(a.baseline):], key=lambda r: r[1] + r[2])
    print(f"→ tốt nhất: {best[0]}  (vs L0 {best[1]:.1%}, vs L1 {best[2]:.1%}; seed {a.seed}, {a.pairs} cặp)")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
