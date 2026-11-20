---
name: playtest-report
description: "Tạo mẫu ghi chơi thử, hoặc biến ghi chú/kết quả khảo sát (Google Form, Docs/survey/) thành báo cáo có cấu trúc: điểm vui, điểm khó chịu, cảm nhận AI L1 vs L2, độ khó, lỗi. 'Báo cáo chơi thử', 'tổng hợp khảo sát'."
argument-hint: "new | analyze <file ghi chú hoặc CSV khảo sát>"
---

# Playtest Report

Phục vụ việc M10 "Chơi thử với người thật" trong `ROADMAP_TFT.md` và chương đánh giá của báo cáo đồ án (`Docs/report/`). Phiếu khảo sát AI: `Docs/survey/`.

## new – mẫu cho một buổi chơi
Lưu `Docs/qa/playtest/<YYYY-MM-DD>-<P01…>.md`:
```
# Chơi thử <ngày> – <mã người chơi ẩn danh>
Build/commit · Nền tảng · Kinh nghiệm auto-battler (chưa/ít/nhiều) · Số ván · Mức bot · Brain AI (L1/L2 – người chơi không biết)
## 5 phút đầu: có hiểu cần làm gì không, chỗ bị kẹt
## Luồng ván: mua/bán, kéo thả, nâng sao, ghép đồ, tộc/hệ – cái gì dễ/khó
## AI tướng: hành động "thông minh", khoảnh khắc đáng nhớ, hành vi ngớ ngẩn
## Độ khó (1–5) · Độ vui (1–5) · Muốn chơi tiếp? · Hạng cuối
## Lỗi gặp phải (→ /bug-report)
## 3 việc ưu tiên rút ra
```

## analyze – tổng hợp
Đọc ghi chú/CSV. Với khảo sát nhiều người: số người, trung bình ± độ lệch, phân bố điểm từng câu; so L1 vs L2 bằng kiểm định hợp cỡ mẫu nhỏ (Wilcoxon / Mann-Whitney, hoặc kiểm định dấu) và **nói rõ cỡ mẫu nhỏ thì kết luận yếu**. Đối chiếu với số mô phỏng (`Tools/Balance/reports/m10-ai/`): cảm nhận người chơi có khớp Elo không.
```
## Tổng hợp chơi thử – <ngày>, N người
### Điểm số | Câu | TB | SD | Phân bố |
### L1 vs L2: cảm nhận vs mô phỏng
### Điều tốt · Điều gây khó chịu · Gây nhầm lẫn (kèm số người nêu)
### Lỗi → danh sách BUG cần tạo
### Đề xuất ưu tiên (gắn làn LOGIC/VIEW/ART)
```
Không suy diễn quá dữ liệu; trích nguyên văn ngắn khi có. Ẩn danh người chơi. Hỏi trước khi lưu vào `Docs/qa/playtest/summary-<ngày>.md` hoặc đưa số vào `Docs/report/`.
