# G3 – Kiểm định V1–V10 trên mọi adapter

Lệnh: `cd Tools/Balance/py && python -m experiments.bk_g3_validate` (từng game: `python -m balancekit validate --project ../projects/<game>.toml --n N`). Định nghĩa và ngưỡng: `AUTO_BALANCE.md` §5.4.

| Game | Ván/lần | V1 | V2 | V3 | V4 | V5 | V6 | V7 | V8 | V9 | V10 |
|---|---|---|---|---|---|---|---|---|---|---|---|
| [`toy-pick`](toy-pick/report.md) | 8000 | đạt | đạt | đạt | bỏ qua | thông tin | đạt | đạt | đạt | đạt | thông tin |
| [`toy-deck`](toy-deck/report.md) | 8000 | đạt | đạt | đạt | bỏ qua | thông tin | đạt | đạt | đạt | đạt | thông tin |
| [`toy-ffa`](toy-ffa/report.md) | 8000 | đạt | đạt | đạt | bỏ qua | thông tin | đạt | **trượt** | đạt | đạt | thông tin |

## Tóm tắt các mục chính

- `toy-pick` V3: 16 thành phần đủ dữ liệu: khác nhau có ý nghĩa sau BH 0 (đạt khi 0); chưa hiệu chỉnh 0.0% (lý thuyết 5%), RMS z 0.88, tương quan Δ 0.867; nhãn OP/Yếu: 3 vs 4, trùng 3, lật 1
- `toy-pick` V6: bắt đúng 6/6 (recall 1.00, ngưỡng ≥ 0.83), precision 0.86 (≥ 0.8), AUC |z| 1.000 (≥ 0.9); 1 báo oan (đổi nhãn OP/Yếu) trên 16 thành phần; 0 thành phần không cài dịch có ý nghĩa nhưng không đổi nhãn
- `toy-pick` V7: khôi phục 5/6 (ngưỡng ≥ 0.83; số ±5% hoặc tác dụng ±2 điểm Δ); 0 nhãn oan mới (≤ 1); thành phần ngoài bộ cài bị đổi: 3 (trong đó vốn ổn ở gốc: 0); đã tiêu 128000 ván
- `toy-pick` V8: thành phần được đổi mỗi lần: 3, 4, 4; Jaccard TB 0.83 (≥ 0.5); đổi ngược chiều giữa các lần: 0 (đạt khi 0)
- `toy-pick` V9: ghế xoay vòng normal, greedy; normal < greedy: 53.0% (đạt khi cận dưới CI > 50% ở mọi bậc)
- `toy-deck` V3: 30 thành phần đủ dữ liệu: khác nhau có ý nghĩa sau BH 0 (đạt khi 0); chưa hiệu chỉnh 16.7% (lý thuyết 5%), RMS z 1.34, tương quan Δ 0.849; nhãn OP/Yếu: 5 vs 5, trùng 5, lật 0
- `toy-deck` V6: bắt đúng 6/6 (recall 1.00, ngưỡng ≥ 0.83), precision 1.00 (≥ 0.8), AUC |z| 1.000 (≥ 0.9); 0 báo oan (đổi nhãn OP/Yếu) trên 30 thành phần; 0 thành phần không cài dịch có ý nghĩa nhưng không đổi nhãn
- `toy-deck` V7: khôi phục 6/6 (ngưỡng ≥ 0.83; số ±5% hoặc tác dụng ±2 điểm Δ); 0 nhãn oan mới (≤ 1); thành phần ngoài bộ cài bị đổi: 6 (trong đó vốn ổn ở gốc: 1); đã tiêu 72000 ván
- `toy-deck` V8: thành phần được đổi mỗi lần: 5, 5, 4; Jaccard TB 0.87 (≥ 0.5); đổi ngược chiều giữa các lần: 0 (đạt khi 0)
- `toy-deck` V9: ghế xoay vòng normal, greedy; normal < greedy: 64.9% (đạt khi cận dưới CI > 50% ở mọi bậc)
- `toy-ffa` V3: 44 thành phần đủ dữ liệu: khác nhau có ý nghĩa sau BH 0 (đạt khi 0); chưa hiệu chỉnh 2.3% (lý thuyết 5%), RMS z 0.90, tương quan Δ 0.940; nhãn OP/Yếu: 6 vs 6, trùng 6, lật 0
- `toy-ffa` V6: bắt đúng 6/6 (recall 1.00, ngưỡng ≥ 0.83), precision 0.86 (≥ 0.8), AUC |z| 1.000 (≥ 0.9); 1 báo oan (đổi nhãn OP/Yếu) trên 44 thành phần; 8 thành phần không cài dịch có ý nghĩa nhưng không đổi nhãn
- `toy-ffa` V7: khôi phục 1/6 (ngưỡng ≥ 0.83; số ±5% hoặc tác dụng ±2 điểm Δ); 0 nhãn oan mới (≤ 1); thành phần ngoài bộ cài bị đổi: 5 (trong đó vốn ổn ở gốc: 2); đã tiêu 128000 ván
- `toy-ffa` V8: thành phần được đổi mỗi lần: 6, 6, 6; Jaccard TB 1.00 (≥ 0.5); đổi ngược chiều giữa các lần: 0 (đạt khi 0)
- `toy-ffa` V9: ghế xoay vòng normal, greedy; normal < greedy: 55.5% (đạt khi cận dưới CI > 50% ở mọi bậc)

