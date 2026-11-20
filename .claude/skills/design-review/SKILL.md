---
name: design-review
description: "Duyệt một mục/tài liệu thiết kế trước khi code: đủ ý chưa, có mâu thuẫn nội bộ, cài đặt được trong Logic tất định không, test được không, vừa phạm vi đồ án không. 'Review thiết kế', 'mục này đủ để code chưa'."
argument-hint: "<file.md> [mục/heading]"
---

# Design Review

Đọc tài liệu theo heading (Grep `^#` rồi đọc đúng đoạn). Thường là một mục của `GAME_DESIGN_TFT.md`, `UI_ROADMAP.md`, hoặc tài liệu mới. Không có tham số → hỏi.

## Tiêu chí
1. **Đủ ý:** mục tiêu (người chơi cảm thấy gì), luật chính xác, mọi số liệu có giá trị cụ thể, trường hợp biên (hoà, bàn trống, đủ 3 món, hết tướng trong kho, tướng chết giữa lúc tung chiêu…), tương tác với hệ khác.
2. **Nhất quán:** không mâu thuẫn trong tài liệu, với mục khác của `GAME_DESIGN_TFT.md`, với code hiện có (chạy nhanh phần liên quan của `/consistency-check`).
3. **Cài đặt được:** tách thành Logic C# thuần + View chỉ hiển thị; ngẫu nhiên qua `IRandom`; tính theo tick/ms nguyên để tất định; chạy được trong BalanceSim/Server. Chỉ ra class nào trong `Logic/Tft/` sẽ đổi.
4. **Test được:** liệt kê 3–6 EditMode test nên viết (luật lõi, AI). Không đòi test getter.
5. **AI:** thay đổi có làm lệch quan sát/hành động của `Combat/CombatObs.cs` (218 số, 20 hành động) và buộc huấn luyện lại L2 (`Tools/Balance/models/combat-l2.json`) không? Nêu rõ nếu có.
6. **Phạm vi:** có nằm trong "Ngoài phạm vi" của ROADMAP không; công ước tính so với số tuần còn lại tới 12/01/2027.
7. **Hiển thị:** View cần gì từ Logic (event, field) – để ghi vào CODEX_TASKS_TFT/HANDOFF.

## Báo cáo
```
## Design Review: <tài liệu / mục> – <ngày>
### Phải sửa trước khi code
### Nên sửa
### Câu hỏi cần người dùng quyết
### Kế hoạch cài đặt: class đổi, test cần viết, việc cho làn VIEW
**Kết luận: DUYỆT / CẦN SỬA / CẦN SỬA LỚN / NOT ASSESSED (tài liệu trống)**
```
Không sửa tài liệu khi chưa được đồng ý.
