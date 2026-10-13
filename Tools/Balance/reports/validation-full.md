# Kiểm định auto-balance

Config `base` · 20000 ván/phép đo (heuristic) · seed 424242. ĐẠT / CẢNH BÁO / HỎNG theo ngưỡng ghi ở từng mục.

| Phép thử | Kết quả |
|---|---|
| V1 Tất định | ĐẠT |
| V2 Công bằng ghế | ĐẠT |
| V3 Nhiễu nền (A/A) và độ trung thực của CI | ĐẠT |
| V4 Quân nhân bản | ĐẠT |
| V5 Hai thước đo khớp nhau | ĐẠT |
| V6 Phát hiện lệch cài sẵn | ĐẠT |
| V7 Khôi phục tham số | batch HỎNG · greedy CẢNH BÁO · greedy×3 đồng thuận CẢNH BÁO |
| V8 Độ ổn định của bộ tối ưu | CẢNH BÁO (dùng đồng thuận) |
| V9 Thang trình độ bot | ĐẠT |
| V10 Kết luận theo trình độ bot | THÔNG TIN |

## V1 Tất định
Chạy 2 lần 500 ván cùng seed, so từng byte của games.jsonl (kể cả từng trận): giống hệt.
**ĐẠT** (0s)

## V2 Công bằng ghế
- Ghế p0: hạng 2.503 ± 0.016 
- Ghế p1: hạng 2.508 ± 0.015 
- Ghế p2: hạng 2.502 ± 0.016 
- Ghế p3: hạng 2.488 ± 0.015 
Cùng một bot ở cả 4 ghế thì hạng trung bình mỗi ghế phải ≈ 2.50 (luật ghép cặp, thứ tự ghế, RNG không thiên vị).
**ĐẠT** (2s)

## V3 Nhiễu nền (A/A) và độ trung thực của CI
8 lần đo độc lập × 20000 ván, cùng config. Với 29 quân đủ mẫu:
- Độ dao động thật giữa các lần / sai số chuẩn **theo cụm ván** (đang dùng): trung vị **0.96** (lý tưởng 1.0).
- Cùng tỉ số với sai số **nhị thức** (cách tính cũ): 1.29 → CI cũ hẹp hơn thực tế 1.3 lần.
- Tỉ lệ lần đo mà CI 95% không chứa giá trị trung bình chung: **3.0%** (lý tưởng ≈ 5%).
- Hàm lỗi (đã trừ nhiễu) giữa các lần đo: 0.1812 ± 0.0038 → thay đổi giảm lỗi < 0.0075 trên seed khác là chưa phân biệt được với nhiễu.
**ĐẠT** (10s)

## V4 Quân nhân bản
- Muỗi: gốc 52.3% vs bản sao 52.5% (chênh -0.2%, ngưỡng ±0.6%) 
- Kiến: gốc 49.6% vs bản sao 49.7% (chênh -0.1%, ngưỡng ±0.6%) 
- Vịt: gốc 44.8% vs bản sao 44.6% (chênh +0.3%, ngưỡng ±0.6%) 
Hai quân giống hệt nhau (chỉ khác id) phải có tỉ lệ thắng như nhau trong sai số (ngưỡng hiệu chỉnh Bonferroni cho 3 phép so sánh).
**ĐẠT** (2s)

## V5 Hai thước đo khớp nhau
Tương quan hạng Spearman giữa **tỉ lệ thắng trận** và **hệ số hồi quy logistic** (tách đóng góp riêng của quân khỏi quân đi cùng): **ρ = 0.91** trên 29 quân.
Lệch hạng lớn nhất (tỉ lệ thắng bị nhiễu bởi quân đi cùng): Cóc #8→#16, Muỗi #13→#21, Kiến #17→#25, Cá chép #7→#14
**ĐẠT** (2s)

