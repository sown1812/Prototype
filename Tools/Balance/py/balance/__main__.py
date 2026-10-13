"""
python -m balance <runs/ver> [--no-surrogate] [--l2 2.0] [--shap-rows 3000] [--publish]

Đầu vào: thư mục output của `BalanceSim run ... --battles`.
Đầu ra (cùng thư mục): report.md, report.json, surrogate_model.txt.
--publish: chép report.md sang Tools/Balance/reports/<tên thư mục run>-analysis.md (thư mục được commit).
"""
from __future__ import annotations

import argparse
import shutil
import sys
import time
from pathlib import Path

from . import metrics, report
from .data import load_run


def main(argv=None) -> int:
    for stream in (sys.stdout, sys.stderr):
        try:
            stream.reconfigure(encoding="utf-8")  # console Windows mặc định cp1252
        except AttributeError:
            pass
    ap = argparse.ArgumentParser(prog="balance", description="B3 metrics + B6 surrogate/SHAP trên games.jsonl")
    ap.add_argument("run_dir", type=Path)
    ap.add_argument("--no-surrogate", action="store_true", help="chỉ chạy B3 (vài giây)")
    ap.add_argument("--l2", type=float, default=2.0, help="phạt L2 của Bradley–Terry")
    ap.add_argument("--shap-rows", type=int, default=3000)
    ap.add_argument("--inter-rows", type=int, default=2000)
    ap.add_argument("--publish", action="store_true")
    a = ap.parse_args(argv)

    t0 = time.perf_counter()
    run = load_run(a.run_dir)
    print(f"{run.version}: {len(run.battles)} trận, {run.players['seed'].nunique()} ván ({time.perf_counter() - t0:.1f}s)",
          file=sys.stderr)
    m = metrics.analyze(run, l2=a.l2)
    print(f"B3 xong ({time.perf_counter() - t0:.1f}s)", file=sys.stderr)
    s = None
    if not a.no_surrogate:
        from . import surrogate  # import nặng (lightgbm, shap) – chỉ khi cần
        s = surrogate.analyze(run, m["fit"], shap_rows=a.shap_rows, inter_rows=a.inter_rows)
        print(f"B6 xong ({time.perf_counter() - t0:.1f}s)", file=sys.stderr)

    path = report.write(run.dir, m, s)
    print(path.read_text(encoding="utf-8").split("## Sức mạnh từng quân")[0])
    print(f"→ {path}")
    if a.publish:
        dst = Path(__file__).resolve().parents[2] / "reports" / f"{run.dir.name}-analysis.md"
        shutil.copyfile(path, dst)
        print(f"→ {dst}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
