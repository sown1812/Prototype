# Thí nghiệm AI giao tranh – M10 (2026-10-26)

Số liệu và bảng đầy đủ ở dưới, hình trong thư mục này (`fig_*.png`), số thô ở `*.csv`.
Chạy sau lượt cân bằng 1 (`../tft-balance-v1.md`) với **L2 = v5** (`models/combat-l2.json`, học lại trên số mới – xem `../combat-l2.md`).
Số của bản L2 cũ (v2) nằm trong lịch sử git của file này (commit ad7bce8) và model `models/combat-l2-v2.json`.

## Kết luận chính
1. **Thứ hạng: L2 > L1 > L0.** Elo L1 1047, L2 1092 (L0 = 1000). Đấu trực tiếp L2 thắng L1 59,4% (56,6–62,2%). Trước L0, L2 (60,0%)
   chỉ ngang L1 (59,6%): L2 học chủ yếu để thắng L1 (70% đối thủ lúc học), nên thứ hạng không bắc cầu.
2. **AI càng có lợi khi đội càng đông** (hình B): 1 đấu 1 không khác biệt (49–51%), lợi thế trước L0 tăng tới ~61% ở 8 tướng. L2 hơn L1
   rõ nhất ở 8 tướng (60,1%); ở 2–5 tướng hai bên gần ngang (50,6–53,4%). Giá trị của AI nằm ở phối hợp nhiều tướng.
3. **Theo số sao** (hình C): ở 3★ lợi thế của L1 biến mất (50,6%) vì trận ngắn, chiến thuật lùi/kéo giãn không kịp phát huy; L2 vẫn giữ
   57,0% trước L0 và 55,9% trước L1 – L2 được học cả trận 3★ (L1 là luật viết tay, không thích nghi).
4. **Lợi ích đến từ phối hợp cả đội, không từ một vai trò** (hình D): chỉ nâng một vai trò lên L1/L2 tăng tối đa ~2–3 điểm, nâng cả đội
   được ~59–60%. Phù hợp với số hạng quan trọng nhất của L1 là *ưu tiên hạ gục* – cần nhiều tướng cùng dồn một mục tiêu.
5. **Hành vi** (hình E): L1 di chuyển gấp ~4 lần L0 và đánh ít đòn hơn nhưng **sống lâu hơn** (tank 25% so với 15%); sát thương mỗi tướng
   gần như bằng nhau → thắng nhờ giữ quân sống và dồn sát thương đúng chỗ. L2 còn cơ động hơn (0,84–1,0 bước/giây) nhưng **giữ nhịp đánh
   gần như L0** (tank 0,63 đòn/giây so với 0,51 của L1) và tank gây sát thương nhiều nhất (948) – vừa di chuyển vừa không bỏ lỡ đòn.
6. **Ván 8 người** (hình F, đối thủ là L0): 4 ghế dùng L1 vào top-4 77,0% (hạng TB 3,17), L2 66,4% (3,61), đối chứng L0 49,6%.
   Lợi thế nhỏ mỗi trận cộng dồn thành chênh lệch lớn sau ~27 vòng. L1 xếp trên L2 ở đây dù thua L2 khi đấu trực tiếp – cùng hiện tượng không bắc cầu ở mục 1.
7. **Chi phí:** 0,4 / 6,3 / 30 µs mỗi quyết định (L0 / L1 / L2) – cả ba đủ nhanh cho điện thoại và server.

## Giới hạn của phép đo
- Khoảng tin cậy Wilson coi các trận là độc lập; 4 trận đối xứng của cùng một cặp đội có tương quan nên khoảng thật rộng hơn một chút.
- Checkpoint L2 chọn trên seed 1, rồi so 3 ứng viên trên seed 3 (bộ của mục A) – số mục A của L2 có thể lạc quan nhẹ. Mục B–D dùng bộ đề
  seed khác (103–108, 201–203) chưa từng dùng để chọn, và vẫn cho L2 ≥ L1.
- Mục F: 4 ghế cùng brain trong một ván chia nhau 4 chỗ top-4 nên không độc lập (khoảng tin cậy hơi lạc quan); đối chứng 49,6% cho thấy không lệch hệ thống.
- Đội ở mục A–E là đội ngẫu nhiên (xếp theo vai trò như bot), không phải đội người chơi xây; mục F bổ sung bằng ván thật với bot.


L0 = RuleBrain, L1 = UtilityBrain, L2 = RlBrain (`combat-l2.json`). Bộ đề seed 3 (khác seed 1–2 dùng lúc phát triển/chọn checkpoint). Mỗi cặp đội × cặp brain đánh 4 trận đối xứng (đổi đội, đổi phe), hoà tính ½. Khoảng tin cậy: Wilson 95%.

## A. Vòng tròn – 300 cặp đội 8 tướng 2★

| Brain | Elo (L0 = 1000) | µs/quyết định | Số quyết định |
|---|---|---|---|
| L0 | 1000 | 0.44 | 2259256 |
| L1 | 1047 | 6.30 | 1923014 |
| L2 | 1092 | 30.44 | 1425556 |

| Cặp | Trận | Điểm brain trái | Wilson 95% | Hoà |
|---|---|---|---|---|
| L1 vs L0 | 1200 | 59.6% | 56.8%–62.4% | 0.1% |
| L2 vs L0 | 1200 | 60.0% | 57.2%–62.7% | 0.0% |
| L2 vs L1 | 1200 | 59.4% | 56.6%–62.2% | 0.2% |

