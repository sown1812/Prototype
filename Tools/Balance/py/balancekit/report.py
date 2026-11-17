"""G8 – Báo cáo chung (report.md + report.html tự chứa, không thư viện ngoài) cho một lần `balance`. Không biết game nào.
Dữ liệu nguồn là `balance.json` (doc dưới đây) nên `balancekit report DIR` dựng lại được mà không cần chạy lại mô phỏng."""
from __future__ import annotations

import html
import json
import math
from dataclasses import asdict
from pathlib import Path

LABEL_OP, LABEL_WEAK = "OP", "Yếu"


def _num(v, nd=1, sign=True):
    if v is None or (isinstance(v, float) and math.isnan(v)):
        return "–"
    return f"{v:+.{nd}f}" if sign else f"{v:.{nd}f}"


def build_doc(r, schema, title: str = "") -> dict:
    """BalanceResult → dict JSON-hoá được. Bảng thành phần lấy từ holdout (trước/sau), không phải seed dùng để chỉnh."""
    comps = []
    if r.meas_before is not None and r.meas_after is not None:
        a, b = r.meas_before.by_id(), r.meas_after.by_id()
        mn = r.meas_before.labels["min_n"]
        changed = set(r.changed_components)
        for cid, x in a.items():
            y = b[cid]
            if x.n < mn and y.n < mn:
                continue
            comps.append({"id": cid, "kind": x.kind, "n": x.n, "before": x.delta, "lo_b": x.lo, "hi_b": x.hi, "label_b": x.label,
                          "after": y.delta, "lo_a": y.lo, "hi_a": y.hi, "label_a": y.label, "changed": cid in changed})
    system = []
    if r.meas_before is not None:
        for k, s0 in r.meas_before.system.items():
            s1 = r.meas_after.system.get(k, {})
            system.append({"id": k, "label": s0.get("label", k), "group": s0.get("group", "system"), "better": s0.get("better"),
                           "target": s0.get("target"), "before": s0["value"], "after": s1.get("value"),
                           "ok_before": s0.get("ok"), "ok_after": s1.get("ok")})
    acc = asdict(r.acceptance) if r.acceptance else None
    return {
        "game": r.game, "title": title or schema.title, "optimizer": r.optimizer,
        "meta": {"seed chỉnh": r.seed, "ván/lần đánh giá": r.n_eval, "ván holdout": r.n_holdout, "ngân sách (ván)": r.budget,
                 "ván đã tiêu": r.games_used, "giây": round(r.seconds), "ghi chú": r.note},
        "proposal": [{"param": k, "component": schema.param(k).component, "from": r.theta_ref[k], "to": v,
                      "pct": (100 * (v / r.theta_ref[k] - 1)) if r.theta_ref[k] else None} for k, v in sorted(r.proposal.items())],
        "changed_components": r.changed_components,
        "L": {"base": r.L_base, "best": r.L_best, "parts_base": r.parts_base, "parts_best": r.parts_best},
        "components": comps, "system": system,
        "feel": [asdict(f) for f in r.feel],
        "acceptance": acc,
        "attributions": [asdict(a) for a in r.attributions],
        "trace": [list(t) for t in r.trace],
        "cfg": {k: v for k, v in r.cfg.items() if isinstance(v, (int, float, str))},
    }


# ---------------------------------------------------------------- markdown