## V6 Phát hiện lệch cài sẵn
- Cài −1/−1 cho **Dê (Mùi)**: thắng trận 57.3% → 56.1% (-1.2%), hệ số -0.07 ← BỎ SÓT
- Cài +1/+1 cho **Cóc**: thắng trận 54.5% → 58.1% (+3.6%), hệ số +0.19 phát hiện
- Cài −1/−1 cho **Trâu (Sửu)**: thắng trận 51.7% → 49.1% (-2.6%), hệ số -0.12 phát hiện
- Cài +1/+1 cho **Cá sấu**: thắng trận 51.0% → 54.3% (+3.3%), hệ số +0.14 phát hiện
- Cài +1/+1 cho **Kiến**: thắng trận 50.1% → 56.1% (+6.0%), hệ số +0.29 phát hiện
- Cài +1/+1 cho **Rái cá**: thắng trận 42.3% → 47.5% (+5.2%), hệ số +0.21 phát hiện
Phát hiện 5/6 quân bị cài lệch (đúng hướng, có ý nghĩa). Quân không bị đụng mà đổi ≥ 2% có ý nghĩa (lan truyền meta): 5/23.
Khả năng tách quân bị cài khỏi quân bị ảnh hưởng ké (AUC, 1.0 = tách hoàn hảo): **thắng trận 0.88** · **hệ số hồi quy 0.91**.
Quân không bị đụng vẫn đổi là **liên kết thật giữa các quân** (đối thủ đổi thì tỉ lệ thắng của mình đổi), không phải lỗi đo – V3/V4 đã xác nhận thước đo không thiên lệch. Tiêu chí: phát hiện đủ + tách được (AUC); lan truyền chỉ để tham khảo.
**ĐẠT** (3s)

## V7 Khôi phục tham số
**Chiến lược batch:**
- Kiến: gốc 2/2, cài thành 3/3, đưa về **2/3**
- Trâu (Sửu): gốc 3/9, cài thành 2/8, đưa về **2/9**
- Cá sấu: gốc 4/6, cài thành 5/7, đưa về **4/7**
- (không bị cài) Chó (Tuất): 3/4 → 3/5
- (không bị cài) Vịt: 3/2 → 3/3
- Dê (Mùi): gốc 2/4, cài thành 1/3, đưa về **1/4**
- (không bị cài) Kim Quy: 3/9 → 2/9
- (không bị cài) Muỗi: 2/2 → 2/3
- Rái cá: gốc 3/3, cài thành 4/4, đưa về **3/4**
- Cóc: gốc 1/2, cài thành 2/3, đưa về **2/3**
- (kỹ năng) `start_fortify`: 3 → 4
Kéo về đúng hướng **5/6** (vượt quá gốc 0) · khoảng cách chỉ số tới gốc 12 → 11 · đổi oan **5** · hàm lỗi 0.0168 → 0.0046.

**Chiến lược greedy:**
- Kiến: gốc 2/2, cài thành 3/3, đưa về **3/2**
- Trâu (Sửu): gốc 3/9, cài thành 2/8, đưa về **3/8**
- Cá sấu: gốc 4/6, cài thành 5/7, đưa về **4/7**
- (không bị cài) Chó (Tuất): 3/4 → 3/5
- Dê (Mùi): gốc 2/4, cài thành 1/3, đưa về **1/3**
- Rái cá: gốc 3/3, cài thành 4/4, đưa về **3/4**
- (không bị cài) Chuột (Tý): 1/1 → 1/2
- Cóc: gốc 1/2, cài thành 2/3, đưa về **2/2**
- (kỹ năng) `faint_attack_behind`: 2 → 1
Kéo về đúng hướng **5/6** (vượt quá gốc 0) · khoảng cách chỉ số tới gốc 12 → 9 · đổi oan **3** · hàm lỗi 0.0168 → 0.0025.

