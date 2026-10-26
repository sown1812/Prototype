# Thí nghiệm AI giao tranh – M10 (2026-10-26)

Số liệu và bảng đầy đủ ở dưới, hình trong thư mục này (`fig_*.png`), số thô ở `*.csv`.
Chạy sau lượt cân bằng 1 (`../tft-balance-v1.md`); model L2 là bản huấn luyện trước đợt cân bằng (`models/combat-l2.json`).

## Kết luận chính
1. **Thứ hạng: L2 ≥ L1 > L0.** Elo L1 1047, L2 1063 (L0 = 1000). Đấu trực tiếp L2 thắng L1 55,3% (52,5–58,1%) trên bộ đề chưa dùng lúc
   phát triển (seed 3); trước đợt cân bằng là 51,6% (seed 2) – nên coi L2 *ngang hoặc nhỉnh hơn* L1. Không bắc cầu: L1 thắng L0 đậm hơn
   (59,6%) so với L2 thắng L0 (56,0%) – L2 học từ L1 và tự đấu nên mạnh nhất khi gặp kiểu chơi của L1.
2. **AI càng có lợi khi đội càng đông** (hình B): 1 đấu 1 không khác biệt (49–52%), lợi thế L1/L2 trước L0 tăng dần tới 61% / 58% ở 8 tướng.
   Với một tướng, việc "chọn ai để đánh" và "đứng đâu" gần như không có lựa chọn; giá trị của AI nằm ở phối hợp nhiều tướng.
3. **Ở 3★ lợi thế của L1 biến mất** (50,6%, hình C) trong khi L2 vẫn giữ 54–56%: trận 3★ ngắn, tướng chết sau vài đòn, chiến thuật
   kéo giãn/lùi của L1 không kịp phát huy.
4. **Lợi ích đến từ phối hợp cả đội, không từ một vai trò** (hình D): chỉ nâng một vai trò lên L1/L2 tăng tối đa ~4 điểm (đánh xa: 52–54%),
   nâng cả đội được 55–60%. Phù hợp với số hạng quan trọng nhất của L1 là *ưu tiên hạ gục* – cần nhiều tướng cùng dồn một mục tiêu.
5. **Hành vi** (hình E): L1 di chuyển gấp ~4 lần L0 (tank 0,74 so với 0,19 bước/giây) và đánh ít đòn hơn, nhưng **sống lâu hơn**
   (tank sống tới cuối 25% so với 15%, hỗ trợ 42% so với 32%); sát thương gây ra mỗi tướng gần như bằng nhau. Tức là thắng nhờ giữ quân sống
   và dồn sát thương đúng chỗ, không nhờ gây nhiều sát thương hơn. L2 đi ít hơn L1, giữ nhịp đánh như L0 mà vẫn sống gần bằng L1 ở tuyến sau.
6. **Trong ván 8 người, lợi thế nhỏ mỗi trận cộng dồn lớn** (hình F): 4 ghế dùng L1 vào top-4 77,0% (hạng TB 3,17), L2 63,2% (3,79),
   đối chứng L0 49,6% – khớp kỳ vọng 50%. Đối thủ ở đây là L0 nên thứ tự theo đúng tỉ lệ thắng trước L0 ở mục A.
7. **Chi phí:** 0,6 / 8,4 / 29,7 µs mỗi quyết định (L0 / L1 / L2) – cả ba đủ nhanh cho điện thoại và server (trận 8v8 vài mili giây).

## Giới hạn của phép đo
- Khoảng tin cậy Wilson coi các trận là độc lập. Thực tế 4 trận đối xứng của cùng một cặp đội có tương quan, nên khoảng thật rộng hơn một chút;
  các kết luận trên đều dựa vào chênh lệch vượt xa biên này, trừ L2 vs L1 (mục 1) – vì vậy chỉ kết luận "ngang hoặc nhỉnh hơn".
- Mục F: 4 ghế cùng brain trong một ván chia nhau 4 chỗ top-4, nên các ghế không độc lập (khoảng tin cậy hơi lạc quan); dòng đối chứng 49,6% cho thấy không có lệch hệ thống.
- Đội trong mục A–E là đội ngẫu nhiên (xếp theo vai trò như bot), không phải đội người chơi xây; mục F bổ sung bằng ván thật với bot.
- L2 chưa huấn luyện lại sau đợt cân bằng; nếu cần số mới nhất cho báo cáo thì tinh chỉnh vài triệu bước rồi chạy lại lệnh dưới.


L0 = RuleBrain, L1 = UtilityBrain, L2 = RlBrain (`combat-l2.json`). Bộ đề seed 3 (khác seed 1–2 dùng lúc phát triển/chọn checkpoint). Mỗi cặp đội × cặp brain đánh 4 trận đối xứng (đổi đội, đổi phe), hoà tính ½. Khoảng tin cậy: Wilson 95%.