def render_md(d: dict) -> str:
    acc = d["acceptance"]
    L = [f"# Đề xuất cân bằng – {d['title']}", "",
         " · ".join(f"{k}: {v}" for k, v in {"tối ưu": d["optimizer"], **d["meta"]}.items() if v not in ("", None)), ""]
    if acc:
        L += [f"**Kết luận kiểm chứng (holdout): {'ĐẠT' if acc['passed'] else 'KHÔNG ĐẠT'}** – thành phần OP/Yếu "
              f"{len(acc['flagged_before'])} → {len(acc['flagged_after'])}, nhãn mới {len(acc['new_labels'])}.", ""]
    L += [f"Hàm lỗi L (chuẩn hoá, gốc = 1): {d['L']['base']:.3f} → {d['L']['best']:.3f} (trên seed chỉnh).", "",
          f"## Đề xuất ({len(d['proposal'])} tham số, {len(d['changed_components'])} thành phần)", ""]
    if d["proposal"]:
        L += ["| Tham số | Thành phần | Gốc | Đề xuất | % |", "|---|---|---|---|---|"]
        L += [f"| `{p['param']}` | `{p['component']}` | {p['from']:g} | {p['to']:g} | {_num(p['pct'])}% |" for p in d["proposal"]]
    else:
        L.append("Không đề xuất đổi tham số nào.")
    if acc:
        L += ["", "## Tiêu chí chấp nhận (holdout, bản gốc so với đề xuất)", "", "| # | Tiêu chí | Gốc | Đề xuất | Đạt |", "|---|---|---|---|---|"]
        L += [f"| {c['id']} | {c['text']} | {_num(c['base'], 2, False)} | {_num(c['new'], 2, False)} | {'✔' if c['ok'] else '**✘**'} |"
              for c in acc["criteria"]]
        L += ["", f"Nhiễu nền của hàm lỗi (A/A, hai khối holdout): {acc['noise_floor']:.2f}."]
        if acc["remaining"]:
            L += ["", "## Còn lệch sau khi chỉnh", "", "| Thành phần | Nhãn | Δ | Lý do |", "|---|---|---|---|"]
            L += [f"| `{x['id']}` | {x['label']} | {x['delta']:+.1f} | {x['reason']} |" for x in acc["remaining"]]
    feel = [x for x in d["system"] if x["group"] == "feel"]
    if feel:
        L += ["", "## Chỉ số cảm nhận (proxy)", "", "| Chỉ số | Gốc | Sau | Chiều tốt |", "|---|---|---|---|"]
        L += [f"| {x['label']} | {_num(x['before'], 3, False)} | {_num(x['after'], 3, False)} | {x['better'] or '–'} |" for x in feel]
    L += ["", "_Proxy cảm nhận đo trên bot, chưa thay được chơi thử với người. Số liệu chỉ là ĐỀ XUẤT – người duyệt rồi mới chép vào game._", ""]
    return "\n".join(L)


# ---------------------------------------------------------------- html

CSS = """
:root{--bg:#fbfaf7;--fg:#1c1b19;--mute:#6b665d;--line:#e3dfd6;--card:#fff;--ok:#1f7a4d;--bad:#b3261e;--warn:#9a6700;--a:#3b6ea5;--b:#c46a2b}
@media (prefers-color-scheme:dark){:root:not([data-theme="light"]){--bg:#161512;--fg:#ece8df;--mute:#a19a8c;--line:#35322b;--card:#1f1d19;--ok:#5ec28f;--bad:#f2766d;--warn:#e0b04a;--a:#7fb0e0;--b:#e8935a}}
:root[data-theme="dark"]{--bg:#161512;--fg:#ece8df;--mute:#a19a8c;--line:#35322b;--card:#1f1d19;--ok:#5ec28f;--bad:#f2766d;--warn:#e0b04a;--a:#7fb0e0;--b:#e8935a}
*{box-sizing:border-box}body{margin:0;background:var(--bg);color:var(--fg);font:15px/1.5 system-ui,Segoe UI,sans-serif}
main{max-width:1000px;margin:0 auto;padding:24px 16px 64px}h1{font-size:22px;margin:0 0 4px}h2{font-size:17px;margin:32px 0 10px}
.sub{color:var(--mute);font-size:13px}.card{background:var(--card);border:1px solid var(--line);border-radius:10px;padding:14px 16px;margin:10px 0}
.badge{display:inline-block;padding:2px 10px;border-radius:99px;font-weight:600;font-size:13px;border:1px solid currentColor}.ok{color:var(--ok)}.bad{color:var(--bad)}.warn{color:var(--warn)}
.kpis{display:grid;grid-template-columns:repeat(auto-fit,minmax(150px,1fr));gap:10px}.kpi b{display:block;font-size:22px}.kpi span{color:var(--mute);font-size:12px}
table{border-collapse:collapse;width:100%;font-size:13px}th,td{text-align:left;padding:5px 8px;border-bottom:1px solid var(--line);vertical-align:top}th{color:var(--mute);font-weight:600}
td.n,th.n{text-align:right;font-variant-numeric:tabular-nums}.scroll{overflow-x:auto}code{font-size:12px}svg{max-width:100%;height:auto;display:block}
svg text{fill:var(--fg);font:11px system-ui,sans-serif}svg .m{fill:var(--mute)}svg .axis{stroke:var(--line)}
"""


