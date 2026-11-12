"""Sinh các hình vẽ cho báo cáo đồ án (Docs/report/latex/Hinh/).

Chạy:  python Docs/report/figures.py
Dữ liệu đọc từ repo (combat-curves/*.jsonl); hình sơ đồ vẽ bằng matplotlib để không cần TikZ/Graphviz.
"""
import json
import os
import shutil

import matplotlib

matplotlib.use("Agg")
import matplotlib.pyplot as plt
from matplotlib.patches import FancyBboxPatch

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
OUT = os.path.join(ROOT, "Docs", "report", "latex", "Hinhve")
CURVES = os.path.join(ROOT, "Tools", "Balance", "reports", "combat-curves")
M10 = os.path.join(ROOT, "Tools", "Balance", "reports", "m10-ai")
SHOTS = os.path.join(ROOT, "Store", "screenshots", "vi")

plt.rcParams.update({"font.family": "DejaVu Sans", "font.size": 10})

INK = "#222222"
C_LOGIC = "#dbe9f6"
C_VIEW = "#fde7d4"
C_SERVER = "#e2f0d9"
C_TOOL = "#ece2f4"
C_GREY = "#f2f2f2"


def box(ax, x, y, w, h, text, fc=C_GREY, fs=9, bold=False, ec=INK, lw=1.0, ha="center"):
    p = FancyBboxPatch((x, y), w, h, boxstyle="round,pad=0.02,rounding_size=0.08", fc=fc, ec=ec, lw=lw)
    ax.add_patch(p)
    tx = x + w / 2 if ha == "center" else x + 0.12
    ax.text(tx, y + h / 2, text, ha=ha, va="center", fontsize=fs, fontweight="bold" if bold else "normal",
            color=INK, wrap=True)


def arrow(ax, x1, y1, x2, y2, text=None, both=False, fs=8, style="-|>", color=INK, off=(0, 0.12)):
    ax.annotate("", xy=(x2, y2), xytext=(x1, y1),
                arrowprops=dict(arrowstyle="<|-|>" if both else style, color=color, lw=1.1, shrinkA=2, shrinkB=2))
    if text:
        ax.text((x1 + x2) / 2 + off[0], (y1 + y2) / 2 + off[1], text, ha="center", va="bottom", fontsize=fs,
                color="#444444")


def save(fig, name):
    os.makedirs(OUT, exist_ok=True)
    fig.savefig(os.path.join(OUT, name), dpi=220, bbox_inches="tight")
    plt.close(fig)


