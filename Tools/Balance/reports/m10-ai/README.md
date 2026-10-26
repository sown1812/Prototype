# Thí nghiệm AI giao tranh – M10 (2026-10-26)

Số liệu và bảng đầy đủ ở dưới, hình trong thư mục này (`fig_*.png`), số thô ở `*.csv`.
Chạy sau lượt cân bằng 2 (`../tft-balance-v2-hard.md`) với **L2 = v7** (`models/combat-l2.json`) – xem `../combat-l2.md`.
**Bộ đề seed 4**: mọi bộ đề, cặp đội thật và ván 8 người ở đây chưa từng dùng để chọn checkpoint (chọn trên seed 1 và seed 3).
Các bản trước của báo cáo (L2 v2, v5) nằm trong lịch sử git của file này.

## Kết luận chính
1. **Thứ hạng: L2 > L1 > L0.** Elo L1 1080, L2 1129 (L0 = 1000). L2 thắng L1 58,9% (56,1–61,7%) trên đội ngẫu nhiên và 55,3% (52,5–58,1%)
   trên đội hình thật; thắng L0 66,0% so với 63,0% của L1.
2. **Trên đội hình thật, lợi thế của AI lớn hơn nhiều** (hình G): L1 / L2 thắng L0 72,3% / 73,5% (đội ngẫu nhiên: 63,0% / 66,0%). Đội bot xây
   có đồ, 3★, lệch số tướng → quyết định nhắm đúng và giữ quân sống càng đáng giá. Bộ đề đội ngẫu nhiên đánh giá thấp tác dụng của AI.
3. **Ván 8 người** (hình F, đối thủ là L0): ghế L1 vào top-4 77,9%, ghế L2 77,6% (hạng TB 3,13 / 3,14), đối chứng L0 49,6% – **L2 ngang L1**.
   Các bản L2 trước kém L1 ở đây (v5: 66,4%, v6: 71,4%) dù đấu trận đã hơn: ván thật trừ máu theo **số sao bên thắng còn sống**, nên thắng đậm
   mới quan trọng. Thêm thưởng theo sao còn sống và học trên đội thật (v7) xoá khoảng cách này.
4. **AI càng có lợi khi đội càng đông** (hình B): 1 đấu 1 không khác biệt (~50%); ở 8 tướng L2 thắng L0 70,6% và L1 63,0%.
5. **Theo số sao** (hình C): L2 giữ lợi thế ở cả 1★/2★/3★ (59–66% trước L0); lợi thế của L1 nhỏ nhất ở 3★ (55,6%) – trận ngắn.
6. **Lợi ích đến từ phối hợp cả đội** (hình D): chỉ nâng một vai trò tăng tối đa ~3–4 điểm (tank/đánh xa lên L2: 53,5%), nâng cả đội: 62–67%.
7. **Hành vi** (hình E): L1 cơ động gấp ~4 lần L0 nhưng đánh ít đòn hơn; L2 cơ động nhất (~1 bước/giây) mà **giữ nhịp đánh như L0** và
   **sống lâu nhất** ở mọi vai trò (tank sống tới cuối 33,5% so với 26,9% L1 và 16,0% L0; sát thủ 16,4% / 9,9% / 6,2%).
8. **Chi phí:** 0,5 / 7,1 / 34 µs mỗi quyết định (L0 / L1 / L2) – đủ nhanh cho điện thoại và server.
9. **Vòng PvE không phân biệt AI:** cả ba brain thắng đợt quái ở mọi vòng (đã thử vòng 2–27), nên không đưa vào bảng.

## Giới hạn của phép đo
- Khoảng tin cậy Wilson coi các trận là độc lập; 4 trận đối xứng của cùng một cặp đội có tương quan nên khoảng thật rộng hơn một chút.
- Mục F: 4 ghế cùng brain trong một ván chia nhau 4 chỗ top-4 nên không độc lập; đối chứng 49,6% cho thấy không lệch hệ thống.
- Đội thật (mục G) do bot Normal xây, chưa phải đội người chơi; đủ khác đội ngẫu nhiên để đổi kết luận, nên cần ghi rõ bộ đề khi trích số.


L0 = RuleBrain, L1 = UtilityBrain, L2 = RlBrain (`combat-l2.json`). Bộ đề seed 4 (khác seed 1–2 dùng lúc phát triển/chọn checkpoint). Mỗi cặp đội × cặp brain đánh 4 trận đối xứng (đổi đội, đổi phe), hoà tính ½. Khoảng tin cậy: Wilson 95%.

## A. Vòng tròn – 300 cặp đội 8 tướng 2★

| Brain | Elo (L0 = 1000) | µs/quyết định | Số quyết định |
|---|---|---|---|
| L0 | 1000 | 0.49 | 2194433 |
| L1 | 1080 | 7.06 | 1956951 |
| L2 | 1129 | 33.95 | 1252657 |

| Cặp | Trận | Điểm brain trái | Wilson 95% | Hoà |
|---|---|---|---|---|
| L1 vs L0 | 1200 | 63.0% | 60.3%–65.7% | 0.1% |
| L2 vs L0 | 1200 | 66.0% | 63.3%–68.6% | 0.2% |
| L2 vs L1 | 1200 | 58.9% | 56.1%–61.7% | 0.5% |

## B. Theo cỡ đội (2★, 200 cặp mỗi cỡ)

