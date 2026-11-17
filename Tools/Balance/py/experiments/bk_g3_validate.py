"""Nghiệm thu G3 – kiểm định V1–V10 trên Toy (3 cấu hình) + TFT → Tools/Balance/reports/bk-validate/.

  cd Tools/Balance/py && python -m experiments.bk_g3_validate [--only toy-pick,tft] [--summary-only]

TFT cần build trước: cd Tools/Balance/BalanceSim && dotnet build -c Release.
`--summary-only`: chỉ dựng lại README.md từ các validate.json đã có.
"""
from __future__ import annotations

import argparse
import json
from pathlib import Path

from balancekit.adapter import AdapterClient, Project
from balancekit.validate import ALL, LATER, Validator, write_outputs

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "reports" / "bk-validate"
GAMES = {"toy-pick": 8000, "toy-deck": 8000, "toy-ffa": 8000, "tft": 2000}  # số ván mỗi lần chạy


def run(game: str, n: int):
    pr = Project.load(ROOT / "projects" / f"{game}.toml")
    labels = pr.settings.get("labels", {})
    kinds = (pr.settings.get("measure") or {}).get("kinds")
    with AdapterClient.from_project(pr) as c:
        v = Validator(c, n, kinds, labels, tune_kinds=pr.tune_kinds, opt_cfg=pr.settings.get("optimize"))
        res = v.run_suite(list(ALL))
        meta = {"game": c.schema.game, "ván mỗi lần chạy": n, "seed": f"A = dev(0) = {v.seed_a}, B = dev(1) = {v.seed_b}",
                "chính sách": c.schema.default_policy, "loại record đo": ", ".join(kinds) if kinds else "tất cả",
                "tổng ván mô phỏng": v.games, "thời gian mô phỏng (giây)": round(v.sim_seconds)}
        write_outputs(res, OUT / game, c.schema.title, meta)


def summary():
    cols = list(ALL) + list(LATER)
    lines = ["# G3 – Kiểm định V1–V10 trên mọi adapter", "",
             "Lệnh: `cd Tools/Balance/py && python -m experiments.bk_g3_validate` (từng game: `python -m balancekit validate "
             "--project ../projects/<game>.toml --n N`). Định nghĩa và ngưỡng: `AUTO_BALANCE.md` §5.4.", "",
             "| Game | Ván/lần | " + " | ".join(cols) + " |", "|---|---|" + "---|" * len(cols)]
    notes = []
    for game in GAMES:
        f = OUT / game / "validate.json"
        if not f.exists():
            continue
        doc = json.loads(f.read_text(encoding="utf-8"))
        by = {r["id"]: r for r in doc["results"]}
        cells = []
        for k in cols:
            if k in by:
                st = by[k]["status"]
                cells.append(f"**{st}**" if st == "trượt" else st)
            else:
                cells.append("–")
        lines.append(f"| [`{game}`]({game}/report.md) | {doc['meta']['ván mỗi lần chạy']} | " + " | ".join(cells) + " |")
        for k in ("V3", "V6", "V7", "V8", "V9"):
            if k in by:
                notes.append(f"- `{game}` {k}: {by[k]['summary']}")
    lines += ["", "## Tóm tắt các mục chính", "", *notes, ""]
    OUT.mkdir(parents=True, exist_ok=True)
    (OUT / "README.md").write_text("\n".join(lines) + "\n", encoding="utf-8")
    print(OUT / "README.md")


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--only", help="danh sách game, vd toy-pick,tft")
    ap.add_argument("--summary-only", action="store_true")
    a = ap.parse_args()
    if not a.summary_only:
        for game in (a.only.split(",") if a.only else GAMES):
            print(f"== {game}")
            run(game, GAMES[game])
    summary()


if __name__ == "__main__":
    main()
