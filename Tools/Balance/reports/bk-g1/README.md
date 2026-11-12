# G1 – Đo sức mạnh trên game Toy (có đáp án)

Lệnh: `cd Tools/Balance/py && python -m experiments.bk_g1_toy --n 20000` · seed `report(0)` = 4000000 · chính sách normal.
Đáp án = `toy.truth()` (log-odds), quy về cùng mốc với ước lượng. Chỉ tính thành phần có n ≥ 300.

| Cấu hình | Phạt L2 | Ván | Thành phần | Tương quan Δ–đáp án | (trọng số 1/se²) | Tương quan **thô**–đáp án | Độ phủ CI 95% | RMS z | Nhãn đúng / bị cài | Nhãn oan | Đáng nhãn mà bị bỏ sót | Mô phỏng / đo (giây) |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| `pick` | λ = 1 (mặc định) | 20000 | 16 | 0.964 | 0.963 | 0.966 | 93.8% | 0.94 | 4 / 4 | 0 | – | 3 / 0.2 |
| `pick` | co rút Bayes | 20000 | 16 | 0.964 | 0.964 | 0.966 | 93.8% | 1.20 | 2 / 4 | 0 | c03, c14 | 3 / 0.3 |
| `deck` | λ = 1 (mặc định) | 20000 | 30 | 0.991 | 0.990 | 0.742 | 100.0% | 0.93 | 5 / 5 | 0 | – | 11 / 0.3 |
| `deck` | co rút Bayes | 20000 | 30 | 0.991 | 0.989 | 0.742 | 100.0% | 0.88 | 5 / 5 | 0 | – | 11 / 0.5 |
| `ffa` | λ = 1 (mặc định) | 20000 | 46 | 0.949 | 0.990 | 0.112 | 91.3% | 0.91 | 6 / 8 | 1 | – | 29 / 8.0 |
| `ffa` | co rút Bayes | 20000 | 46 | 0.965 | 0.988 | 0.112 | 89.1% | 1.32 | 4 / 8 | 0 | tag:t3@4, tag:t6@4 | 29 / 15.1 |

Đọc bảng:
- **RQ1:** ở `pick` (không nhiễu) thô ≈ hồi quy; ở `deck` và nhất là `ffa` (thiên lệch sống sót do tài nguyên) tỉ lệ thô gần như không nói gì về sức mạnh thật, Bradley–Terry + biến kiểm soát vẫn khớp đáp án.
- Độ phủ CI ≈ 95% và RMS z ≈ 1 → ước lượng không thiên lệch, khoảng tin cậy (sai số cụm theo ván) đúng cỡ.
- "Nhãn đúng / bị cài": thành phần bị cài lệch nhưng |Δ thật| < 5 (vd quân giá 5 +10% công) đúng ra chỉ ở mức Theo dõi.
- **Ablation – co rút Bayes thực nghiệm** (`measure(l2="auto")`, λ = 1/τ² ước lượng theo nhóm): chặn được nhãn oan ở mốc tag ít dữ liệu (λ = 1: `tag:t8@4`, 379 lượt, đáp án 0, bị gắn OP vì Benjamini–Hochberg nới ngưỡng khi đã có nhiều phát hiện thật) nhưng bỏ sót nhiều hơn (về mức Theo dõi), vì τ gộp cả mốc @2 và @4. Tổng thể λ = 1 cho F1 tốt hơn → mặc định; nhãn oan hiếm còn lại để tầng đồng thuận nhiều khối seed (V8, G5) chặn.
- Độ phủ CI và RMS z đọc ở dòng λ = 1 (co rút cố ý kéo ước lượng về 0 nên z lệch).

Chi tiết từng cấu hình: `toy-<cấu hình>/report.md`, số đầy đủ `measure.json`.
