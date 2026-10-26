"""Biểu đồ cho báo cáo M10 từ CSV của `BalanceSim ai-experiments`.

uv run python -m combat.plots ../runs/ai-experiments ../reports/m10-ai

Màu theo brain, cố định trong mọi hình: L0 xanh dương, L1 cam, L2 xanh ngọc (đã qua validator CVD, nền sáng).
Cặp "L2 vs L1" dùng màu L2 nét đứt để phân biệt với "L2 vs L0". Mọi cột có số ghi trực tiếp (xanh ngọc < 3:1 trên nền).
"""
import sys
from pathlib import Path

import matplotlib

matplotlib.use("Agg")
import matplotlib.pyplot as plt  # noqa: E402
import pandas as pd  # noqa: E402

SURFACE = "#fcfcfb"
INK = "#0b0b0b"
INK2 = "#52514e"
GRID = "#e4e3df"
BRAIN = {"L0": "#2a78d6", "L1": "#eb6834", "L2": "#1baf7a"}
PAIRS = [("L1-L0", "L1 vs L0", "L1", "-"), ("L2-L0", "L2 vs L0", "L2", "-"), ("L2-L1", "L2 vs L1", "L2", "--")]
ROLE_VI = {"Tank": "Tank", "Ranged": "Đánh xa", "Assassin": "Sát thủ", "Support": "Hỗ trợ", "All": "Cả đội"}


def style(ax, ylabel=None):
    ax.set_facecolor(SURFACE)
    for side in ("top", "right", "left"):
        ax.spines[side].set_visible(False)
    ax.spines["bottom"].set_color(INK2)
    ax.tick_params(colors=INK2, labelsize=9, length=0)
    ax.grid(axis="y", color=GRID, linewidth=0.8)
    ax.set_axisbelow(True)
    if ylabel:
        ax.set_ylabel(ylabel, color=INK2, fontsize=9)


def fig(w=7.0, h=3.6, cols=1):
    f, axes = plt.subplots(1, cols, figsize=(w, h), dpi=200, facecolor=SURFACE)
    return f, axes


def title(f, text, sub=None):
    f.text(0.01, 0.97, text, color=INK, fontsize=12, fontweight="bold", va="top")
    if sub:
        f.text(0.01, 0.90, sub, color=INK2, fontsize=9, va="top")


def half_line(ax):
    ax.axhline(50, color=INK2, linewidth=1, linestyle=(0, (2, 2)))


def bars(ax, groups, series, values, lows, highs, colors, width=0.26, fmt="{:.1f}", pad=0.8, hatches=None, size=7.5):
    """Cột nhóm có thanh khoảng tin cậy và số ghi trên đầu cột."""
    n = len(series)
    for k, s in enumerate(series):
        xs = [g + (k - (n - 1) / 2) * (width + 0.03) for g in range(len(groups))]
        v = values[k]
        ax.bar(xs, v, width, color=colors[k], label=s, edgecolor=SURFACE, linewidth=1, hatch=hatches[k] if hatches else None)
        if lows is not None:
            err = [[a - b for a, b in zip(v, lows[k])], [b - a for a, b in zip(v, highs[k])]]
            ax.errorbar(xs, v, yerr=err, fmt="none", ecolor=INK2, elinewidth=1, capsize=2)
        top = highs[k] if highs is not None else v
        for x, val, t in zip(xs, v, top):
            ax.text(x, t + pad, fmt.format(val), ha="center", va="bottom", fontsize=size, color=INK)
    ax.set_xticks(range(len(groups)), groups)


def legend(ax, ncol=3):
    leg = ax.legend(frameon=False, fontsize=9, ncol=ncol, loc="upper left", bbox_to_anchor=(0, 1.02))
    for t in leg.get_texts():
        t.set_color(INK)


