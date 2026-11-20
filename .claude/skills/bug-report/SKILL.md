---
name: bug-report
description: "Viết báo cáo lỗi có cấu trúc từ mô tả/log/ảnh chụp, hoặc truy nguyên nhân trong code; đóng lỗi kèm test hồi quy. 'Báo lỗi', 'bug này do đâu', 'đóng bug'."
argument-hint: "[mô tả lỗi] | analyze <file/hệ> | close <BUG-id>"
---

# Bug Report

Lưu tại `Docs/qa/bugs/BUG-<NNN>-<slug>.md` (NNN tăng dần theo file đã có).

## Chế độ mô tả (mặc định)
Từ mô tả, log (`Logs/`, log Unity Editor `%LOCALAPPDATA%\Unity\Editor\Editor.log`, `Player.log` trong `AppData\LocalLow\<company>\<product>\`, `adb logcat -s Unity` trên Android), ảnh chụp:
```
# BUG-NNN: <tiêu đề ngắn>
Mức độ: S1 crash/mất ván · S2 sai luật/không chơi tiếp được · S3 sai hiển thị · S4 lặt vặt
Làn: LOGIC / VIEW / ART / SERVER   Nền tảng: Editor / Windows / Android   Commit: <git rev-parse --short HEAD>
## Tái hiện (bước đánh số; seed nếu có – ván TFT tái hiện được bằng seed)
## Mong đợi / Thực tế
## Nguyên nhân nghi ngờ (file:dòng – ghi rõ giả thuyết hay đã xác minh)
## Bằng chứng (log, ảnh, stack)
```
Thiếu thông tin quan trọng (bước tái hiện, nền tảng) → hỏi, đừng bịa.

## Chế độ analyze
Đọc code hệ được chỉ định, tìm lỗi thật: null, sai biên, sai thứ tự sự kiện, phụ thuộc thời gian thực/Random không tất định, View tự tính luật lệch Logic, coroutine chạy sau khi đối tượng bị huỷ. Chỉ báo điều có dẫn chứng file:dòng. Nếu được, viết test EditMode tái hiện trong `Assets/_Game/Tests/` để xác nhận.

## Chế độ close
Xác nhận đã sửa: commit sửa, test hồi quy (lỗi Logic **phải** có test EditMode fail trước khi sửa và pass sau khi sửa), chạy `/smoke-check quick`. Ghi khối "Đã đóng: <ngày>, commit, test" vào file bug.

Lỗi nằm ở làn kia → ghi đề xuất vào HANDOFF.md, không tự sửa.
