# Kiểm định V1–V10 – Toy – 8 người, đội 6 quân, xếp hạng

game: toy-ffa · ván mỗi lần chạy: 8000 · seed: A = dev(0) = 1000000, B = dev(1) = 2000000 · chính sách: normal · loại record đo: tất cả · tổng ván mô phỏng: 56000 · thời gian mô phỏng (giây): 225

| # | Kiểm tra | Kết quả | Tóm tắt |
|---|---|---|---|
| V1 | Tất định | đạt | 2 lần × 100 ván cùng seed: records.jsonl giống từng byte, metrics.json giống (bỏ khoá thời gian chạy) |
| V2 | Công bằng ghế | đạt | ffa: 8 ghế × 8000 ván, tỉ lệ nửa trên 49.0–50.6% (TB 50.0%), lệch nhất ghế 2, 0 ghế lệch có ý nghĩa sau BH |
| V3 | A/A (hai khối seed, cùng bộ số) | đạt | 44 thành phần đủ dữ liệu: khác nhau có ý nghĩa sau BH 0 (đạt khi 0); chưa hiệu chỉnh 2.3% (lý thuyết 5%), RMS z 0.90, tương quan Δ 0.940; nhãn OP/Yếu: 6 vs 6, trùng 6, lật 0 |
| V4 | Nhân bản | bỏ qua | adapter không khai báo khả năng `clone` |
| V5 | Hai thước đo (Δ hồi quy vs tỉ lệ thắng thô) | thông tin | Spearman toàn bộ 0.05 trên 44 thành phần; 2 thành phần ngược chiều rõ. Chỉ để đọc: tỉ lệ thô thiên lệch khi có biến kiểm soát (RQ1), không dùng làm tiêu chí đạt. |
| V6 | Cài lệch (6 thành phần, ±20% mọi tham số có `power`) | đạt | bắt đúng 6/6 (recall 1.00, ngưỡng ≥ 0.83), precision 0.86 (≥ 0.8), AUC |z| 1.000 (≥ 0.9); 1 báo oan (đổi nhãn OP/Yếu) trên 44 thành phần; 8 thành phần không cài dịch có ý nghĩa nhưng không đổi nhãn |
| V7 | Khôi phục (6 thành phần bị cài, tối ưu `greedy`) | **trượt** | khôi phục 1/6 (ngưỡng ≥ 0.83; số ±5% hoặc tác dụng ±2 điểm Δ); 0 nhãn oan mới (≤ 1); thành phần ngoài bộ cài bị đổi: 5 (trong đó vốn ổn ở gốc: 2); đã tiêu 128000 ván |
| V8 | Ổn định đề xuất (3 khối seed, tối ưu `greedy`) | đạt | thành phần được đổi mỗi lần: 6, 6, 6; Jaccard TB 1.00 (≥ 0.5); đổi ngược chiều giữa các lần: 0 (đạt khi 0) |
| V9 | Thang chính sách (đấu chung) | đạt | ghế xoay vòng normal, greedy; normal < greedy: 55.5% (đạt khi cận dưới CI > 50% ở mọi bậc) |
| V10 | Δ theo chính sách | thông tin | nhãn OP/Yếu theo chính sách: normal 6, greedy 7; 6/7 thành phần cùng nhãn ở mọi chính sách; Spearman Δ normal–greedy 0.57 |

## V2 – Công bằng ghế

| Ghế | Tỉ lệ nửa trên | Hạng TB | p |
|---|---|---|---|
| 1 | 50.6% | 4.50 | 0.283 |
| 2 | 49.0% | 4.55 | 0.077 |
| 3 | 49.9% | 4.49 | 0.788 |
| 4 | 50.1% | 4.48 | 0.788 |
| 5 | 50.3% | 4.49 | 0.546 |
| 6 | 49.9% | 4.51 | 0.876 |
| 7 | 50.2% | 4.48 | 0.655 |
| 8 | 49.9% | 4.51 | 0.841 |

## V5 – Hai thước đo (Δ hồi quy vs tỉ lệ thắng thô)

| Nhóm | Thành phần | Spearman(Δ, thô) | Ngược chiều rõ (|Δ| và |thô| ≥ 3) |
|---|---|---|---|
| `tag` | 14 | 0.38 | `tag:t6@4` |
| `unit` | 30 | 0.07 | `u04` |

## V6 – Cài lệch (6 thành phần, ±20% mọi tham số có `power`)

