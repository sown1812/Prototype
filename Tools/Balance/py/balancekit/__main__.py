"""CLI BalanceKit.

  python -m balancekit check-adapter --project ../projects/toy-deck.toml [--n 40] [--seed 1000] [--out report.md]
  python -m balancekit check-adapter --cmd "{python} -m balancekit.adapters.toy --preset deck"
  python -m balancekit describe --project ../projects/toy-deck.toml [--overrides f.json]
  python -m balancekit simulate --project ../projects/toy-deck.toml --seed 1000 --n 2000 --out ../runs/x [--overrides f] [--policy p]
  python -m balancekit measure  --project ../projects/toy-ffa.toml --seed 4000000 --n 10000 [--out ../runs/toy-ffa-measure] [--records DIR]
  python -m balancekit attribute --project ../projects/toy-deck.toml --n 4000 [--max-flagged 12] [--out DIR]
  python -m balancekit balance  --project ../projects/toy-deck.toml --optimizer greedy|cmaes|bayes --budget 20000 [--n-eval 600] [--out DIR]
  python -m balancekit report   ../runs/<game>-balance-greedy                 # dựng lại report.md/html từ balance.json
  python -m balancekit validate --project ../projects/toy-ffa.toml --n 5000 [--suite all|V1,V3,V6] [--optimizer greedy] [--out DIR]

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
from .trust import NEED_BALANCE, NEED_MEASURE

RUNS = Path(__file__).resolve().parents[2] / "runs"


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

    m = sub.add_parser("measure", help="G1: đo Δ đã khử nhiễu + nhãn + chỉ số hệ thống/cảm nhận")
    target(m)
    m.add_argument("--seed", type=int, default=report(0), help="mặc định seeds.report(0) = 4.000.000")
    m.add_argument("--n", type=int, default=2000)
    m.add_argument("--overrides")
    m.add_argument("--policy")
    m.add_argument("--out", help="mặc định ../runs/<game>-measure-s<seed>")
    m.add_argument("--records", help="dùng records.jsonl + metrics.json có sẵn trong thư mục này, không mô phỏng lại")

    t = sub.add_parser("attribute", help="G4: quy trách nhiệm (tương tác thành phần × tag, độ đàn hồi tham số)")
    target(t)
    t.add_argument("--seed", type=int, default=report(0))
    t.add_argument("--n", type=int, default=2000)
    t.add_argument("--overrides")
    t.add_argument("--max-flagged", type=int, default=12)
    t.add_argument("--max-units", type=int, default=8)
    t.add_argument("--out", help="mặc định ../runs/<game>-attribute-s<seed>")

    b = sub.add_parser("balance", help="G5: tối ưu tham số + kiểm chứng holdout → proposal.json, report.md/html")
    target(b)
    b.add_argument("--optimizer", default="greedy", choices=("greedy", "cmaes", "bayes"))
    b.add_argument("--budget", type=int, help="tổng số ván mô phỏng cho tối ưu (mặc định [optimize].budget hoặc 20000)")
    b.add_argument("--n-eval", type=int, help="số ván mỗi lần đánh giá")
    b.add_argument("--n-holdout", type=int, help="số ván mỗi lần chạy kiểm chứng holdout")
    b.add_argument("--seed", type=int, help="khối seed chỉnh (mặc định seeds.dev(0))")
    b.add_argument("--holdout", type=int, default=0, help="chỉ số khối holdout dùng kiểm chứng")
    b.add_argument("--no-verify", action="store_true")
    b.add_argument("--policy")
    b.add_argument("--out", help="mặc định ../runs/<game>-balance-<optimizer>")

    r = sub.add_parser("report", help="G8: dựng lại report.md + report.html từ balance.json")
    r.add_argument("dir")

    v = sub.add_parser("validate", help="G3: kiểm định V1–V10")
    target(v)
    v.add_argument("--n", type=int, default=2000, help="số ván mỗi lần chạy")
    v.add_argument("--suite", default="all", help="all hoặc danh sách, vd V1,V3,V6")
    v.add_argument("--optimizer", default="greedy", choices=("greedy", "cmaes", "bayes"), help="bộ tối ưu cho V7/V8")
    v.add_argument("--out", help="mặc định ../runs/<game>-validate-n<n>")

    a = ap.parse_args(argv)
    if a.command == "report":
        from .report import load_doc, write_report
        print(write_report(load_doc(a.dir), a.dir))
        return 0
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
            ov = load_overrides(a.overrides) if getattr(a, "overrides", None) else None
            if a.command == "describe":
                client.describe()
                print(json.dumps(client.describe_raw(ov), ensure_ascii=False, indent=1))
                return 0
            if a.command == "measure":
                return _measure(a, client, ov, name)
            if a.command == "attribute":
                return _attribute(a, client, ov, name)
            if a.command == "balance":
                return _balance(a, client, name)
            if a.command == "validate":
                return _validate(a, client, name)
            res = client.simulate(a.seed, a.n, ov, a.policy, a.out)
            recs = res.records(client.schema)
            print(f"{a.n} ván → {len(recs)} record → {res.records_path}")
            print(json.dumps(res.metrics.get("metrics"), ensure_ascii=False))
            return 0
    except (AdapterError, SchemaError) as e:
        print(f"balancekit: {e}", file=sys.stderr)
        return 2


def _settings(a) -> tuple[dict, list[str] | None]:
    """[labels] và [measure] kinds của project.toml (nếu có)."""
    if not a.project:
        return {}, None
    st = Project.load(a.project).settings
    return st.get("labels", {}), (st.get("measure") or {}).get("kinds")


def _project_cfg(a) -> tuple[list[str] | None, dict]:
    """([tune].kinds, [optimize] của project.toml)."""
    if not a.project:
        return None, {}
    pr = Project.load(a.project)
    return pr.tune_kinds, dict(pr.settings.get("optimize") or {})


def _validate(a, client: AdapterClient, name: str) -> int:
    from .validate import ALL, FAIL, Validator, write_outputs

    suite = list(ALL) if a.suite == "all" else [x.strip().upper() for x in a.suite.split(",") if x.strip()]
    bad = [x for x in suite if x not in ALL]
    if bad:
        raise SystemExit(f"mục lạ {bad}; có {', '.join(ALL)}")
    labels, kinds = _settings(a)
    tune, opt_cfg = _project_cfg(a)
    schema = client.schema
    val = Validator(client, a.n, kinds, labels, tune_kinds=tune, opt_cfg=opt_cfg, optimizer=a.optimizer)
    results = val.run_suite(suite)
    out = Path(a.out or RUNS / f"{schema.game}-validate-n{a.n}")
    meta = {"game": schema.game, "schema_fingerprint": schema.fingerprint(), "ván mỗi lần chạy": a.n,
            "seed": f"A = dev(0) = {val.seed_a}, B = dev(1) = {val.seed_b}",
            "chính sách": schema.default_policy, "loại record đo": ", ".join(kinds) if kinds else "tất cả",
            "tổng ván mô phỏng": val.games, "thời gian mô phỏng (giây)": round(val.sim_seconds)}
    path = write_outputs(results, out, schema.title, meta)
    print(f"{name}: → {path}")
    return 1 if any(r.status == FAIL for r in results) else 0


def _measure(a, client: AdapterClient, ov, name: str) -> int:
    from .adapter import SimResult

    schema = client.schema
    out = Path(a.out or RUNS / f"{schema.game}-measure-s{a.seed}")
    if a.records:
        d = Path(a.records)
        metrics = json.loads((d / "metrics.json").read_text(encoding="utf-8"))
        res = SimResult(d / "records.jsonl", metrics, metrics.get("effective") or {})
    else:
        res = client.simulate(a.seed, a.n, ov, a.policy, out)
    recs = res.records(schema)
    if a.policy:
        recs = [r for r in recs if all(s.policy in (None, a.policy) for s in r.sides)]
    labels, kinds = _settings(a)
    if kinds:  # vd TFT chỉ đo theo trận PvP, record ffa (cả ván) chỉ để tham khảo
        recs = [r for r in recs if r.kind in kinds]
    m = measure(schema, recs, res.metrics, labels)
    tr = _trust(a, schema, NEED_MEASURE)
    m.trust = tr.to_json()
    meta = {"seed": res.metrics.get("seed"), "ván": res.metrics.get("n"),
            "chính sách": a.policy or res.metrics.get("policy") or schema.default_policy,
            "overrides": a.overrides or "không", "loại record": ", ".join(kinds) if kinds else "tất cả"}
    write_outputs(m, out, schema.title, meta)
    flagged = sorted(m.flagged(), key=lambda c: -abs(c.delta))
    print(f"{name}: {len(recs)} record → {out / 'report.md'}")
    print("  " + ("TIN ĐƯỢC" if tr.ok else "CHƯA TIN ĐƯỢC: " + "; ".join(tr.reasons)))
    for c in flagged:
        mark = "" if tr.kind_ok(c.kind) else "  [chưa kiểm]"
        print(f"  {c.label:4s} {c.id:16s} Δ {c.delta:+.1f} [{c.lo:+.1f}, {c.hi:+.1f}]  (thô {c.raw - 50:+.1f}, n {c.n}){mark}")
    if not flagged:
        print("  không có thành phần OP/Yếu")
    return 0


def _attribute(a, client: AdapterClient, ov, name: str) -> int:
    from .attribute import attribute, report_md
    from .optimize import Objective

    schema = client.schema
    labels, kinds = _settings(a)
    tune, cfg = _project_cfg(a)
    theta = schema.values()
    theta.update(ov or {})
    obj = Objective(client, theta, a.seed, a.n, kinds, labels, cfg, None, print)
    base = obj.evaluate(theta)
    allowed = {p.id for p in schema.tunable(tune)}
    attrs = attribute(schema, theta, obj.measure_at, obj.base_records, base.meas, allowed=allowed,
                      max_flagged=a.max_flagged, max_units=a.max_units, log=print)
    out = Path(a.out or RUNS / f"{schema.game}-attribute-s{a.seed}")
    out.mkdir(parents=True, exist_ok=True)
    text = report_md(attrs, schema.title)
    (out / "report.md").write_text(text, encoding="utf-8")
    from dataclasses import asdict
    (out / "attribute.json").write_text(json.dumps([asdict(x) for x in attrs], ensure_ascii=False, indent=1, default=float) + "\n",
                                        encoding="utf-8")
    print(text)
    print(f"{name}: {obj.games} ván đã tiêu → {out}")
    return 0


def _balance(a, client: AdapterClient, name: str) -> int:
    from .optimize import balance, write_outputs as write_balance

    schema = client.schema
    labels, kinds = _settings(a)
    tune, cfg = _project_cfg(a)
    for k, v in (("budget", a.budget), ("n_eval", a.n_eval), ("n_holdout", a.n_holdout)):
        if v:
            cfg[k] = v
    res = balance(client, a.optimizer, cfg, tune, kinds, labels, a.policy, a.seed, verify=not a.no_verify, holdout_k=a.holdout)
    out = Path(a.out or RUNS / f"{schema.game}-balance-{a.optimizer}")
    acc = res.acceptance
    tr = _trust(a, schema, NEED_BALANCE)
    unchecked = sorted({schema.component(c).kind for c in res.changed_components if not tr.kind_ok(schema.component(c).kind)})
    why = ([] if acc is None or acc.passed else ["kiểm chứng holdout không đạt: "
           + ", ".join(c.id for c in acc.criteria if not c.ok)]) + ([] if acc else ["chưa kiểm chứng holdout (--no-verify)"])
    why += tr.reasons + ([f"đổi số ở nhóm chưa được V6 kiểm: {', '.join(unchecked)}"] if tr.ok and unchecked else [])
    verdict = {"trusted": not why, "verdict": "tin được – chép số được" if not why else "chưa tin được", "why": why}
    write_balance(res, schema, out, verdict)
    print(f"{name}: {len(res.proposal)} tham số / {len(res.changed_components)} thành phần đổi, L {res.L_base:.3f} → {res.L_best:.3f}, "
          f"{res.games_used} ván")
    if acc:
        print(f"  kiểm chứng holdout: {'ĐẠT' if acc.passed else 'KHÔNG ĐẠT'} "
              f"(OP/Yếu {len(acc.flagged_before)} → {len(acc.flagged_after)}, nhãn mới {len(acc.new_labels)}); "
              + ", ".join(f"{c.id}{'✔' if c.ok else '✘'}" for c in acc.criteria))
    print("  KẾT LUẬN: " + ("TIN ĐƯỢC – chép số được" if not why else "CHƯA TIN ĐƯỢC – " + "; ".join(why)))
    print(f"  → {out / 'report.html'}")
    return 0 if (acc is None or acc.passed) else 1


def _trust(a, schema, need):
    """Dấu tin cậy từ validate.json của game ([trust].validation trong project.toml, mặc định reports/bk-validate/<game>/)."""
    from .trust import check, default_path

    path = default_path(RUNS.parent, schema.game)
    if a.project:
        pr = Project.load(a.project)
        rel = (pr.settings.get("trust") or {}).get("validation")
        if rel:
            path = (Path(a.project).resolve().parent / rel).resolve()
    return check(path, schema.fingerprint(), need)


if __name__ == "__main__":
    sys.exit(main())
