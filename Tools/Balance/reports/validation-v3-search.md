# Kiểm định auto-balance

Config `v3-search` · 20000 ván/phép đo (heuristic) · seed 424242. ĐẠT / CẢNH BÁO / HỎNG theo ngưỡng ghi ở từng mục.

| Phép thử | Kết quả |
|---|---|
| V1 Tất định | ĐẠT |
| V2 Công bằng ghế | ĐẠT |
| V3 Nhiễu nền (A/A) và độ trung thực của CI | ĐẠT |
| V4 Quân nhân bản | ĐẠT |
| V5 Hai thước đo khớp nhau | ĐẠT |
| V6 Phát hiện lệch cài sẵn | ĐẠT |
| V7 Khôi phục tham số | batch HỎNG · greedy HỎNG · greedy×3 đồng thuận HỎNG |
| V8 Độ ổn định của bộ tối ưu | ĐẠT |

## V1 Tất định
Chạy 2 lần 500 ván cùng seed, so từng byte của games.jsonl (kể cả từng trận): giống hệt.
**ĐẠT** (0s)

## V2 Công bằng ghế
- Ghế p0: hạng 2.506 ± 0.016 
- Ghế p1: hạng 2.506 ± 0.015 
- Ghế p2: hạng 2.498 ± 0.016 
- Ghế p3: hạng 2.490 ± 0.015 
Cùng một bot ở cả 4 ghế thì hạng trung bình mỗi ghế phải ≈ 2.50 (luật ghép cặp, thứ tự ghế, RNG không thiên vị).
**ĐẠT** (2s)

## V3 Nhiễu nền (A/A) và độ trung thực của CI
8 lần đo độc lập × 20000 ván, cùng config. Với 29 quân đủ mẫu:
- Độ dao động thật giữa các lần / sai số chuẩn **theo cụm ván** (đang dùng): trung vị **0.94** (lý tưởng 1.0).
- Cùng tỉ số với sai số **nhị thức** (cách tính cũ): 1.26 → CI cũ hẹp hơn thực tế 1.3 lần.
- Tỉ lệ lần đo mà CI 95% không chứa giá trị trung bình chung: **3.0%** (lý tưởng ≈ 5%).
- Hàm lỗi (đã trừ nhiễu) giữa các lần đo: 0.1791 ± 0.0053 → thay đổi giảm lỗi < 0.0106 trên seed khác là chưa phân biệt được với nhiễu.
**ĐẠT** (7s)

## V4 Quân nhân bản
- Muỗi: gốc 52.6% vs bản sao 52.6% (chênh -0.1%, ngưỡng ±0.6%) 
- Kiến: gốc 49.9% vs bản sao 49.9% (chênh -+0.0%, ngưỡng ±0.6%) 
- Vịt: gốc 45.1% vs bản sao 45.0% (chênh +0.1%, ngưỡng ±0.6%) 
Hai quân giống hệt nhau (chỉ khác id) phải có tỉ lệ thắng như nhau trong sai số (ngưỡng hiệu chỉnh Bonferroni cho 3 phép so sánh).
**ĐẠT** (1s)

## V5 Hai thước đo khớp nhau
Tương quan hạng Spearman giữa **tỉ lệ thắng trận** và **hệ số hồi quy logistic** (tách đóng góp riêng của quân khỏi quân đi cùng): **ρ = 0.91** trên 29 quân.
Lệch hạng lớn nhất (tỉ lệ thắng bị nhiễu bởi quân đi cùng): Cóc #9→#17, Kiến #16→#24, Muỗi #13→#20, Rồng (Thìn) #19→#12
**ĐẠT** (2s)

## V6 Phát hiện lệch cài sẵn
- Cài −1/−1 cho **Dê (Mùi)**: thắng trận 57.6% → 57.5% (-0.1%), hệ số -0.04 ← BỎ SÓT
- Cài +1/+1 cho **Cóc**: thắng trận 54.9% → 58.4% (+3.5%), hệ số +0.20 phát hiện
- Cài −1/−1 cho **Trâu (Sửu)**: thắng trận 51.8% → 48.6% (-3.2%), hệ số -0.15 phát hiện
- Cài +1/+1 cho **Cá sấu**: thắng trận 51.0% → 54.2% (+3.2%), hệ số +0.14 phát hiện
- Cài +1/+1 cho **Kiến**: thắng trận 50.5% → 56.4% (+6.0%), hệ số +0.29 phát hiện
- Cài +1/+1 cho **Rái cá**: thắng trận 42.5% → 47.9% (+5.4%), hệ số +0.22 phát hiện
Phát hiện 5/6 quân bị cài lệch (đúng hướng, có ý nghĩa). Quân không bị đụng mà đổi ≥ 2% có ý nghĩa (lan truyền meta): 5/23.
Khả năng tách quân bị cài khỏi quân bị ảnh hưởng ké (AUC, 1.0 = tách hoàn hảo): **thắng trận 0.78** · **hệ số hồi quy 0.88**.
Quân không bị đụng vẫn đổi là **liên kết thật giữa các quân** (đối thủ đổi thì tỉ lệ thắng của mình đổi), không phải lỗi đo – V3/V4 đã xác nhận thước đo không thiên lệch. Tiêu chí: phát hiện đủ + tách được (AUC); lan truyền chỉ để tham khảo.
**ĐẠT** (3s)