def _esc(x) -> str:
    return html.escape(str(x))


def _dumbbell(rows: list[dict]) -> str:
    """Δ trước (xám cam) và sau (xanh) của từng thành phần; vạch 0 ở giữa, dải ±5 (ngưỡng OP) làm nền."""
    if not rows:
        return "<p class='sub'>Không có thành phần nào bị gắn nhãn.</p>"
    rows = rows[:30]
    w, lh, left = 760, 20, 190
    top = 26
    h = top + lh * len(rows) + 22
    lim = max(10.0, max(max(abs(r["before"]), abs(r["after"])) for r in rows) * 1.1)
    x = lambda v: left + (v + lim) / (2 * lim) * (w - left - 16)
    o = [f"<svg viewBox='0 0 {w} {h}' role='img' aria-label='Δ trước và sau chỉnh của các thành phần bị gắn nhãn'>"]
    o.append(f"<rect x='{x(-5):.1f}' y='{top - 6}' width='{x(5) - x(-5):.1f}' height='{h - top - 12}' fill='var(--line)' opacity='.35'/>")
    o.append(f"<line class='axis' x1='{x(0):.1f}' x2='{x(0):.1f}' y1='{top - 6}' y2='{h - 16}'/>")
    for t in (-lim, -lim / 2, 0, lim / 2, lim):
        o.append(f"<text class='m' x='{x(t):.1f}' y='{h - 3}' text-anchor='middle'>{t:+.0f}</text>")
    o.append(f"<text class='m' x='{left}' y='12'>● trước (cam)  ● sau (xanh) – Δ điểm % tỉ lệ thắng; vùng mờ = ±5</text>")
    for i, r in enumerate(rows):
        y = top + lh * i + 8
        o.append(f"<text x='{left - 8}' y='{y + 4}' text-anchor='end'>{_esc(r['id'][-26:])}{' ✎' if r['changed'] else ''}</text>")
        o.append(f"<line x1='{x(r['before']):.1f}' x2='{x(r['after']):.1f}' y1='{y}' y2='{y}' stroke='var(--mute)' stroke-width='1.5'/>")
        o.append(f"<circle cx='{x(r['before']):.1f}' cy='{y}' r='4.5' fill='var(--b)'/>")
        o.append(f"<circle cx='{x(r['after']):.1f}' cy='{y}' r='4.5' fill='var(--a)'/>")
    o.append("</svg>")
    return "".join(o)


def _trace_chart(trace: list) -> str:
    if len(trace) < 2:
        return "<p class='sub'>Không có đường hội tụ (chưa chạy tối ưu).</p>"
    w, h, l, b = 760, 220, 46, 28
    xs = [t[0] for t in trace]
    ys = [t[1] for t in trace]
    x0, x1 = min(xs), max(xs) or 1
    y1 = max(ys) * 1.05 or 1
    px = lambda v: l + (v - x0) / max(x1 - x0, 1) * (w - l - 12)
    py = lambda v: 10 + (1 - v / y1) * (h - 10 - b)
    pts = " ".join(f"{px(a):.1f},{py(c):.1f}" for a, c, _ in trace)
    o = [f"<svg viewBox='0 0 {w} {h}' role='img' aria-label='Hàm lỗi L theo số ván đã tiêu'>",
         f"<line class='axis' x1='{l}' x2='{w - 12}' y1='{h - b}' y2='{h - b}'/><line class='axis' x1='{l}' x2='{l}' y1='10' y2='{h - b}'/>"]
    for t in (0, 0.5, 1.0):
        o.append(f"<text class='m' x='{l - 6}' y='{py(t * y1) + 4:.1f}' text-anchor='end'>{t * y1:.2f}</text>")
    o.append(f"<text class='m' x='{l}' y='{h - 8}'>{x0:,} ván</text><text class='m' x='{w - 12}' y='{h - 8}' text-anchor='end'>{x1:,} ván đã tiêu</text>")
    o.append(f"<polyline points='{pts}' fill='none' stroke='var(--a)' stroke-width='2'/>")
    for a, c, _ in trace:
        o.append(f"<circle cx='{px(a):.1f}' cy='{py(c):.1f}' r='3' fill='var(--a)'/>")
    o.append("</svg>")
    return "".join(o)