def fig_architecture():
    fig, ax = plt.subplots(figsize=(10, 6.2))
    ax.set_xlim(0, 10)
    ax.set_ylim(0, 6.6)
    ax.axis("off")

    # Lõi Logic ở giữa
    ax.add_patch(FancyBboxPatch((2.9, 2.1), 4.2, 2.5, boxstyle="round,pad=0.02,rounding_size=0.1",
                                fc=C_LOGIC, ec=INK, lw=1.4))
    ax.text(5.0, 4.38, "Game.Logic (C# thuần, tất định)", ha="center", fontsize=10, fontweight="bold")
    box(ax, 3.05, 3.45, 1.95, 0.7, "Luật chơi\nTftMatch · TftShop\nTftCatalog", fc="white", fs=8)
    box(ax, 5.0, 3.45, 1.95, 0.7, "Engine giao tranh\nCombatSimulator\n(tick 50 ms)", fc="white", fs=8)
    box(ax, 3.05, 2.3, 1.95, 0.9, "AI tướng: IUnitBrain\nL0 RuleBrain\nL1 UtilityBrain (BT)\nL2 RlBrain (MLP)", fc="white", fs=8)
    box(ax, 5.0, 2.3, 1.95, 0.9, "Bot pha chuẩn bị\nTftBot (Dễ/Thường/Khó)\nIRandom · Elo", fc="white", fs=8)

    # Client Unity
    box(ax, 0.1, 4.9, 3.6, 1.5, "", fc=C_VIEW, lw=1.4)
    ax.text(1.9, 6.15, "Client Unity 6 (Android)", ha="center", fontsize=10, fontweight="bold")
    box(ax, 0.25, 5.05, 1.6, 0.85, "Game.View\nuGUI · kéo thả\nphát lại nhật ký", fc="white", fs=8)
    box(ax, 1.95, 5.05, 1.6, 0.85, "Game.Data\nsprite, dữ liệu\ntrọng số L2", fc="white", fs=8)

    # Server
    box(ax, 6.3, 4.9, 3.6, 1.5, "", fc=C_SERVER, lw=1.4)
    ax.text(8.1, 6.15, "Game server (ASP.NET Core)", ha="center", fontsize=10, fontweight="bold")
    box(ax, 6.45, 5.05, 1.6, 0.85, "TftRoom\nphòng 8 người\nkết nối lại, xem trận", fc="white", fs=8)
    box(ax, 8.15, 5.05, 1.6, 0.85, "Hồ sơ, Elo\nlịch sử ván\ntelemetry", fc="white", fs=8)

    # Công cụ
    box(ax, 0.1, 0.1, 9.8, 1.5, "", fc=C_TOOL, lw=1.4)
    ax.text(5.0, 1.35, "Công cụ ngoài game (Tools/Balance)", ha="center", fontsize=10, fontweight="bold")
    box(ax, 0.3, 0.25, 2.9, 0.85, "BalanceSim (.NET)\nván 8 bot · combat-eval\nai-experiments", fc="white", fs=8)
    box(ax, 3.55, 0.25, 2.9, 0.85, "combat-serve\nmôi trường RL qua JSON-lines", fc="white", fs=8)
    box(ax, 6.8, 0.25, 2.9, 0.85, "Python: SB3 MaskablePPO\nhọc bắt chước, DAgger\nxuất trọng số JSON / ONNX", fc="white", fs=8)

    arrow(ax, 1.9, 4.9, 3.6, 4.6)
    arrow(ax, 8.1, 4.9, 6.4, 4.6)
    ax.text(5.0, 4.72, "cùng tham chiếu Game.Logic", ha="center", fontsize=8, color="#444444")
    arrow(ax, 3.7, 5.6, 6.3, 5.6, "WebSocket /tft\n(thao tác ↔ trạng thái, nhật ký)", both=True, fs=8)
    arrow(ax, 5.0, 1.6, 5.0, 2.1, both=True)
    ax.text(5.12, 1.75, "dùng chung assembly", fontsize=8, color="#444444")
    ax.annotate("", xy=(7.4, 2.25), xytext=(8.25, 1.1),
                arrowprops=dict(arrowstyle="-|>", color="#7a4ea3", lw=1.0, ls="--"))
    ax.text(7.95, 1.75, "trọng số L2 (JSON)", fontsize=8, color="#7a4ea3", ha="left")
    save(fig, "kien_truc_tong_the.png")


def fig_game_loop():
    fig, ax = plt.subplots(figsize=(10, 3.6))
    ax.set_xlim(0, 10)
    ax.set_ylim(0, 3.6)
    ax.axis("off")
    steps = [
        ("Đầu vòng", "+5 vàng, lãi, chuỗi\n+2 EXP, làm mới\ncửa hàng 5 ô"),
        ("Pha chuẩn bị", "mua / bán tướng\nnâng sao, lắp đồ\nxếp đội hình (30 giây)"),
        ("Ghép cặp", "PvP ngẫu nhiên\nhoặc đợt quái PvE\n(vòng 1–3, 9, 15…)"),
        ("Giao tranh tự động", "tướng do AI điều khiển\ntối đa 30 + 10 giây\nmô phỏng tất định"),
        ("Kết thúc vòng", "thua: −máu theo vòng\n+ số sao địch còn sống\nhết máu thì bị loại"),
    ]
    w, h, gap = 1.75, 1.7, 0.27
    for i, (t, d) in enumerate(steps):
        x = 0.1 + i * (w + gap)
        fc = C_VIEW if i == 1 else (C_LOGIC if i == 3 else C_GREY)
        box(ax, x, 1.2, w, h, "", fc=fc)
        ax.text(x + w / 2, 1.2 + h - 0.28, t, ha="center", fontsize=9.5, fontweight="bold")
        ax.text(x + w / 2, 1.2 + h / 2 - 0.2, d, ha="center", va="center", fontsize=8.2)
        if i < len(steps) - 1:
            arrow(ax, x + w, 2.05, x + w + gap, 2.05)
    ax.annotate("", xy=(0.1 + w / 2, 1.2), xytext=(0.1 + 4 * (w + gap) + w / 2, 1.2),
                arrowprops=dict(arrowstyle="-|>", color=INK, lw=1.1, connectionstyle="arc3,rad=-0.25"))
    ax.text(5.0, 0.2, "lặp lại tới khi chỉ còn một người chơi còn máu — xếp hạng 1–8 theo thứ tự bị loại",
            ha="center", fontsize=9, style="italic")
    save(fig, "vong_lap_van.png")


