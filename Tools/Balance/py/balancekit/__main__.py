"""CLI BalanceKit.

  python -m balancekit check-adapter --project ../projects/toy-deck.toml [--n 40] [--seed 1000] [--out report.md]
  python -m balancekit check-adapter --cmd "{python} -m balancekit.adapters.toy --preset deck"
  python -m balancekit describe --project ../projects/toy-deck.toml [--overrides f.json]
  python -m balancekit simulate --project ../projects/toy-deck.toml --seed 1000 --n 2000 --out ../runs/x [--overrides f] [--policy p]

Chạy từ Tools/Balance/py (hoặc đặt thư mục đó vào PYTHONPATH). Chỉ cần numpy.
"""
from __future__ import annotations

import argparse
import json
import shlex
import sys
from pathlib import Path

from .adapter import AdapterClient, AdapterError, Project
from .conformance import check_adapter, format_checks
from .overrides import load_overrides
from .schema import SchemaError


def _client(a) -> tuple[AdapterClient, str]:
    if a.project:
        pr = Project.load(a.project)
        return AdapterClient.from_project(pr), pr.name
    if a.cmd:
        return AdapterClient(shlex.split(a.cmd, posix=True), Path.cwd()), a.cmd
    raise SystemExit("cần --project <file.toml> hoặc --cmd \"<lệnh adapter>\"")


def main(argv: list[str] | None = None) -> int:
    if hasattr(sys.stdout, "reconfigure"):
        sys.stdout.reconfigure(encoding="utf-8")
    ap = argparse.ArgumentParser(prog="balancekit", description="BalanceKit – tự cân bằng tham số dùng chung nhiều game")
    sub = ap.add_subparsers(dest="command", required=True)

    def target(p):
        p.add_argument("--project", help="Tools/Balance/projects/<game>.toml")
        p.add_argument("--cmd", help="lệnh adapter (thay cho --project)")

    c = sub.add_parser("check-adapter", help="kiểm adapter đúng hợp đồng (C1–C8)")
    target(c)
    c.add_argument("--seed", type=int, default=1000)
    c.add_argument("--n", type=int, default=40)
    c.add_argument("--out", help="ghi bảng kết quả ra file .md")

    d = sub.add_parser("describe", help="in schema (đã kiểm luật)")
    target(d)
    d.add_argument("--overrides")

    s = sub.add_parser("simulate", help="chạy mô phỏng qua adapter, kiểm kết quả")
    target(s)
    s.add_argument("--seed", type=int, required=True)
    s.add_argument("--n", type=int, required=True)
    s.add_argument("--out", required=True)
    s.add_argument("--overrides")
    s.add_argument("--policy")

    a = ap.parse_args(argv)
    client, name = _client(a)
    try:
        with client:
            if a.command == "check-adapter":
                checks, _ = check_adapter(client, a.seed, a.n)
                text = f"# check-adapter: {name}\n\n{format_checks(checks)}\n"
                print(text)
                if a.out:
                    Path(a.out).parent.mkdir(parents=True, exist_ok=True)
                    Path(a.out).write_text(text, encoding="utf-8")
                return 1 if any(x.status == "fail" for x in checks) else 0
            ov = load_overrides(a.overrides) if a.overrides else None
            if a.command == "describe":
                client.describe()
                print(json.dumps(client.describe_raw(ov), ensure_ascii=False, indent=1))
                return 0
            r = client.simulate(a.seed, a.n, ov, a.policy, a.out)
            recs = r.records(client.schema)
            print(f"{a.n} ván → {len(recs)} record → {r.records_path}")
            print(json.dumps(r.metrics.get("metrics"), ensure_ascii=False))
            return 0
    except (AdapterError, SchemaError) as e:
        print(f"balancekit: {e}", file=sys.stderr)
        return 2


if __name__ == "__main__":
    sys.exit(main())