def _table(head: list[str], rows: list[list], num_cols: set[int] = frozenset()) -> str:
    o = ["<div class='scroll'><table><thead><tr>"]
    o += [f"<th class='{'n' if i in num_cols else ''}'>{_esc(h)}</th>" for i, h in enumerate(head)]
    o.append("</tr></thead><tbody>")
    for r in rows:
        o.append("<tr>" + "".join(f"<td class='{'n' if i in num_cols else ''}'>{c}</td>" for i, c in enumerate(r)) + "</tr>")
    o.append("</tbody></table></div>")
    return "".join(o)


def render_html(d: dict) -> str:
    acc = d["acceptance"]
    flagged_b = len(acc["flagged_before"]) if acc else None
    flagged_a = len(acc["flagged_after"]) if acc else None
    badge = ("" if not acc else f"<span class='badge {'ok' if acc['passed'] else 'bad'}'>{'ĐẠT' if acc['passed'] else 'KHÔNG ĐẠT'} kiểm chứng holdout</span>")
    kp = [("OP/Yếu", f"{flagged_b} → {flagged_a}" if acc else "–"), ("Nhãn mới", str(len(acc["new_labels"])) if acc else "–"),
          ("Tham số đổi", str(len(d["proposal"]))), ("Thành phần đổi", str(len(d["changed_components"]))),
          ("L (gốc=1)", f"{d['L']['best']:.2f}"), ("Ván đã tiêu", f"{d['meta']['ván đã tiêu']:,}")]
    o = [f"<!doctype html><html lang='vi'><head><meta charset='utf-8'><meta name='viewport' content='width=device-width,initial-scale=1'>",
         f"<title>Báo cáo cân bằng – {_esc(d['game'])}</title><style>{CSS}</style></head><body><main>",
         f"<h1>Đề xuất cân bằng – {_esc(d['title'])}</h1>",
         f"<div class='sub'>tối ưu: <b>{_esc(d['optimizer'])}</b> · " + " · ".join(f"{_esc(k)}: {_esc(v)}" for k, v in d["meta"].items() if v not in ("", None)) + f"</div><p>{badge}</p>",
         "<div class='kpis'>" + "".join(f"<div class='card kpi'><b>{_esc(v)}</b><span>{_esc(k)}</span></div>" for k, v in kp) + "</div>"]

    o.append(f"<h2>Đề xuất thay đổi ({len(d['proposal'])} tham số)</h2>")
    if d["proposal"]:
        o.append(_table(["Tham số", "Thành phần", "Gốc", "Đề xuất", "%"],
                        [[f"<code>{_esc(p['param'])}</code>", f"<code>{_esc(p['component'])}</code>", f"{p['from']:g}", f"{p['to']:g}",
                          _num(p["pct"]) + "%"] for p in d["proposal"]], {2, 3, 4}))
    else:
        o.append("<p class='sub'>Không đề xuất đổi tham số nào.</p>")

    shown = sorted((c for c in d["components"] if c["label_b"] in (LABEL_OP, LABEL_WEAK) or c["label_a"] in (LABEL_OP, LABEL_WEAK)),
                   key=lambda c: -abs(c["before"]))
    o.append("<h2>Δ trước và sau (holdout)</h2><div class='card'>" + _dumbbell(shown) + "</div>")
    o.append("<p class='sub'>✎ = thành phần có tham số bị đổi. Đo trên seed holdout – dữ liệu chưa dùng khi chỉnh.</p>")

    if acc:
        o.append("<h2>Tiêu chí chấp nhận</h2>")
        o.append(_table(["#", "Tiêu chí", "Gốc", "Đề xuất", "Đạt"],
                        [[c["id"], _esc(c["text"]), _num(c["base"], 2, False), _num(c["new"], 2, False),
                          f"<b class='{'ok' if c['ok'] else 'bad'}'>{'✔' if c['ok'] else '✘'}</b>"] for c in acc["criteria"]], {2, 3}))
        o.append(f"<p class='sub'>Nhiễu nền của hàm lỗi (A/A, hai khối holdout, bản gốc): {acc['noise_floor']:.2f}.</p>")
        if acc["remaining"]:
            o.append("<h2>Còn lệch – cần người quyết</h2>")
            o.append(_table(["Thành phần", "Nhãn", "Δ", "Lý do"],
                            [[f"<code>{_esc(x['id'])}</code>", x["label"], _num(x["delta"]),
                              f"<span class='{'bad' if 'thiết kế' in x['reason'] else 'warn'}'>{_esc(x['reason'])}</span>"] for x in acc["remaining"]], {2}))

    for grp, title in (("feel", "Chỉ số cảm nhận (proxy)"), ("system", "Chỉ số hệ thống")):
        rows = [x for x in d["system"] if x["group"] == grp]
        if not rows:
            continue
        o.append(f"<h2>{title}</h2>")
        arrow = {"higher": "↑ cao hơn tốt", "lower": "↓ thấp hơn tốt", None: "–"}
        o.append(_table(["Chỉ số", "Gốc", "Sau", "Chiều tốt" if grp == "feel" else "Mục tiêu"],
                        [[_esc(x["label"]), _num(x["before"], 3, False), _num(x["after"], 3, False),
                          arrow.get(x["better"], "–") if grp == "feel" else (_esc(x["target"]) if x["target"] else "–")] for x in rows], {1, 2}))
    if any(x["group"] == "feel" for x in d["system"]):
        o.append("<p class='sub'>Proxy cảm nhận đo trên bot; chưa có dữ liệu người chơi để chốt mục tiêu tuyệt đối nên tiêu chí là "
                 "“không xấu đi quá dung sai so với gốc”. Không thay được chơi thử.</p>")

    if d["attributions"]:
        names = {"component": "chính thành phần", "tag": "tag của nó", "mixed": "cả hai", "unknown": "không rõ",
                 "out_of_scope": "ngoài phạm vi chỉnh"}
        rows = []
        for a in d["attributions"]:
            top = [u for u in a["units"] if u["reliable"]][:3] or a["units"][:1]
            rows.append([f"<code>{_esc(a['component'])}</code>", a["label"], _num(a["delta"]), _num(a["main_delta"]),
                         names.get(a["verdict"], a["verdict"]), f"<code>{_esc(a['culprit'])}</code>" if a["culprit"] else "–",
                         "; ".join(f"<code>{_esc(u['unit'])}</code> e={u['e']:+.2f}" for u in top) or "–"])
        o.append("<h2>Quy trách nhiệm</h2>")
        o.append(_table(["Thành phần", "Nhãn", "Δ", "Δ khi không tag", "Nguồn lệch", "Tag", "Tham số nên chỉnh (e = điểm Δ/+1%)"], rows, {2, 3}))

    o.append("<h2>Hội tụ</h2><div class='card'>" + _trace_chart(d["trace"]) + "</div>")
    o.append("<p class='sub'>Số liệu chỉ là đề xuất; người duyệt rồi mới chép vào game. Mọi con số: bộ seed + số ván ghi ở đầu trang.</p>")
    o.append("</main></body></html>")
    return "".join(o)


def write_report(d: dict, out: str | Path) -> Path:
    out = Path(out)
    out.mkdir(parents=True, exist_ok=True)
    (out / "report.md").write_text(render_md(d), encoding="utf-8")
    (out / "report.html").write_text(render_html(d), encoding="utf-8")
    return out / "report.html"


def load_doc(dir_: str | Path) -> dict:
    return json.loads((Path(dir_) / "balance.json").read_text(encoding="utf-8"))