def fig_screen_flow():
    fig, ax = plt.subplots(figsize=(10, 4.2))
    ax.set_xlim(0, 10)
    ax.set_ylim(0, 4.2)
    ax.axis("off")
    B = {}

    def node(key, x, y, text, fc=C_GREY, w=1.7, h=0.7):
        box(ax, x, y, w, h, text, fc=fc, fs=8.5)
        B[key] = (x, y, w, h)

    node("splash", 0.1, 3.2, "Màn khởi động")
    node("menu", 2.2, 3.2, "Menu chính", fc=C_VIEW)
    node("guide", 4.4, 3.4, "Hướng dẫn", w=1.5, h=0.55)
    node("settings", 6.1, 3.4, "Cài đặt\n(âm lượng, VI/EN)", w=1.6, h=0.55)
    node("offline", 0.9, 1.7, "Chơi với máy\n(chọn mức bot và AI)")
    node("online", 3.5, 1.7, "Tìm trận / phòng riêng\n(nhập mã phòng)")
    node("prep", 6.1, 1.7, "Pha chuẩn bị", fc=C_VIEW)
    node("combat", 8.2, 1.7, "Giao tranh\n(×1 / ×2, bỏ qua)", fc=C_LOGIC)
    node("pause", 6.1, 0.2, "Tạm dừng", w=1.5, h=0.55)
    node("result", 8.2, 0.2, "Kết quả hạng 1–8", w=1.7, h=0.55)

    def link(a, b, text=None, both=False):
        xa, ya, wa, ha = B[a]
        xb, yb, wb, hb = B[b]
        p1 = (xa + wa / 2, ya + ha / 2)
        p2 = (xb + wb / 2, yb + hb / 2)
        ax.annotate("", xy=p2, xytext=p1, arrowprops=dict(arrowstyle="<|-|>" if both else "-|>", lw=1.0,
                                                          color=INK, shrinkA=18, shrinkB=18))
        if text:
            ax.text((p1[0] + p2[0]) / 2, (p1[1] + p2[1]) / 2 + 0.08, text, fontsize=7.5, ha="center",
                    color="#444444")

    link("splash", "menu")
    link("menu", "guide", both=True)
    link("menu", "settings", both=True)
    link("menu", "offline")
    link("menu", "online")
    link("offline", "prep")
    link("online", "prep")
    link("prep", "combat", both=True, text="hết giờ / Sẵn sàng")
    link("prep", "pause", both=True)
    link("combat", "result", text="bị loại / thắng")
    save(fig, "luong_man_hinh.png")