def pair_lines(df, exp, xlabel, out, heading, sub):
    d = df[df.experiment == exp].copy()
    d["x"] = d.setting.astype(int)
    f, ax = fig()
    style(ax, "Tỉ lệ thắng của brain trái (%)")
    half_line(ax)
    ends = []
    for key, label, brain, ls in PAIRS:
        s = d[d.pair == key].sort_values("x")
        ax.fill_between(s.x, s.lo * 100, s.hi * 100, color=BRAIN[brain], alpha=0.12, linewidth=0)
        ax.plot(s.x, s.rate * 100, color=BRAIN[brain], linestyle=ls, linewidth=2, marker="o", markersize=5, label=label,
                markeredgecolor=SURFACE, markeredgewidth=1.5)
        last = s.iloc[-1]
        ends.append([last.rate * 100, last.x, f"{label} {last.rate * 100:.1f}%"])
    # Nhãn cuối đường: giãn theo chiều dọc để không chồng nhau khi các giá trị sát nhau.
    lo, hi = ax.get_ylim()
    gap = (hi - lo) * 0.06
    ends.sort(key=lambda e: e[0])
    for i in range(1, len(ends)):
        ends[i][0] = max(ends[i][0], ends[i - 1][0] + gap)
    for y, x, text in ends:
        ax.annotate(text, (x, y), xytext=(8, 0), textcoords="offset points", va="center", fontsize=8, color=INK)
    ax.set_xticks(sorted(d.x.unique()))
    ax.set_xlabel(xlabel, color=INK2, fontsize=9)
    ax.set_xlim(d.x.min() - 0.3, d.x.max() + 1.8)
    legend(ax)
    title(f, heading, sub)
    f.tight_layout(rect=(0, 0, 1, 0.86))
    f.savefig(out, facecolor=SURFACE)
    plt.close(f)


def pair_bars(pairs, exp, out, heading, sub):
    """Ba cột L1 vs L0 / L2 vs L0 / L2 vs L1 cho một thí nghiệm của pairs.csv."""
    m = pairs[pairs.experiment == exp].set_index("pair")
    f, ax = fig(6.0, 3.4)
    style(ax, "Tỉ lệ thắng của brain trái (%)")
    half_line(ax)
    for x, (key, label, brain, _) in enumerate(PAIRS):
        r = m.loc[key]
        ax.bar(x, r.rate * 100, 0.5, color=BRAIN[brain], edgecolor=SURFACE, hatch="//" if key == "L2-L1" else None)
        ax.errorbar(x, r.rate * 100, yerr=[[r.rate * 100 - r.lo * 100], [r.hi * 100 - r.rate * 100]], fmt="none",
                    ecolor=INK2, elinewidth=1, capsize=3)
        ax.text(x, r.hi * 100 + 0.8, f"{r.rate * 100:.1f}%", ha="center", va="bottom", fontsize=8.5, color=INK)
    ax.set_xticks(range(len(PAIRS)), [p[1] for p in PAIRS])
    ax.set_ylim(0, max(m.hi) * 100 + 10)
    title(f, heading, sub)
    f.tight_layout(rect=(0, 0, 1, 0.86))
    f.savefig(out, facecolor=SURFACE)
    plt.close(f)