| Cỡ đội | L1 vs L0 | L2 vs L0 | L2 vs L1 | Độ dài TB (giây) |
|---|---|---|---|---|
| 1 | 49.9% (46.4%–53.3%) | 51.2% (47.8%–54.7%) | 50.0% (46.5%–53.5%) | 9.6 |
| 2 | 54.6% (51.2%–58.0%) | 56.2% (52.7%–59.6%) | 50.0% (46.5%–53.5%) | 12.3 |
| 3 | 57.6% (54.2%–61.0%) | 59.6% (56.1%–62.9%) | 52.9% (49.4%–56.3%) | 13.9 |
| 5 | 60.9% (57.4%–64.2%) | 62.4% (59.0%–65.7%) | 53.8% (50.3%–57.2%) | 16.6 |
| 8 | 60.2% (56.8%–63.5%) | 70.6% (67.4%–73.7%) | 63.0% (59.6%–66.3%) | 19.1 |

## C. Theo số sao (8 tướng, 150 cặp mỗi mức)

| Sao | L1 vs L0 | L2 vs L0 | L2 vs L1 | Độ dài TB (giây) |
|---|---|---|---|---|
| 1★ | 62.6% (58.6%–66.4%) | 66.3% (62.5%–70.0%) | 55.7% (51.7%–59.6%) | 19.3 |
| 2★ | 57.5% (53.5%–61.4%) | 65.3% (61.4%–69.0%) | 60.2% (56.3%–64.1%) | 18.6 |
| 3★ | 55.6% (51.6%–59.5%) | 59.2% (55.2%–63.0%) | 56.2% (52.2%–60.1%) | 15.9 |

## D. Nâng brain cho một vai trò (còn lại L0) – đấu đội toàn L0, 300 cặp 8 tướng 2★

Tỉ lệ thắng của đội được nâng cấp. 30 tướng gồm 10 tank, 10 ranged, 5 assassin, 5 support nên đội 8 tướng ngẫu nhiên có trung bình ~2,7 tank, ~2,7 ranged, ~1,3 assassin, ~1,3 support.

| Vai trò được nâng | L1 | L2 |
|---|---|---|
| Tank | 48.8% (46.0%–51.7%) | 53.5% (50.6%–56.3%) |
| Ranged | 51.3% (48.5%–54.2%) | 53.6% (50.8%–56.4%) |
| Assassin | 50.4% (47.6%–53.2%) | 49.1% (46.3%–51.9%) |
| Support | 51.7% (48.9%–54.5%) | 52.0% (49.2%–54.8%) |
| **Cả đội** | 62.3% (59.5%–65.0%) | 67.1% (64.4%–69.7%) |

## E. Hành vi theo vai trò (brain đấu L0, 300 cặp × 2 trận, chỉ tính phe của brain)

| Brain | Vai trò | Sát thương gây ra | Sát thương nhận | Sống tới cuối | Bước đi/giây | Đòn đánh/giây | Kỹ năng/trận |
|---|---|---|---|---|---|---|---|
| L0 | Tank | 820 | 1628 | 16.0% | 0.20 | 0.65 | 2.24 |
| L0 | Ranged | 1745 | 795 | 38.1% | 0.13 | 0.79 | 2.00 |
| L0 | Assassin | 1148 | 1059 | 6.2% | 0.54 | 0.73 | 1.80 |
| L0 | Support | 697 | 1142 | 28.2% | 0.20 | 0.71 | 1.73 |
| L1 | Tank | 835 | 1559 | 26.9% | 0.76 | 0.51 | 2.12 |
| L1 | Ranged | 1785 | 741 | 47.3% | 0.47 | 0.73 | 2.03 |
| L1 | Assassin | 1055 | 1061 | 9.9% | 0.97 | 0.57 | 1.69 |
| L1 | Support | 721 | 1027 | 42.7% | 0.59 | 0.65 | 1.74 |
| L2 | Tank | 1026 | 1561 | 33.5% | 0.97 | 0.62 | 2.26 |
| L2 | Ranged | 1688 | 720 | 50.5% | 1.05 | 0.73 | 1.91 |
| L2 | Assassin | 1233 | 1028 | 16.4% | 1.00 | 0.69 | 1.89 |
| L2 | Support | 753 | 973 | 48.8% | 1.04 | 0.66 | 1.67 |

## G. Đội hình thật – 300 cặp đội lấy từ trận PvP của ván 8 bot Normal

Bộ đề A–E là đội ngẫu nhiên hai bên bằng số tướng, 0–1 đồ. Ở đây là đội bot xây theo tộc/hệ, tới 3 đồ, có 3★ và hai bên thường lệch số tướng.

| Cặp | Trận | Điểm brain trái | Wilson 95% | Hoà |
|---|---|---|---|---|
| L1 vs L0 | 1200 | 72.3% | 69.7%–74.8% | 0.8% |
| L2 vs L0 | 1200 | 73.5% | 71.0%–76.0% | 0.1% |
| L2 vs L1 | 1200 | 55.3% | 52.5%–58.1% | 2.6% |

## F. Ván 8 người (bot Normal, 1000 ván mỗi dòng): ghế 0–3 dùng brain thử, ghế 4–7 dùng L0

Ghép cặp ngẫu nhiên nên ghế không có lợi thế; dòng L0 vs L0 là đối chứng (kỳ vọng 50%).

| Ghế 0–3 | Top-4 | Wilson 95% | Nhất | Hạng TB |
|---|---|---|---|---|
| L0 | 49.6% | 48.0%–51.1% | 12.2% | 4.50 |
| L1 | 77.9% | 76.6%–79.1% | 21.8% | 3.13 |
| L2 | 77.6% | 76.3%–78.9% | 21.8% | 3.14 |

Tổng thời gian chạy 2.4 phút. Tái lập: `dotnet run -c Release -- ai-experiments --seed 4 --pairs 300 --games 1000`.
