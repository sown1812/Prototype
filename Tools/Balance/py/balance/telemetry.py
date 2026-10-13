"""
B10 – dữ liệu người chơi thật từ game server (`<DATA_DIR>/telemetry/games-*.jsonl`, cùng schema với games.jsonl của sim).

    # gom thành một "run" để dùng lại toàn bộ B3/B6/B7
    uv run python -m balance.telemetry collect <thư mục telemetry> --config ../configs/base.json --out ../runs/live-v1
        [--version v1] [--variant a] [--min-humans 1]
    uv run python -m balance ../runs/live-v1

    # so thật với sim: quân lệch (bot thiếu chiến thuật / người chơi chưa hiểu quân) + ước lượng kết hợp
    uv run python -m balance.telemetry compare ../runs/live-v1 ../runs/b3-search-v2 [--tau 30]
"""
from __future__ import annotations

import argparse
import json
import sys
from pathlib import Path

import numpy as np

from . import metrics
from .data import load_run
from .stats import Z95

DRIFT_ELO = 40.0
MIN_LIVE = 100  # dưới mức này CI của hồi quy L2 hẹp giả tạo (ước lượng bị kéo về 0) → không dùng dữ liệu thật


def collect(sources: list[Path], config: Path, out: Path, version: str | None, variant: str | None,
            min_humans: int) -> dict:
    files = []
    for s in sources:
        files += sorted(s.glob("games-*.jsonl")) if s.is_dir() else [s]
    if not files:
        raise SystemExit(f"Không thấy file telemetry trong {', '.join(map(str, sources))}")
    kept = skipped = 0
    versions, variants = {}, {}
    out.mkdir(parents=True, exist_ok=True)
    with open(out / "games.jsonl", "w", encoding="utf-8") as w:
        for f in files:
            for line in f.read_text(encoding="utf-8").splitlines():
                if not line.strip():
                    continue
                g = json.loads(line)
                versions[g.get("balanceVersion", "?")] = versions.get(g.get("balanceVersion", "?"), 0) + 1
                variants[g.get("variant", "?")] = variants.get(g.get("variant", "?"), 0) + 1
                if (version and g.get("balanceVersion") != version) or (variant and g.get("variant") != variant) \
                        or g.get("humans", 0) < min_humans:
                    skipped += 1
                    continue
                w.write(line + "\n")
                kept += 1
    if not version and len(versions) > 1:
        print(f"⚠ Có {len(versions)} phiên bản cân bằng trong telemetry {versions} – lọc bằng --version để không trộn số liệu.",
              file=sys.stderr)
    cfg = json.loads(config.read_text(encoding="utf-8"))
    cfg["version"] = out.name
    (out / "config.json").write_text(json.dumps(cfg, ensure_ascii=False, indent=2), encoding="utf-8")
    return {"files": len(files), "kept": kept, "skipped": skipped, "versions": versions, "variants": variants}