def fig_behavior_tree():
    """Cây của vai trò đánh xa (23 nút), đúng thứ tự nhánh trong UtilityBrain.BuildTree."""
    fig, ax = plt.subplots(figsize=(11.5, 6.6))
    ax.set_xlim(0, 11.5)
    ax.set_ylim(0, 6.6)
    ax.axis("off")
    COL = {"sel": "#fde7d4", "seq": "#dbe9f6", "guard": "#fff2b3", "cond": "#ffffff", "act": "#e2f0d9"}
    SYM = {"sel": "? ", "seq": "→ ", "guard": "◇ ", "cond": "", "act": ""}

    def n(x, y, kind, text, w=1.45, h=0.5):
        box(ax, x - w / 2, y - h / 2, w, h, SYM[kind] + text.replace("|", "\n"), fc=COL[kind], fs=7.4,
            ec="#666666" if kind == "cond" else INK)
        return (x, y, h)

    def e(a, b):
        ax.plot([a[0], b[0]], [a[1] - a[2] / 2, b[1] + b[2] / 2], color="#555555", lw=0.9, zorder=0)

    root = n(5.6, 6.1, "sel", "gốc (Ranged)", w=1.6)
    taunt = n(1.5, 5.1, "seq", "bị khiêu khích", w=1.5)
    t1 = n(0.8, 4.05, "cond", "đang bị|khiêu khích", w=1.2, h=0.62)
    t2 = n(2.2, 4.05, "act", "ĐánhKẻ|KhiêuKhích", w=1.2, h=0.62)
    eng = n(6.4, 5.1, "seq", "giao chiến")
    pick = n(4.3, 4.05, "act", "ChọnMụcTiêu|(Utility AI)", w=1.45, h=0.62)
    act = n(7.6, 4.05, "sel", "hành động với|mục tiêu", w=1.5, h=0.62)
    g1 = n(3.3, 2.9, "guard", "đủ năng lượng", w=1.4)
    g2 = n(5.25, 2.9, "guard", "mục tiêu trong tầm", w=1.65)
    step = n(7.1, 2.9, "act", "TiếnTới|MụcTiêu (BFS)", w=1.4, h=0.62)
    fb = n(8.85, 2.9, "seq", "dự phòng|khi bị chặn", w=1.4, h=0.62)
    any_ = n(10.65, 2.9, "act", "TiếnTới|ĐịchBấtKỳ", w=1.3, h=0.62)
    cast = n(3.3, 1.85, "act", "DùngKỹNăng|(Utility: lúc, ai)", w=1.55, h=0.62)
    inr = n(5.25, 1.85, "sel", "trong tầm", w=1.2)
    fb1 = n(8.3, 1.85, "cond", "có địch|trong tầm", w=1.1, h=0.62)
    fb2 = n(9.6, 1.85, "act", "ĐánhĐịch|TrongTầm", w=1.2, h=0.62)
    s1 = n(3.75, 0.8, "seq", "đánh mục tiêu", w=1.45)
    s2 = n(5.35, 0.8, "seq", "lùi khi bị áp sát", w=1.6)
    hold = n(6.85, 0.8, "act", "ĐứngYên", w=1.1)
    for a, b in [(root, taunt), (root, eng), (taunt, t1), (taunt, t2), (eng, pick), (eng, act), (act, g1),
                 (act, g2), (act, step), (act, fb), (act, any_), (g1, cast), (g2, inr), (inr, s1), (inr, s2),
                 (inr, hold), (fb, fb1), (fb, fb2)]:
        e(a, b)
    ax.text(0.1, 0.12, "Lá của “đánh mục tiêu”: [hồi đòn xong] → Đánh.  Lá của “lùi khi bị áp sát”: "
                       "[còn ≥ 450 ms hồi đòn] → LùiMộtÔ. Thứ tự nhánh con từ trái sang phải là thứ tự ưu tiên.",
            fontsize=7.6, color="#333333")
    ly = 6.35
    for kind, name in [("sel", "Selector (?)"), ("seq", "Sequence (→)"), ("guard", "Guard (◇)"),
                       ("cond", "Condition"), ("act", "Action")]:
        ax.add_patch(FancyBboxPatch((8.9, ly - 0.09), 0.25, 0.2, boxstyle="round,pad=0.01", fc=COL[kind],
                                    ec=INK, lw=0.7))
        ax.text(9.25, ly, name, fontsize=7.5, va="center")
        ly -= 0.27
    save(fig, "cay_hanh_vi_ranged.png")


def fig_policy_network():
    fig, ax = plt.subplots(figsize=(10, 3.3))
    ax.set_xlim(0, 10)
    ax.set_ylim(0, 3.3)
    ax.axis("off")
    box(ax, 0.1, 0.4, 2.3, 2.5, "Quan sát 218 số\n\nbản thân\n+ 4 đồng minh gần nhất\n+ 4 địch gần nhất\n"
                              "(toạ độ tương đối theo phe,\nmáu %, năng lượng %, vai trò,\ncông, tốc đánh, giáp, AP…)",
        fc=C_LOGIC, fs=8)
    box(ax, 3.0, 0.9, 1.3, 1.5, "Dense 128\ntanh", fc=C_GREY, fs=9)
    box(ax, 4.8, 0.9, 1.3, 1.5, "Dense 128\ntanh", fc=C_GREY, fs=9)
    box(ax, 6.6, 0.9, 1.2, 1.5, "20 logit", fc=C_GREY, fs=9)
    box(ax, 8.2, 0.4, 1.7, 2.5, "Mask hành động\nhợp lệ\n\ngiữ · đánh địch i\nbước 6 hướng\nkỹ năng lên\nđịch / đồng minh i",
        fc=C_SERVER, fs=8)
    arrow(ax, 2.4, 1.65, 3.0, 1.65)
    arrow(ax, 4.3, 1.65, 4.8, 1.65)
    arrow(ax, 6.1, 1.65, 6.6, 1.65)
    arrow(ax, 7.8, 1.65, 8.2, 1.65)
    ax.text(5.4, 0.45, "một chính sách dùng chung cho mọi tướng (chia sẻ tham số); khi chơi chọn argmax trên các hành động hợp lệ",
            ha="center", fontsize=8, style="italic")
    save(fig, "mang_chinh_sach_l2.png")