## V7 Khôi phục tham số
**Chiến lược batch:**
- Kiến: gốc 2/2, cài thành 3/3, đưa về **1/4**
- Trâu (Sửu): gốc 3/9, cài thành 2/8, đưa về **2/9**
- Cá sấu: gốc 4/6, cài thành 5/7, đưa về **4/7**
- (không bị cài) Rồng (Thìn): 6/6 → 6/7
- (không bị cài) Vịt: 3/2 → 3/3
- Dê (Mùi): gốc 2/4, cài thành 1/3, đưa về **1/4**
- (không bị cài) Muỗi: 2/2 → 2/3
- Rái cá: gốc 3/3, cài thành 4/4, đưa về **3/4**
- Cóc: gốc 1/2, cài thành 2/3, đưa về **2/3**
- (kỹ năng) `start_fortify`: 3 → 4
Kéo về đúng hướng **4/6** (vượt quá gốc 1) · khoảng cách chỉ số tới gốc 12 → 12 · đổi oan **4** · hàm lỗi 0.0176 → 0.0035.

**Chiến lược greedy:**
- Kiến: gốc 2/2, cài thành 3/3, đưa về **3/2**
- Trâu (Sửu): gốc 3/9, cài thành 2/8, đưa về **3/8**
- Cá sấu: gốc 4/6, cài thành 5/7, đưa về **5/7**
- Dê (Mùi): gốc 2/4, cài thành 1/3, đưa về **1/3**
- (không bị cài) Khỉ (Thân): 1/3 → 1/2
- Rái cá: gốc 3/3, cài thành 4/4, đưa về **4/3**
- Cóc: gốc 1/2, cài thành 2/3, đưa về **1/3**
- (kỹ năng) `start_snipe_last`: 3 → 2
Kéo về đúng hướng **4/6** (vượt quá gốc 0) · khoảng cách chỉ số tới gốc 12 → 9 · đổi oan **2** · hàm lỗi 0.0176 → 0.0029.

**Chiến lược greedy×3:**
- Kiến: gốc 2/2, cài thành 3/3, đưa về **3/2**
- Trâu (Sửu): gốc 3/9, cài thành 2/8, đưa về **3/8**
- Cá sấu: gốc 4/6, cài thành 5/7, đưa về **5/7**
- Dê (Mùi): gốc 2/4, cài thành 1/3, đưa về **1/3**
- (không bị cài) Khỉ (Thân): 1/3 → 1/2
- Rái cá: gốc 3/3, cài thành 4/4, đưa về **4/3**
- Cóc: gốc 1/2, cài thành 2/3, đưa về **1/3**
- (kỹ năng) `start_snipe_last`: 3 → 2
Kéo về đúng hướng **4/6** (vượt quá gốc 0) · khoảng cách chỉ số tới gốc 12 → 9 · đổi oan **2** · hàm lỗi 0.0176 → 0.0029.

1 điểm chỉ số ≈ 2–3% tỉ lệ thắng, nên dừng ở nửa đường (đã vào ngưỡng ±2%) là giới hạn độ phân giải của thước đo, không phải sai hướng.
**batch HỎNG · greedy HỎNG · greedy×3 đồng thuận HỎNG** (188s)

## V8 Độ ổn định của bộ tối ưu
- Lần 1: cat:máu+, duck:máu+, goat:máu−, goldenturtle:công−, goldenturtle:máu−, jaderabbit:công−, lacbird:công−, lacbird:máu−, monkey:máu−, otter:công+, otter:máu+, pig:máu−, saola:công+, start_shield_front−, tiger:máu−
- Lần 2: cat:máu+, duck:máu+, goat:máu−, goldenturtle:công−, goldenturtle:máu−, jaderabbit:công−, lacbird:công−, lacbird:máu−, monkey:máu−, otter:công+, otter:máu+, pig:máu−, saola:công+, start_shield_front−, tiger:máu−
- Lần 3: cat:công+, duck:máu+, goat:máu−, goldenturtle:công−, goldenturtle:máu−, jaderabbit:công−, lacbird:công−, lacbird:máu−, monkey:máu−, otter:công+, otter:máu+, pig:máu−, saola:công+, start_shield_front−, tiger:máu−
Độ trùng (Jaccard) trung bình giữa 3 lần chạy với seed khác nhau: **92%**. Đồng thuận (≥ 2/3 lần): cat:máu+, duck:máu+, goat:máu−, goldenturtle:công−, goldenturtle:máu−, jaderabbit:công−, lacbird:công−, lacbird:máu−, monkey:máu−, otter:công+, otter:máu+, pig:máu−, saola:công+, tiger:máu−, start_shield_front−.
Trùng thấp nghĩa là một lần chạy đơn lẻ bị nhiễu dẫn dắt → chỉ nên áp phần đồng thuận (`--restarts 3`).
**ĐẠT** (13s)