def compare(live_dir: Path, sim_dir: Path, tau: float) -> str:
    live = metrics.analyze(load_run(live_dir), bands=False)
    sim = metrics.analyze(load_run(sim_dir), bands=False)
    tl, ts = live["table"], sim["table"]
    rows = []
    for u in tl.index:
        if u not in ts.index:
            continue
        el, cl = tl.loc[u, "elo_eff"], tl.loc[u, "elo_eff_ci"]
        es, cs = ts.loc[u, "elo_eff"], ts.loc[u, "elo_eff_ci"]
        if np.isnan(el) or np.isnan(es):
            continue
        n_live = int(tl.loc[u, "present"])
        vl = (cl / Z95) ** 2 if n_live >= MIN_LIVE else float("inf")
        # Sim là prior: thêm phương sai "sai số mô hình" tau² – bot không phải người, sim chính xác không có nghĩa là đúng.
        vs = (cs / Z95) ** 2 + tau ** 2
        post = (es / vs + el / vl) / (1 / vs + 1 / vl)
        post_ci = Z95 * np.sqrt(1 / (1 / vs + 1 / vl))
        diff = el - es
        diff_ci = Z95 * np.sqrt(vl + (cs / Z95) ** 2)
        drift = n_live >= metrics.MIN_PRESENT and abs(diff) > DRIFT_ELO and abs(diff) > diff_ci
        rows.append((u, tl.loc[u, "name"], int(tl.loc[u, "tier"]), n_live, es, el, cl, diff, diff_ci,
                     post, post_ci, drift))
    # Quân đủ mẫu thật lên trước, rồi theo độ lệch.
    rows.sort(key=lambda r: (r[3] < metrics.MIN_PRESENT, -abs(r[7])))
    ml, ms = live["meta"], sim["meta"]
    L = [f"# Thật vs sim: `{live_dir.name}` ↔ `{sim_dir.name}`", "",
         f"- Ván thật: {ml['games']} ({ml['battles']} trận) · sim: {ms['games']} ván",
         f"- Hoà: thật {ml['draw_rate']:.1%} · sim {ms['draw_rate']:.1%} · lượt TB/trận {ml['avg_turns']:.1f} vs {ms['avg_turns']:.1f}",
         f"- **Elo kết hợp** = trung bình theo độ chính xác của sim (prior, thêm sai số mô hình τ = {tau:.0f} Elo) và dữ liệu thật – "
         "quân ít mẫu thật vẫn có ước lượng hợp lý, quân nhiều mẫu thật thì dữ liệu thật thắng.",
         f"- ⚠ **Lệch**: |thật − sim| > {DRIFT_ELO:.0f} Elo và ngoài CI → bot đang thiếu (hoặc thừa) một chiến thuật với quân này, "
         "hoặc người chơi chưa hiểu quân. Xem trận thật bằng `balance.advisor` / get_battles trước khi chỉnh số.", "",
         "| Quân | Tier | n trận thật | Elo sim | Elo thật ± CI | Lệch ± CI | Elo kết hợp ± CI | |", "|---|---|---|---|---|---|---|---|"]
    for u, name, tier, n, es, el, cl, d, dci, post, pci, drift in rows:
        note = "⚠ lệch" if drift else ("ít mẫu thật" if n < metrics.MIN_PRESENT else "")
        live = f"{el:+.0f} ± {cl:.0f}" if n >= MIN_LIVE else "–"
        diff = f"{d:+.0f} ± {dci:.0f}" if n >= MIN_LIVE else "–"
        L.append(f"| {name} | {tier} | {n} | {es:+.0f} | {live} | {diff} | {post:+.0f} ± {pci:.0f} | {note} |")
    md = "\n".join(L) + "\n"
    (live_dir / "drift.md").write_text(md, encoding="utf-8")
    return md


def main(argv=None) -> int:
    for stream in (sys.stdout, sys.stderr):
        try:
            stream.reconfigure(encoding="utf-8")
        except AttributeError:
            pass
    ap = argparse.ArgumentParser(prog="balance.telemetry")
    sub = ap.add_subparsers(dest="cmd", required=True)
    c = sub.add_parser("collect", help="gom telemetry thành một run")
    c.add_argument("sources", nargs="+", type=Path)
    c.add_argument("--config", type=Path, required=True, help="config cân bằng server đang chạy (BalanceSim format)")
    c.add_argument("--out", type=Path, required=True)
    c.add_argument("--version", help="chỉ lấy ván có balanceVersion này")
    c.add_argument("--variant", help="chỉ lấy nhánh A/B này (a|b)")
    c.add_argument("--min-humans", type=int, default=1)
    d = sub.add_parser("compare", help="so run thật với run sim")
    d.add_argument("live", type=Path)
    d.add_argument("sim", type=Path)
    d.add_argument("--tau", type=float, default=30.0, help="sai số mô hình của sim (Elo) khi làm prior")
    a = ap.parse_args(argv)
    if a.cmd == "collect":
        info = collect(a.sources, a.config, a.out, a.version, a.variant, a.min_humans)
        print(json.dumps(info, ensure_ascii=False))
        print(f"→ {a.out} (phân tích: python -m balance {a.out})")
    else:
        print(compare(a.live, a.sim, a.tau))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