def read_curve(name):
    with open(os.path.join(CURVES, name), encoding="utf-8") as f:
        rows = [json.loads(line) for line in f if line.strip()]
    return [r["steps"] / 1e6 for r in rows], [r["win"] * 100 for r in rows]


def fig_training_curves():
    fig, axes = plt.subplots(1, 2, figsize=(10, 3.6))
    x1, y1 = read_curve("v1-scratch.jsonl")
    x2, y2 = read_curve("v2-bc-dagger-ppo.jsonl")
    ax = axes[0]
    ax.plot(x1, y1, "-o", ms=3, color="#c0504d", label="v1: PPO từ số 0")
    ax.plot(x2, y2, "-o", ms=3, color="#4f81bd", label="v2: học bắt chước + DAgger → PPO")
    ax.axhline(50, color="#888888", lw=0.8, ls="--")
    ax.set_xlabel("Số bước huấn luyện (triệu)")
    ax.set_ylabel("Tỉ lệ thắng đối thủ huấn luyện (%)")
    ax.set_title("(a) Khởi tạo ngẫu nhiên và khởi tạo bằng bắt chước", fontsize=9.5)
    ax.set_ylim(35, 62)
    ax.legend(fontsize=8, loc="lower right")
    ax.grid(alpha=0.25)

    ax = axes[1]
    for fname, label, color in [("v5-gamma998-l1heavy.jsonl", "v5: γ = 0,998, đối thủ chủ yếu L1", "#9bbb59"),
                                ("v6-more-l0-balance2.jsonl", "v6: thêm đối thủ L0", "#8064a2"),
                                ("v7-real-boards-margin.jsonl", "v7: đội hình thật + thưởng sao còn sống", "#f79646")]:
        try:
            x, y = read_curve(fname)
        except FileNotFoundError:
            continue
        ax.plot(x, y, "-", lw=1.4, color=color, label=label)
    ax.axhline(50, color="#888888", lw=0.8, ls="--")
    ax.set_xlabel("Số bước huấn luyện (triệu)")
    ax.set_title("(b) Các lần tinh chỉnh sau (đối thủ trộn L0/L1/tự đấu)", fontsize=9.5)
    ax.set_ylim(35, 62)
    ax.legend(fontsize=7.5, loc="lower right")
    ax.grid(alpha=0.25)
    fig.tight_layout()
    save(fig, "duong_cong_huan_luyen.png")


def copy_existing():
    os.makedirs(OUT, exist_ok=True)
    for f in os.listdir(M10):
        if f.startswith("fig_") and f.endswith(".png"):
            shutil.copy(os.path.join(M10, f), os.path.join(OUT, f))
    for f in os.listdir(SHOTS):
        if f.endswith(".png"):
            # Ảnh chụp 1920x1080 làm Overleaf bản miễn phí biên dịch quá giờ: thu về 1280 px, lưu JPG.
            from PIL import Image
            im = Image.open(os.path.join(SHOTS, f)).convert("RGB")
            im = im.resize((1280, round(im.height * 1280 / im.width)), Image.LANCZOS)
            im.save(os.path.join(OUT, "man_" + f[:-4] + ".jpg"), quality=88)
            stale = os.path.join(OUT, "man_" + f)
            if os.path.exists(stale):
                os.remove(stale)


if __name__ == "__main__":
    fig_architecture()
    fig_game_loop()
    fig_screen_flow()
    fig_behavior_tree()
    fig_policy_network()
    fig_training_curves()
    copy_existing()
    print("OK ->", OUT)
    print(sorted(os.listdir(OUT)))