## A. Vòng tròn – 300 cặp đội 8 tướng 2★

| Brain | Elo (L0 = 1000) | µs/quyết định | Số quyết định |
|---|---|---|---|
| L0 | 1000 | 0.61 | 2313651 |
| L1 | 1047 | 8.35 | 2018187 |
| L2 | 1063 | 29.73 | 2104046 |

| Cặp | Trận | Điểm brain trái | Wilson 95% | Hoà |
|---|---|---|---|---|
| L1 vs L0 | 1200 | 59.6% | 56.8%–62.4% | 0.1% |
| L2 vs L0 | 1200 | 56.0% | 53.2%–58.8% | 0.0% |
| L2 vs L1 | 1200 | 55.3% | 52.5%–58.1% | 0.3% |

## B. Theo cỡ đội (2★, 200 cặp mỗi cỡ)

| Cỡ đội | L1 vs L0 | L2 vs L0 | L2 vs L1 | Độ dài TB (giây) |
|---|---|---|---|---|
| 1 | 49.2% (45.8%–52.7%) | 51.2% (47.8%–54.7%) | 52.2% (48.7%–55.6%) | 9.9 |
| 2 | 56.3% (52.9%–59.7%) | 54.2% (50.7%–57.6%) | 50.6% (47.2%–54.1%) | 11.6 |
| 3 | 58.0% (54.5%–61.4%) | 55.7% (52.2%–59.1%) | 46.6% (43.2%–50.1%) | 13.1 |
| 5 | 60.8% (57.3%–64.1%) | 57.6% (54.2%–61.0%) | 47.2% (43.7%–50.7%) | 16.0 |
| 8 | 61.4% (58.0%–64.7%) | 58.2% (54.8%–61.6%) | 53.4% (49.9%–56.8%) | 18.7 |

## C. Theo số sao (8 tướng, 150 cặp mỗi mức)

| Sao | L1 vs L0 | L2 vs L0 | L2 vs L1 | Độ dài TB (giây) |
|---|---|---|---|---|
| 1★ | 57.2% (53.3%–61.2%) | 56.3% (52.3%–60.2%) | 53.6% (49.6%–57.5%) | 18.1 |
| 2★ | 61.0% (57.0%–64.8%) | 56.3% (52.3%–60.2%) | 54.4% (50.4%–58.4%) | 18.4 |
| 3★ | 50.6% (46.6%–54.6%) | 54.0% (50.0%–57.9%) | 56.1% (52.1%–60.0%) | 16.0 |

## D. Nâng brain cho một vai trò (còn lại L0) – đấu đội toàn L0, 300 cặp 8 tướng 2★

Tỉ lệ thắng của đội được nâng cấp. 30 tướng gồm 10 tank, 10 ranged, 5 assassin, 5 support nên đội 8 tướng ngẫu nhiên có trung bình ~2,7 tank, ~2,7 ranged, ~1,3 assassin, ~1,3 support.

| Vai trò được nâng | L1 | L2 |
|---|---|---|
| Tank | 48.9% (46.1%–51.7%) | 50.8% (48.0%–53.6%) |
| Ranged | 52.4% (49.5%–55.2%) | 53.9% (51.0%–56.7%) |
| Assassin | 50.9% (48.1%–53.7%) | 50.7% (47.8%–53.5%) |
| Support | 49.8% (47.0%–52.7%) | 50.2% (47.4%–53.1%) |
| **Cả đội** | 59.6% (56.8%–62.4%) | 55.2% (52.3%–58.0%) |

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
| L2 | Tank | 822 | 1606 | 16.7% | 0.30 | 0.64 | 2.18 |
| L2 | Ranged | 1798 | 767 | 44.7% | 0.42 | 0.77 | 2.03 |
| L2 | Assassin | 1120 | 1036 | 9.1% | 0.55 | 0.72 | 1.76 |
| L2 | Support | 716 | 1017 | 40.9% | 0.66 | 0.68 | 1.72 |

## F. Ván 8 người (bot Normal, 1000 ván mỗi dòng): ghế 0–3 dùng brain thử, ghế 4–7 dùng L0

Ghép cặp ngẫu nhiên nên ghế không có lợi thế; dòng L0 vs L0 là đối chứng (kỳ vọng 50%).

| Ghế 0–3 | Top-4 | Wilson 95% | Nhất | Hạng TB |
|---|---|---|---|---|
| L0 | 49.6% | 48.0%–51.1% | 12.4% | 4.51 |
| L1 | 77.0% | 75.6%–78.3% | 21.7% | 3.17 |
| L2 | 63.2% | 61.7%–64.7% | 18.0% | 3.79 |

Tổng thời gian chạy 3.3 phút. Tái lập: `dotnet run -c Release -- ai-experiments --seed 3 --pairs 300 --games 1000`.