def main(run_dir: str, out_dir: str):
    run, out = Path(run_dir), Path(out_dir)
    out.mkdir(parents=True, exist_ok=True)
    pairs = pd.read_csv(run / "pairs.csv")

    # A. vòng tròn (đội ngẫu nhiên) và G. đội thật: cùng kiểu cột 3 cặp
    pair_bars(pairs, "main", out / "fig_a_round_robin.png", "A. Đấu vòng tròn L0 / L1 / L2",
              "Đội ngẫu nhiên 8 tướng 2★; thanh = khoảng tin cậy Wilson 95%, nét đứt = 50%")
    if (pairs.experiment == "real").any():
        pair_bars(pairs, "real", out / "fig_g_real_boards.png", "G. Đấu trên đội hình thật",
                  "Cặp đội lấy từ trận PvP của ván 8 bot (đồ, 3★, lệch số tướng); thanh = Wilson 95%")

    pair_lines(pairs, "size", "Số tướng mỗi đội", out / "fig_b_team_size.png", "B. Lợi thế của AI theo cỡ đội",
               "Đội 2★; vùng mờ = khoảng tin cậy Wilson 95%")

    # C. số sao: cột nhóm
    d = pairs[pairs.experiment == "star"]
    stars = sorted(d.setting.unique())
    f, ax = fig()
    style(ax, "Tỉ lệ thắng của brain trái (%)")
    half_line(ax)
    vals, lows, highs = [], [], []
    for key, *_ in PAIRS:
        s = d[d.pair == key].set_index("setting").loc[stars]
        vals.append(list(s.rate * 100)); lows.append(list(s.lo * 100)); highs.append(list(s.hi * 100))
    bars(ax, [f"{s}★" for s in stars], [p[1] for p in PAIRS], vals, lows, highs, [BRAIN[p[2]] for p in PAIRS],
         hatches=["//" if p[0] == "L2-L1" else None for p in PAIRS])
    ax.set_ylim(0, max(max(h) for h in highs) + 12)
    legend(ax)
    title(f, "C. Lợi thế của AI theo số sao", "Đội 8 tướng; thanh = khoảng tin cậy Wilson 95%")
    f.tight_layout(rect=(0, 0, 1, 0.86))
    f.savefig(out / "fig_c_stars.png", facecolor=SURFACE)
    plt.close(f)

    # D. theo vai trò
    r = pd.read_csv(run / "roles.csv")
    roles = ["Tank", "Ranged", "Assassin", "Support", "All"]
    f, ax = fig()
    style(ax, "Tỉ lệ thắng trước đội toàn L0 (%)")
    half_line(ax)
    vals, lows, highs = [], [], []
    for b in ("L1", "L2"):
        s = r[r.upgrade == b].set_index("role").loc[roles]
        vals.append(list(s.rate * 100)); lows.append(list(s.lo * 100)); highs.append(list(s.hi * 100))
    bars(ax, [ROLE_VI[x] for x in roles], ["Nâng lên L1", "Nâng lên L2"], vals, lows, highs, [BRAIN["L1"], BRAIN["L2"]], width=0.34)
    ax.set_ylim(0, max(max(h) for h in highs) + 12)
    legend(ax, 2)
    title(f, "D. Nâng AI cho một vai trò, các tướng khác giữ L0", "Đội 8 tướng 2★; thanh = khoảng tin cậy Wilson 95%")
    f.tight_layout(rect=(0, 0, 1, 0.86))
    f.savefig(out / "fig_d_roles.png", facecolor=SURFACE)
    plt.close(f)

    # E. hành vi: 3 ô nhỏ cùng trục ngang (vai trò), mỗi ô một đại lượng riêng
    b = pd.read_csv(run / "behavior.csv")
    roles4 = roles[:4]
    metrics = [("survival", "Sống tới cuối trận (%)", "{:.0f}"), ("moves_per_s", "Bước đi mỗi giây", "{:.2f}"),
               ("damage_dealt", "Sát thương gây ra mỗi tướng (nghìn)", "{:.2f}")]
    f, axes = fig(13.0, 3.8, 3)
    for ax, (col, label, fmt) in zip(axes, metrics):
        style(ax)
        ax.set_title(label, color=INK, fontsize=10, loc="left")
        scale = 1000 if col == "damage_dealt" else 1
        vals = [list(b[b.brain == br].set_index("role").loc[roles4][col] / scale) for br in ("L0", "L1", "L2")]
        top = max(max(v) for v in vals)
        bars(ax, [ROLE_VI[x] for x in roles4], ["L0", "L1", "L2"], vals, None, None, [BRAIN[x] for x in ("L0", "L1", "L2")],
             width=0.26, fmt=fmt, pad=top * 0.015, size=6.5)
        ax.set_ylim(0, top * 1.18)
    legend(axes[0])
    title(f, "E. Hành vi theo vai trò (brain đấu L0)", "Chỉ tính phe của brain; đội 8 tướng 2★")
    f.tight_layout(rect=(0, 0, 1, 0.86))
    f.savefig(out / "fig_e_behavior.png", facecolor=SURFACE)
    plt.close(f)

    # F. ván 8 người
    g = pd.read_csv(run / "fullgame.csv").set_index("brain")
    f, ax = fig(6.0, 3.4)
    style(ax, "Ghế dùng brain thử vào top-4 (%)")
    half_line(ax)
    for x, br in enumerate(("L0", "L1", "L2")):
        row = g.loc[br]
        ax.bar(x, row.top4 * 100, 0.5, color=BRAIN[br], edgecolor=SURFACE)
        ax.errorbar(x, row.top4 * 100, yerr=[[row.top4 * 100 - row.lo * 100], [row.hi * 100 - row.top4 * 100]], fmt="none",
                    ecolor=INK2, elinewidth=1, capsize=3)
        ax.text(x, row.hi * 100 + 0.8, f"{row.top4 * 100:.1f}%  (hạng TB {row.avg_place:.2f})", ha="center", va="bottom",
                fontsize=8.5, color=INK)
    ax.set_xticks(range(3), ["L0 (đối chứng)", "L1", "L2"])
    ax.set_ylim(0, g.hi.max() * 100 + 12)
    title(f, "F. Ván 8 người: 4 ghế dùng brain thử, 4 ghế L0", "Bot chuẩn bị mức Normal; thanh = khoảng tin cậy Wilson 95%")
    f.tight_layout(rect=(0, 0, 1, 0.86))
    f.savefig(out / "fig_f_full_game.png", facecolor=SURFACE)
    plt.close(f)
    print("->", out)


if __name__ == "__main__":
    main(sys.argv[1] if len(sys.argv) > 1 else "../runs/ai-experiments", sys.argv[2] if len(sys.argv) > 2 else "../reports/m10-ai")