**Chiến lược greedy×3:**
- Kiến: gốc 2/2, cài thành 3/3, đưa về **3/2**
- Trâu (Sửu): gốc 3/9, cài thành 2/8, đưa về **3/8**
- Cá sấu: gốc 4/6, cài thành 5/7, đưa về **4/7**
- Dê (Mùi): gốc 2/4, cài thành 1/3, đưa về **1/3**
- Rái cá: gốc 3/3, cài thành 4/4, đưa về **3/4**
- Cóc: gốc 1/2, cài thành 2/3, đưa về **2/2**
Kéo về đúng hướng **5/6** (vượt quá gốc 0) · khoảng cách chỉ số tới gốc 12 → 7 · đổi oan **0** · hàm lỗi 0.0168 → 0.0045.

1 điểm chỉ số ≈ 2–3% tỉ lệ thắng, nên dừng ở nửa đường (đã vào ngưỡng ±2%) là giới hạn độ phân giải của thước đo, không phải sai hướng.
**batch HỎNG · greedy CẢNH BÁO · greedy×3 đồng thuận CẢNH BÁO** (236s)

## V8 Độ ổn định của bộ tối ưu
- Lần 1: dog:máu−, duck:công+, goat:máu−, jaderabbit:máu−, lacbird:công−, otter:công+, otter:máu+, saola:công+, tiger:công−
- Lần 2: dog:công−, otter:máu+, saola:công+, tiger:công−
- Lần 3: dog:máu−, duck:công+, goat:máu−, goldenturtle:công−, goldenturtle:máu−, jaderabbit:máu−, lacbird:công−, otter:công+, otter:máu+, saola:công+, saola:máu+, tiger:công−
Độ trùng (Jaccard) trung bình giữa 3 lần chạy với seed khác nhau: **43%**. Đồng thuận (≥ 2/3 lần): dog:máu−, duck:công+, goat:máu−, jaderabbit:máu−, lacbird:công−, otter:công+, otter:máu+, saola:công+, tiger:công−.
Trùng thấp nghĩa là một lần chạy đơn lẻ bị nhiễu dẫn dắt → chỉ nên áp phần đồng thuận (`--restarts 3`).
**CẢNH BÁO (dùng đồng thuận)** (16s)

## V9 Thang trình độ bot
- heuristic: hạng 2.28
- random: hạng 3.94
- search: hạng 1.50
Trình độ phải tăng dần random < heuristic < search (hạng nhỏ hơn = giỏi hơn). Bot giỏi hơn khai thác được kỹ năng, nên số liệu của nó gần người chơi thật hơn.
**ĐẠT** (26s)

## V10 Kết luận theo trình độ bot
- Chim Lạc: heuristic 71%, search 64% → chỉ bot yếu thấy (có thể do bot chơi kém)
- Hổ (Dần): heuristic 57%, search 62% → chắc chắn (cả 2 bot)
- Chuột (Tý): heuristic 69%, search 61% → chắc chắn (cả 2 bot)
- Chó (Tuất): heuristic 57%, search 59% → chắc chắn (cả 2 bot)
- Dê (Mùi): heuristic 57%, search 56% → chắc chắn (cả 2 bot)
- Cá chép: heuristic 55%, search 56% → chỉ bot giỏi thấy
- Khỉ (Thân): heuristic 58%, search 51% → chỉ bot yếu thấy (có thể do bot chơi kém)
- Vịt: heuristic 42%, search 46% → chỉ bot yếu thấy (có thể do bot chơi kém)
- Rái cá: heuristic 42%, search 45% → chắc chắn (cả 2 bot)
- Lợn (Hợi): heuristic 49%, search 44% → chỉ bot giỏi thấy
- Sao la: heuristic 43%, search 41% → chỉ bot yếu thấy (có thể do bot chơi kém)
- Voi: heuristic 47%, search 38% → chỉ bot giỏi thấy
Lệch ở cả hai trình độ: 5 · chỉ bot giỏi: 3 · chỉ bot yếu: 4. Giống nguyên tắc của Riot: quân mạnh với mọi trình độ mới là vấn đề cân bằng; quân chỉ mạnh khi chơi giỏi là "quân kỹ thuật".
**THÔNG TIN** (138s)

