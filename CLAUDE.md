@AGENTS.md

## Skill dự án (`.claude/skills/`, chỉ Claude Code dùng)
Tự dùng skill khi việc khớp, không cần người dùng gõ lệnh:
- Trước khi commit hoặc báo xong task: `/smoke-check quick` (đổi luật giao tranh/AI/ngẫu nhiên: `full`).
- Đổi số liệu tướng, tộc/hệ, trang bị, kinh tế: `/balance-check` trước và sau, cùng seed; rồi `/consistency-check` phần liên quan.
- Trước khi cài một mục thiết kế mới hoặc sửa lớn: `/design-review`.
- Người dùng báo lỗi: `/bug-report`; đóng lỗi Logic phải kèm test hồi quy.
- Thêm hoặc sinh lại ảnh trong `Assets/_Game/Art/Pixel/`: `/asset-audit <nhóm>`.
- Hỏi tiến độ, kịp hạn không: `/scope-check`. Tóm tắt thay đổi: `/changelog`.
- Game giật, AI chậm: `/perf-profile`. Dọn code: `/tech-debt`. Chơi thử, khảo sát: `/playtest-report`.