| Thành phần | Cài | Δ gốc | Δ sau cài | Đổi Δ | z | Bắt được |
|---|---|---|---|---|---|---|
| `u24` | +20% | -0.6 | +15.4 | +16.0 | +21.0 | ✔ |
| `u29` | +20% | +3.6 | +19.5 | +15.9 | +24.9 | ✔ |
| `u11` | +20% | +0.1 | +17.2 | +17.2 | +23.4 | ✔ |
| `u17` | −20% | -0.7 | -17.0 | -16.3 | -23.2 | ✔ |
| `u02` | −20% | -1.0 | -16.1 | -15.1 | -22.5 | ✔ |
| `u21` | −20% | -0.8 | -18.2 | -17.4 | -23.5 | ✔ |
| `u28` (không cài) | – | -0.5 | -2.7 | -2.2 | -3.6 | dịch có ý nghĩa, nhãn không đổi |
| `u01` (không cài) | – | -0.4 | +1.8 | +2.1 | +3.2 | dịch có ý nghĩa, nhãn không đổi |
| `u30` (không cài) | – | -0.4 | -2.5 | -2.1 | -3.1 | dịch có ý nghĩa, nhãn không đổi |
| `u26` (không cài) | – | -1.0 | -3.0 | -2.0 | -3.1 | dịch có ý nghĩa, nhãn không đổi |
| `u05` (không cài) | – | -0.5 | +1.5 | +1.9 | +2.9 | dịch có ý nghĩa, nhãn không đổi |
| `u27` (không cài) | – | +4.2 | +2.3 | -1.9 | -2.7 | dịch có ý nghĩa, nhãn không đổi |
| `u06` (không cài) | – | -0.6 | +1.4 | +1.9 | +2.7 | dịch có ý nghĩa, nhãn không đổi |
| `u04` (không cài) | – | +6.9 | +8.4 | +1.5 | +2.4 | dịch có ý nghĩa, nhãn không đổi |
| `tag:t6@4` (không cài) | – | -4.4 | -4.0 | +0.4 | +0.2 | báo oan (Yếu → ổn) |

## V7 – Khôi phục (6 thành phần bị cài, tối ưu `greedy`)

| Thành phần | Cài | Δ gốc (B) | Δ bị cài (B) | Δ sau tối ưu (B) | Tham số cuối so với gốc | Khôi phục |
|---|---|---|---|---|---|---|
| `u10` | +20% | -0.1 | +14.3 | +2.6 | -8%, +20% | ✘ |
| `u02` | +20% | -1.0 | +11.9 | +2.3 | -6%, +20% | ✘ |
| `u12` | +20% | -0.2 | +14.6 | +2.7 | -8%, +20% | ✘ |
| `u26` | −20% | -0.4 | -12.7 | -3.2 | +0%, -12% | ✘ |
| `u21` | −20% | -0.9 | -15.2 | -1.7 | +0%, -5% | ✔ số |
| `u24` | −20% | -0.2 | -14.5 | -3.8 | +0%, -12% | ✘ |

## V8 – Ổn định đề xuất (3 khối seed, tối ưu `greedy`)

| Thành phần | dev(0) | dev(1) | dev(2) |
|---|---|---|---|
| `tag:t6@2` | +11.8% | +11.8% | +11.8% |
| `u13` | +10.0% | +11.4% | +10.0% |
| `tag:t3@2` | -10.4% | -12.5% | -14.6% |
| `tag:t6@4` | +11.8% | +11.8% | +11.8% |
| `tag:t3@4` | -10.4% | -12.5% | -14.6% |
| `u04` | -10.5% | -12.3% | -10.5% |

## V9 – Thang chính sách (đấu chung)

| Cặp (yếu → mạnh theo khai báo) | Tỉ lệ thắng của phe mạnh hơn | CI 95% | Số cặp |
|---|---|---|---|
| normal < greedy | 55.5% | [55.0, 56.0] | 128000 |

## V10 – Δ theo chính sách

| Thành phần | normal | greedy |
|---|---|---|
| `tag:t3@4` | +5.9 **OP** | +7.5 **OP** |
| `tag:t3@2` | +6.5 **OP** | +7.1 **OP** |
| `u04` | +6.8 **OP** | +6.0 **OP** |
| `tag:t6@2` | -5.4 **Yếu** | -6.4 **Yếu** |
| `tag:t6@4` | -4.4 **Yếu** | -6.0 **Yếu** |
| `u13` | -5.9 **Yếu** | -5.4 **Yếu** |
| `u27` | +4.2 | +3.4 **OP** |
