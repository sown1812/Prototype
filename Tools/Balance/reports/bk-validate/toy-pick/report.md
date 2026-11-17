# Kiểm định V1–V10 – Toy – chọn 1 nhân vật, đấu 1v1

game: toy-pick · ván mỗi lần chạy: 8000 · seed: A = dev(0) = 1000000, B = dev(1) = 2000000 · chính sách: normal · loại record đo: tất cả · tổng ván mô phỏng: 56000 · thời gian mô phỏng (giây): 49

| # | Kiểm tra | Kết quả | Tóm tắt |
|---|---|---|---|
| V1 | Tất định | đạt | 2 lần × 100 ván cùng seed: records.jsonl giống từng byte, metrics.json giống (bỏ khoá thời gian chạy) |
| V2 | Công bằng ghế | đạt | duel: phe đứng trước Δ +0.05 [-1.04, +1.14] (8000 trận) |
| V3 | A/A (hai khối seed, cùng bộ số) | đạt | 16 thành phần đủ dữ liệu: khác nhau có ý nghĩa sau BH 0 (đạt khi 0); chưa hiệu chỉnh 0.0% (lý thuyết 5%), RMS z 0.88, tương quan Δ 0.867; nhãn OP/Yếu: 3 vs 4, trùng 3, lật 1 |
| V4 | Nhân bản | bỏ qua | adapter không khai báo khả năng `clone` |
| V5 | Hai thước đo (Δ hồi quy vs tỉ lệ thắng thô) | thông tin | Spearman toàn bộ 0.99 trên 16 thành phần; 0 thành phần ngược chiều rõ. Chỉ để đọc: tỉ lệ thô thiên lệch khi có biến kiểm soát (RQ1), không dùng làm tiêu chí đạt. |
| V6 | Cài lệch (6 thành phần, ±20% mọi tham số có `power`) | đạt | bắt đúng 6/6 (recall 1.00, ngưỡng ≥ 0.83), precision 0.86 (≥ 0.8), AUC |z| 1.000 (≥ 0.9); 1 báo oan (đổi nhãn OP/Yếu) trên 16 thành phần; 0 thành phần không cài dịch có ý nghĩa nhưng không đổi nhãn |
| V7 | Khôi phục (6 thành phần bị cài, tối ưu `greedy`) | đạt | khôi phục 5/6 (ngưỡng ≥ 0.83; số ±5% hoặc tác dụng ±2 điểm Δ); 0 nhãn oan mới (≤ 1); thành phần ngoài bộ cài bị đổi: 3 (trong đó vốn ổn ở gốc: 0); đã tiêu 128000 ván |
| V8 | Ổn định đề xuất (3 khối seed, tối ưu `greedy`) | đạt | thành phần được đổi mỗi lần: 3, 4, 4; Jaccard TB 0.83 (≥ 0.5); đổi ngược chiều giữa các lần: 0 (đạt khi 0) |
| V9 | Thang chính sách (đấu chung) | đạt | ghế xoay vòng normal, greedy; normal < greedy: 53.0% (đạt khi cận dưới CI > 50% ở mọi bậc) |
| V10 | Δ theo chính sách | thông tin | nhãn OP/Yếu theo chính sách: normal 2, greedy 5; 2/5 thành phần cùng nhãn ở mọi chính sách; Spearman Δ normal–greedy 0.35 |

## V5 – Hai thước đo (Δ hồi quy vs tỉ lệ thắng thô)

| Nhóm | Thành phần | Spearman(Δ, thô) | Ngược chiều rõ (|Δ| và |thô| ≥ 3) |
|---|---|---|---|
| `hero` | 16 | 0.99 | – |

## V6 – Cài lệch (6 thành phần, ±20% mọi tham số có `power`)

| Thành phần | Cài | Δ gốc | Δ sau cài | Đổi Δ | z | Bắt được |
|---|---|---|---|---|---|---|
| `c02` | +20% | -0.7 | +18.3 | +19.0 | +8.0 | ✔ |
| `c10` | +20% | -1.6 | +19.0 | +20.6 | +8.7 | ✔ |
| `c01` | +20% | -4.0 | +17.0 | +21.1 | +9.2 | ✔ |
| `c04` | −20% | -2.3 | -23.5 | -21.2 | -9.5 | ✔ |
| `c07` | −20% | -9.1 | -25.4 | -16.3 | -7.4 | ✔ |
| `c14` | −20% | -4.4 | -24.7 | -20.3 | -9.0 | ✔ |
| `c11` (không cài) | – | +4.3 | +5.2 | +0.9 | +0.4 | báo oan (ổn → OP) |

## V7 – Khôi phục (6 thành phần bị cài, tối ưu `greedy`)

| Thành phần | Cài | Δ gốc (B) | Δ bị cài (B) | Δ sau tối ưu (B) | Tham số cuối so với gốc | Khôi phục |
|---|---|---|---|---|---|---|
| `c10` | +20% | +0.2 | +21.1 | +2.2 | -10%, +14% | ✔ tác dụng |
| `c08` | +20% | -1.8 | +19.3 | -1.0 | -10%, +13% | ✔ tác dụng |
| `c04` | +20% | +0.7 | +22.5 | +3.3 | -10%, +16% | ✔ tác dụng |
| `c06` | −20% | +1.3 | -20.7 | -4.4 | +0%, -14% | ✘ |
| `c02` | −20% | +1.1 | -18.6 | -1.1 | +0%, -6% | ✔ tác dụng |
| `c15` | −20% | -0.5 | -20.4 | -3.9 | +0%, -10% | ✔ tác dụng |

## V8 – Ổn định đề xuất (3 khối seed, tối ưu `greedy`)

| Thành phần | dev(0) | dev(1) | dev(2) |
|---|---|---|---|
| `c03` | -8.9% | -5.4% | -5.4% |
| `c11` | -7.5% | -11.3% | -7.5% |
| `c07` | +10.0% | +12.0% | +12.0% |
| `c14` | – | +13.0% | +8.7% |

## V9 – Thang chính sách (đấu chung)

| Cặp (yếu → mạnh theo khai báo) | Tỉ lệ thắng của phe mạnh hơn | CI 95% | Số cặp |
|---|---|---|---|
| normal < greedy | 53.0% | [51.9, 54.1] | 8000 |

## V10 – Δ theo chính sách

| Thành phần | normal | greedy |
|---|---|---|
| `c03` | +6.8 **OP** | +3.9 **OP** |
| `c11` | +5.7 **OP** | +3.3 **OP** |
| `c16` | -1.4 | -5.4 **Yếu** |
| `c09` | -0.5 | -4.9 **Yếu** |
| `c02` | +0.8 | -4.9 **Yếu** |