## B. Theo cỡ đội (2★, 200 cặp mỗi cỡ)

| Cỡ đội | L1 vs L0 | L2 vs L0 | L2 vs L1 | Độ dài TB (giây) |
|---|---|---|---|---|
| 1 | 49.2% (45.8%–52.7%) | 51.1% (47.6%–54.5%) | 50.8% (47.4%–54.3%) | 10.0 |
| 2 | 56.3% (52.9%–59.7%) | 56.2% (52.8%–59.6%) | 53.4% (50.0%–56.9%) | 11.8 |
| 3 | 58.0% (54.5%–61.4%) | 59.7% (56.2%–63.0%) | 50.6% (47.2%–54.1%) | 13.4 |
| 5 | 60.8% (57.3%–64.1%) | 56.6% (53.2%–60.0%) | 52.1% (48.7%–55.6%) | 16.3 |
| 8 | 61.4% (58.0%–64.7%) | 60.7% (57.3%–64.0%) | 60.1% (56.6%–63.4%) | 18.7 |

## C. Theo số sao (8 tướng, 150 cặp mỗi mức)

| Sao | L1 vs L0 | L2 vs L0 | L2 vs L1 | Độ dài TB (giây) |
|---|---|---|---|---|
| 1★ | 57.2% (53.3%–61.2%) | 59.2% (55.2%–63.0%) | 59.3% (55.4%–63.2%) | 18.5 |
| 2★ | 61.0% (57.0%–64.8%) | 61.3% (57.3%–65.1%) | 56.7% (52.7%–60.6%) | 18.6 |
| 3★ | 50.6% (46.6%–54.6%) | 57.0% (53.0%–60.9%) | 55.9% (51.9%–59.8%) | 16.2 |

## D. Nâng brain cho một vai trò (còn lại L0) – đấu đội toàn L0, 300 cặp 8 tướng 2★

Tỉ lệ thắng của đội được nâng cấp. 30 tướng gồm 10 tank, 10 ranged, 5 assassin, 5 support nên đội 8 tướng ngẫu nhiên có trung bình ~2,7 tank, ~2,7 ranged, ~1,3 assassin, ~1,3 support.

| Vai trò được nâng | L1 | L2 |
|---|---|---|
| Tank | 48.9% (46.1%–51.7%) | 51.7% (48.8%–54.5%) |
| Ranged | 52.4% (49.5%–55.2%) | 51.0% (48.2%–53.8%) |
| Assassin | 50.9% (48.1%–53.7%) | 48.8% (46.0%–51.7%) |
| Support | 49.8% (47.0%–52.7%) | 51.3% (48.5%–54.2%) |
| **Cả đội** | 59.6% (56.8%–62.4%) | 59.2% (56.4%–62.0%) |

## E. Hành vi theo vai trò (brain đấu L0, 300 cặp × 2 trận, chỉ tính phe của brain)

| Brain | Vai trò | Sát thương gây ra | Sát thương nhận | Sống tới cuối | Bước đi/giây | Đòn đánh/giây | Kỹ năng/trận |
|---|---|---|---|---|---|---|---|
| L0 | Tank | 804 | 1631 | 14.8% | 0.19 | 0.66 | 2.23 |
| L0 | Ranged | 1781 | 778 | 41.1% | 0.13 | 0.78 | 1.98 |
| L0 | Assassin | 1133 | 1049 | 7.0% | 0.49 | 0.73 | 1.81 |
| L0 | Support | 693 | 1117 | 32.5% | 0.22 | 0.70 | 1.73 |
| L1 | Tank | 822 | 1579 | 24.6% | 0.74 | 0.51 | 2.12 |
| L1 | Ranged | 1795 | 750 | 45.3% | 0.47 | 0.73 | 2.02 |
| L1 | Assassin | 1015 | 1045 | 11.2% | 0.94 | 0.57 | 1.71 |
| L1 | Support | 709 | 1013 | 42.1% | 0.59 | 0.64 | 1.72 |
| L2 | Tank | 948 | 1613 | 21.8% | 0.84 | 0.63 | 2.25 |
| L2 | Ranged | 1764 | 750 | 44.1% | 0.88 | 0.73 | 1.93 |
| L2 | Assassin | 1150 | 1050 | 13.4% | 1.00 | 0.68 | 1.85 |
| L2 | Support | 742 | 1025 | 40.4% | 1.01 | 0.65 | 1.71 |

## F. Ván 8 người (bot Normal, 1000 ván mỗi dòng): ghế 0–3 dùng brain thử, ghế 4–7 dùng L0

Ghép cặp ngẫu nhiên nên ghế không có lợi thế; dòng L0 vs L0 là đối chứng (kỳ vọng 50%).

| Ghế 0–3 | Top-4 | Wilson 95% | Nhất | Hạng TB |
|---|---|---|---|---|
| L0 | 49.6% | 48.0%–51.1% | 12.4% | 4.51 |
| L1 | 77.0% | 75.6%–78.3% | 21.7% | 3.17 |
| L2 | 66.4% | 64.9%–67.8% | 19.6% | 3.61 |

Tổng thời gian chạy 2.3 phút. Tái lập: `dotnet run -c Release -- ai-experiments --seed 3 --pairs 300 --games 1000`.
