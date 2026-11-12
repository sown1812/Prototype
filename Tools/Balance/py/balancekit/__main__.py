"""CLI BalanceKit.

  python -m balancekit check-adapter --project ../projects/toy-deck.toml [--n 40] [--seed 1000] [--out report.md]
  python -m balancekit check-adapter --cmd "{python} -m balancekit.adapters.toy --preset deck"
  python -m balancekit describe --project ../projects/toy-deck.toml [--overrides f.json]
  python -m balancekit simulate --project ../projects/toy-deck.toml --seed 1000 --n 2000 --out ../runs/x [--overrides f] [--policy p]
  python -m balancekit measure  --project ../projects/toy-ffa.toml --seed 4000000 --n 10000 [--out ../runs/toy-ffa-measure] [--records DIR]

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
from .measure import measure, write_outputs
from .overrides import load_overrides
from .schema import SchemaError
from .seeds import report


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

    m = sub.add_parser("measure", help="G1: đo Δ đã khử nhiễu + nhãn + chỉ số hệ thống")
    target(m)
    m.add_argument("--seed", type=int, default=report(0), help="mặc định seeds.report(0) = 4.000.000")
    m.add_argument("--n", type=int, default=2000)
    m.add_argument("--overrides")
    m.add_argument("--policy")
    m.add_argument("--out", help="mặc định ../runs/<game>-measure-s<seed>")
    m.add_argument("--records", help="dùng records.jsonl + metrics.json có sẵn trong thư mục này, không mô phỏng lại")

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
            if a.command == "measure":
                return _measure(a, client, ov, name)
            r = client.simulate(a.seed, a.n, ov, a.policy, a.out)
            recs = r.records(client.schema)
            print(f"{a.n} ván → {len(recs)} record → {r.records_path}")
            print(json.dumps(r.metrics.get("metrics"), ensure_ascii=False))
            return 0
    except (AdapterError, SchemaError) as e:
        print(f"balancekit: {e}", file=sys.stderr)
        return 2


def _measure(a, client: AdapterClient, ov, name: str) -> int:
    from .adapter import SimResult

    schema = client.schema
    out = Path(a.out or Path(__file__).resolve().parents[2] / "runs" / f"{schema.game}-measure-s{a.seed}")
    if a.records:
        d = Path(a.records)
        metrics = json.loads((d / "metrics.json").read_text(encoding="utf-8"))
        res = SimResult(d / "records.jsonl", metrics, metrics.get("effective") or {})
    else:
        res = client.simulate(a.seed, a.n, ov, a.policy, out)
    recs = res.records(schema)
    if a.policy:
        recs = [r for r in recs if all(s.policy in (None, a.policy) for s in r.sides)]
    labels, kinds = {}, None
    if a.project:
        settings = Project.load(a.project).settings
        labels = settings.get("labels", {})
        kinds = (settings.get("measure") or {}).get("kinds")
    if kinds:  # vd TFT chỉ đo theo trận PvP, record ffa (cả ván) chỉ để tham khảo
        recs = [r for r in recs if r.kind in kinds]
    m = measure(schema, recs, res.metrics, labels)
    meta = {"seed": res.metrics.get("seed"), "ván": res.metrics.get("n"),
            "chính sách": a.policy or res.metrics.get("policy") or schema.default_policy,
            "overrides": a.overrides or "không", "loại record": ", ".join(kinds) if kinds else "tất cả"}
    write_outputs(m, out, schema.title, meta)
    flagged = sorted(m.flagged(), key=lambda c: -abs(c.delta))
    print(f"{name}: {len(recs)} record → {out / 'report.md'}")
    for c in flagged:
        print(f"  {c.label:4s} {c.id:16s} Δ {c.delta:+.1f} [{c.lo:+.1f}, {c.hi:+.1f}]  (thô {c.raw - 50:+.1f}, n {c.n})")
    if not flagged:
        print("  không có thành phần OP/Yếu")
    return 0


if __name__ == "__main__":
    sys.exit(main())
