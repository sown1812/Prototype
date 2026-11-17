# G7 – RQ2/RQ3/RQ4 trên Toy (có đáp án)

Lệnh: `cd Tools/Balance/py && python -m experiments.bk_g7_rq`. Đáp án thật = `toy.truth()` (log-odds β, 0 = cân bằng); lõi không nhìn thấy nó.

## RQ2 – quy trách nhiệm

| Cấu hình | Bị cài (β tuyệt đối ≥ 0,15) | Bắt được (recall) | Gắn nhãn đúng (precision) | Tham số xếp đầu đúng | Nguồn lệch (verdict) |
|---|---|---|---|---|---|
| `toy-pick` | 4 | 0.75 | 0.75 | 2/3 | component 4 |
| `toy-deck` | 5 | 0.80 | 1.00 | 4/4 | component 4 |
| `toy-ffa` | 8 | 0.62 | 1.00 | 4/5 | component 5 |

## RQ3 – so ba bộ tối ưu, cùng ngân sách (trung bình trên các khối seed; sai số chấm bằng đáp án thật)

| Cấu hình | Bộ tối ưu | Σβ² gốc | Σβ² sau | β lớn nhất (tuyệt đối) gốc → sau | Tham số đổi | Ván tiêu | Đạt holdout |
|---|---|---|---|---|---|---|---|
| `toy-pick` | greedy | 0.281 | 0.110 ± 0.063 | 0.30 → 0.22 | 3.0 | 15000 | 2/3 |
| `toy-pick` | cmaes | 0.281 | 0.227 ± 0.053 | 0.30 → 0.32 | 6.0 | 41000 | 0/3 |
| `toy-pick` | bayes | 0.281 | 0.174 ± 0.018 | 0.30 → 0.28 | 6.0 | 60000 | 1/3 |
| `toy-deck` | greedy | 0.745 | 0.233 ± 0.063 | 0.45 → 0.37 | 3.7 | 19000 | 3/3 |
| `toy-deck` | cmaes | 0.745 | 0.400 ± 0.106 | 0.45 → 0.37 | 3.7 | 50000 | 1/3 |
| `toy-deck` | bayes | 0.745 | 0.266 ± 0.090 | 0.45 → 0.37 | 3.7 | 60000 | 2/3 |
| `toy-ffa` | greedy | 0.486 | 0.128 ± 0.043 | 0.30 → 0.21 | 5.3 | 17000 | 3/3 |
| `toy-ffa` | cmaes | 0.486 | 0.257 ± 0.065 | 0.30 → 0.25 | 7.7 | 43000 | 3/3 |
| `toy-ffa` | bayes | 0.486 | 0.144 ± 0.060 | 0.30 → 0.21 | 7.0 | 60000 | 3/3 |

Đọc bảng: Σβ² nhỏ hơn = gần cân bằng thật hơn (0 = hoàn hảo); `Đạt holdout` = số khối seed qua đủ A1–A7 (§5.4). Tham số đổi ít hơn = ít xáo trộn thiết kế hơn.

