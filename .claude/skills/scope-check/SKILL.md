---
name: scope-check
description: "So phạm vi hiện tại với ROADMAP_TFT.md và hạn đồ án (12/01/2027): việc phát sinh, việc trễ, đề xuất cắt. 'Có bị phình phạm vi không', 'kịp hạn không'."
argument-hint: "[M0..M10 | tuần N | tên tính năng]"
---

# Scope Check

Chỉ đọc và báo cáo, không sửa file.

## 1. Mốc gốc
- `ROADMAP_TFT.md`: bảng tuần (tuần 1 = 23/09/2026, hạn 12/01/2027), các mốc M0–M10, mục "Ngoài phạm vi", ghi chú ưu tiên.
- `UI_ROADMAP.md`, `CODEX_TASKS_TFT.md` cho việc làn VIEW.
- Tham số là mốc → đọc mốc đó; là tính năng → tìm trong ROADMAP và `GAME_DESIGN_TFT.md`; không có → toàn bộ roadmap.
Mốc không liệt kê việc nào (chỉ có tiêu đề) → **NOT ASSESSED**, không tính phần trăm.

## 2. Hiện trạng
- Đếm `[x]` / `[ ]` theo mốc.
- `git log --oneline --since=<ngày bắt đầu mốc>`; commit có tiền tố `M<n>:`, `VIEW:`, `ART:`, `LOGIC:`.
- Commit/việc không thuộc mục nào trong roadmap = **phát sinh**. Việc nằm trong "Ngoài phạm vi" mà đã làm = phát sinh cần giải thích.
- Tính tuần hiện tại từ ngày hôm nay theo bảng tuần; so với tuần dự kiến của mỗi mốc.

## 3. Báo cáo
```
## Scope Check: <phạm vi> – <ngày> (tuần N/16)
### Tiến độ theo mốc | Mốc | Tuần dự kiến | Xong/Tổng | Trạng thái (đúng hạn / trễ / chưa tới) |
### Việc phát sinh | Việc | Commit/nguồn | Cần thiết? | Công (S/M/L) |
### Việc bị bỏ | Việc | Lý do | Ảnh hưởng |
### Rủi ro hạn chót: Thấp/TB/Cao – lý do (số tuần còn lại vs việc còn lại)
### Đề xuất: Cắt / Hoãn sang "Ngoài phạm vi" / Giữ / Cần người dùng quyết
**Kết luận: ĐÚNG TIẾN ĐỘ / CẦN CHÚ Ý / TRỄ / NOT ASSESSED**
```
Ưu tiên giữ những gì phục vụ báo cáo đồ án: bản chơi offline, AI tướng (M7), thí nghiệm và báo cáo (M10). Luôn định lượng ("còn 9 việc, 10 tuần"), không nói chung chung.
