# Kiểm định V1–V10 – Toy – bộ 8 thẻ, đấu 1v1

game: toy-deck · ván mỗi lần chạy: 8000 · seed: A = dev(0) = 1000000, B = dev(1) = 2000000 · chính sách: normal · loại record đo: tất cả · tổng ván mô phỏng: 56000 · thời gian mô phỏng (giây): 120

| # | Kiểm tra | Kết quả | Tóm tắt |
|---|---|---|---|
| V1 | Tất định | đạt | 2 lần × 100 ván cùng seed: records.jsonl giống từng byte, metrics.json giống (bỏ khoá thời gian chạy) |
| V2 | Công bằng ghế | đạt | duel: phe đứng trước Δ -0.61 [-1.74, +0.52] (8000 trận) |
| V3 | A/A (hai khối seed, cùng bộ số) | đạt | 30 thành phần đủ dữ liệu: khác nhau có ý nghĩa sau BH 0 (đạt khi 0); chưa hiệu chỉnh 16.7% (lý thuyết 5%), RMS z 1.34, tương quan Δ 0.849; nhãn OP/Yếu: 5 vs 5, trùng 5, lật 0 |
| V4 | Nhân bản | bỏ qua | adapter không khai báo khả năng `clone` |
| V5 | Hai thước đo (Δ hồi quy vs tỉ lệ thắng thô) | thông tin | Spearman toàn bộ 0.60 trên 30 thành phần; 0 thành phần ngược chiều rõ. Chỉ để đọc: tỉ lệ thô thiên lệch khi có biến kiểm soát (RQ1), không dùng làm tiêu chí đạt. |
| V6 | Cài lệch (6 thành phần, ±20% mọi tham số có `power`) | đạt | bắt đúng 6/6 (recall 1.00, ngưỡng ≥ 0.83), precision 1.00 (≥ 0.8), AUC |z| 1.000 (≥ 0.9); 0 báo oan (đổi nhãn OP/Yếu) trên 30 thành phần; 0 thành phần không cài dịch có ý nghĩa nhưng không đổi nhãn |
| V7 | Khôi phục (6 thành phần bị cài, tối ưu `greedy`) | đạt | khôi phục 6/6 (ngưỡng ≥ 0.83; số ±5% hoặc tác dụng ±2 điểm Δ); 0 nhãn oan mới (≤ 1); thành phần ngoài bộ cài bị đổi: 6 (trong đó vốn ổn ở gốc: 1); đã tiêu 72000 ván |
| V8 | Ổn định đề xuất (3 khối seed, tối ưu `greedy`) | đạt | thành phần được đổi mỗi lần: 5, 5, 4; Jaccard TB 0.87 (≥ 0.5); đổi ngược chiều giữa các lần: 0 (đạt khi 0) |
| V9 | Thang chính sách (đấu chung) | đạt | ghế xoay vòng normal, greedy; normal < greedy: 64.9% (đạt khi cận dưới CI > 50% ở mọi bậc) |
| V10 | Δ theo chính sách | thông tin | nhãn OP/Yếu theo chính sách: normal 5, greedy 6; 5/6 thành phần cùng nhãn ở mọi chính sách; Spearman Δ normal–greedy 0.53 |

## V5 – Hai thước đo (Δ hồi quy vs tỉ lệ thắng thô)

| Nhóm | Thành phần | Spearman(Δ, thô) | Ngược chiều rõ (|Δ| và |thô| ≥ 3) |
|---|---|---|---|
| `card` | 24 | 0.55 | – |
| `tag` | 6 | 0.71 | – |

## V6 – Cài lệch (6 thành phần, ±20% mọi tham số có `power`)

| Thành phần | Cài | Δ gốc | Δ sau cài | Đổi Δ | z | Bắt được |
|---|---|---|---|---|---|---|
| `k18` | +20% | -0.1 | +14.7 | +14.8 | +11.1 | ✔ |
| `k07` | +20% | +0.1 | +15.0 | +15.0 | +9.3 | ✔ |
| `tag:light@3` | +20% | -2.9 | +7.0 | +9.9 | +4.2 | ✔ |
| `k02` | −20% | +12.0 | -6.7 | -18.6 | -11.6 | ✔ |
| `tag:earth@3` | −20% | +8.2 | -3.3 | -11.4 | -4.6 | ✔ |
| `k11` | −20% | +0.1 | -13.9 | -14.0 | -10.0 | ✔ |

## V7 – Khôi phục (6 thành phần bị cài, tối ưu `greedy`)

| Thành phần | Cài | Δ gốc (B) | Δ bị cài (B) | Δ sau tối ưu (B) | Tham số cuối so với gốc | Khôi phục |
|---|---|---|---|---|---|---|
| `k14` | +20% | -1.5 | +13.4 | -0.9 | +0% | ✔ số |
| `k03` | +20% | -0.7 | +12.8 | +0.4 | +0% | ✔ số |
| `k11` | +20% | -0.8 | +13.0 | -0.7 | +0% | ✔ số |
| `k13` | −20% | +0.4 | -14.8 | +0.3 | +0% | ✔ số |
| `k23` | −20% | -2.7 | -16.9 | -2.1 | +0% | ✔ số |
| `tag:fire@3` | −20% | -3.7 | -12.4 | -5.3 | -5% | ✔ số |

## V8 – Ổn định đề xuất (3 khối seed, tối ưu `greedy`)

| Thành phần | dev(0) | dev(1) | dev(2) |
|---|---|---|---|
| `k02` | -13.0% | -13.0% | -8.7% |
| `k09` | +17.6% | +17.6% | +17.6% |
| `tag:earth@3` | -12.5% | -4.2% | -16.7% |
| `k17` | -9.1% | -4.5% | -9.1% |
| `tag:dark@3` | +11.8% | +5.9% | – |

## V9 – Thang chính sách (đấu chung)

| Cặp (yếu → mạnh theo khai báo) | Tỉ lệ thắng của phe mạnh hơn | CI 95% | Số cặp |
|---|---|---|---|
| normal < greedy | 64.9% | [63.8, 65.9] | 8000 |

## V10 – Δ theo chính sách

| Thành phần | normal | greedy |
|---|---|---|
| `k09` | -10.3 **Yếu** | -13.0 **Yếu** |
| `k02` | +11.6 **OP** | +9.3 **OP** |
| `tag:earth@3` | +8.2 **OP** | +10.0 **OP** |
| `k17` | +8.2 **OP** | +5.9 **OP** |
| `tag:dark@3` | -6.4 **Yếu** | -7.5 **Yếu** |
| `k06` | -1.0 | -4.6 **Yếu** |
