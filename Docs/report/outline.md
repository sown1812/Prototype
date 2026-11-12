# Sườn báo cáo đồ án (cập nhật 2026-11-13 – trọng tâm: bộ công cụ tự cân bằng dùng chung, BalanceKit)

Bản LaTeX: `Docs/report/latex/` (mẫu SoICT định hướng trò chơi), biên dịch: `latexmk -pdf -outdir=build DoAn.tex`
(TeX Live 2026 ở `C:\Users\ThinkPad\texlive\2026`; Overleaf miễn phí quá giới hạn 10 giây nên biên dịch trên máy).
Hình sinh bằng `python Docs/report/figures.py`. Thiết kế hệ thống: `AUTO_BALANCE.md`.

**Luận điểm xuyên suốt:** cân bằng game đối kháng khó vì sức mạnh nằm ở tương tác và bị nhiễu khi đo; công cụ hiện có gắn chặt
từng game. Đồ án xây **BalanceKit** – quy trình **đo → quy trách nhiệm → tối ưu → kiểm chứng** không phụ thuộc game, nối với game
qua một hợp đồng adapter – và chứng minh nó tìm đúng lỗi (phép thử cài lệch/khôi phục) trên game thật Pixel Beast Tactics và 3 cấu hình game Toy có đáp án, mà không sửa lõi.
Pixel Beast Tactics là game thử nghiệm chính; AI tướng **không phải đóng góp**, chỉ nhắc ngắn.

| Chương (tệp) | Trạng thái | Nội dung chính | Nguồn trong repo |
|---|---|---|---|
| 1 Giới thiệu (`1_Gioi_thieu.tex`) | ✅ sửa 13/11 theo bản 2 | Vấn đề cân bằng + công cụ gắn từng game, mục tiêu: bộ công cụ dùng chung, TFT + Toy, phạm vi (AI tướng ngoài lõi) | `AUTO_BALANCE.md` §1–4 |
| 2 Khảo sát (`2_Khao_sat.tex`) | ❌ viết lại | 2.1 Studio cân bằng thế nào (LoL, TFT, Clash Royale, LoR) · 2.2 Nghiên cứu tự cân bằng (Hearthstone, metagame autobalancing, AlphaZero chess, RL level balancing, King, EA SEED) – **nhấn: mỗi công trình gắn một game** · 2.3 Công cụ/khung chung hiện có (nếu có: framework mô phỏng, GVGAI, OpenSpiel…) và khoảng trống · 2.4 Yêu cầu của bộ công cụ (tổng quát, tất định, kiểm định được) + yêu cầu với game thử nghiệm | `Docs/report/related-work-balance.md` |
| 3 Công nghệ (`3_Cong_nghe.tex`) | ⚠️ viết lại | Mô phỏng tất định + CRN, Bradley–Terry / hồi quy logistic, CI cụm + Benjamini–Hochberg, CMA-ES, tối ưu Bayes/TPE, kiến trúc plugin/adapter qua tiến trình con. **Bỏ** BT/Utility/PPO/DAgger khỏi chương này (chuyển phụ lục). Giữ Wilson/Elo | `AUTO_BALANCE.md` §3, §5 |
| 4 Thiết kế trò chơi (`3_Thiet_ke_tro_choi.tex`) | ⚠️ rút gọn | Đổi thành "Các game thử nghiệm": TFT (chính, giữ phần lớn), Toy (3 cấu hình có đáp án, 1–2 trang). Mỗi game: thành phần, tham số, ràng buộc khai báo trong schema | `GAME_DESIGN_TFT.md`, `AUTO_BALANCE.md` §4 |
| 5 Thực nghiệm (`4_Ket_qua_thuc_nghiem.tex`) | ⚠️ sửa | Kiến trúc: lõi BalanceKit ↔ giao thức adapter ↔ 3 adapter. Kiểm thử: test lõi trên Toy, `check-adapter`, V1–V10. Sản phẩm: CLI + `report.html`; game Android là sản phẩm phụ | `AUTO_BALANCE.md` §2, §7; `reports/bk-validate/` |
| 6 Giải pháp & đóng góp (`5_Giai_phap_dong_gop.tex`) | ❌ viết lại | 6.1 Hợp đồng adapter – game quy về thành phần/tham số/trận/kết quả · 6.2 Đo đã khử nhiễu (RQ1) · 6.3 Quy trách nhiệm (RQ2) · 6.4 Tối ưu có ràng buộc, so 3 thuật toán (RQ3) · 6.5 **Tổng quát: V6/V7 trên TFT + 3 cấu hình Toy, chi phí viết adapter (RQ4)** · 6.6 Kết quả trên Pixel Beast Tactics, holdout (RQ5) | `reports/bk-*` (G1–G7) |
| 7 Kết luận (`6_Ket_luan.tex`) | ❌ viết lại | Hạn chế: chỉ một game thật, chỉ tham số số học, cần mô phỏng tất định, bot không giống người, chưa thử game ngoài repo | – |
| Phụ lục A | ✅ giữ | 30 tướng, 20 trang bị | |
| Phụ lục B | ⚠️ thêm | Lệnh tái lập `balancekit`, đặc tả adapter (rút gọn `ADAPTER_SPEC.md`) | `AUTO_BALANCE.md` §3, §7 |
| Phụ lục C | ➕ mới | AI tướng L0/L1/L2 (BT + Utility, PPO + BC/DAgger) và thí nghiệm M10 – vì phiếu giao nhiệm vụ yêu cầu | `reports/m10-ai/`, `reports/combat-l2.md` |
| Tóm tắt VN/EN, lời cảm ơn | ❌ viết lại cuối cùng | | |

## Phần AI tướng cũ đi đâu
- Toàn bộ chuyển sang **Phụ lục C** (~3–4 trang, giữ hình fig_a, fig_f, cây hành vi). Thân báo cáo chỉ có một câu: adapter TFT dùng
  bot Dễ/Thường/Khó + AI L1 làm chính sách chơi thử.
- Không còn RQ về trình độ người chơi trong thân báo cáo; nếu G3 có V9/V10 cho TFT thì trình bày như kết quả phụ.

## Hình và bảng cần cho trọng tâm mới
| # | Nội dung | Có từ |
|---|---|---|
| H-A | Kiến trúc: lõi chung – giao thức adapter – TFT + Toy | `figures.py` (từ `AUTO_BALANCE.md` §2) |
| H-B | Top-4 / tỉ lệ thắng thô vs Δ đã khử nhiễu (RQ1); trên Toy so với đáp án | G1 |
| H-C | Cài lệch: precision/recall và khôi phục, **mỗi game một cột** (RQ2, RQ4) | G3–G5, G7 |
| H-D | Hàm lỗi theo số trận mô phỏng: greedy / CMA-ES / Bayes (RQ3) | G5, G7 |
| H-E | Δ trước/sau trên holdout của Pixel Beast Tactics (RQ5) | G7 |
| B-A | Hợp đồng adapter: schema, records, lệnh | `AUTO_BALANCE.md` §3 |
| B-B | Chi phí adapter: số dòng, số giờ, tính năng hỗ trợ (V2/V4/V9) theo game | G0, G2 |
| B-C | Bộ kiểm định V1–V10 × (TFT + 3 cấu hình Toy) | G3, G7 |

## Thứ tự viết
1. Chương 2–3 ngay (không chờ code). 2. Chương 6 khi có số G1–G7 (chiếm điểm nhất). 3. Sửa chương 4–5.
4. Phụ lục C (gom phần AI cũ). 5. Chương 7, tóm tắt, lời cảm ơn cuối cùng.
