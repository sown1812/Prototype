---
name: changelog
description: "Tạo changelog từ git log theo mốc ROADMAP: bản nội bộ (theo làn LOGIC/VIEW/ART) và bản cho người chơi/Google Play. 'Viết changelog', 'tóm tắt tuần này làm gì'."
argument-hint: "[<ref>..<ref> | --since YYYY-MM-DD | M<n> | play]"
---

# Changelog

## 1. Thu thập
- Khoảng commit: tham số; không có → từ tag gần nhất (`git describe --tags --abbrev=0`), không có tag → 7 ngày gần nhất. Ghi rõ khoảng đã dùng.
- `git log --no-merges --format='%h %ad %s' --date=short <khoảng>`; khi tiêu đề mơ hồ thì xem `git show --stat <hash>`.
- Đối chiếu `ROADMAP_TFT.md` (mục vừa đánh [x]), `HANDOFF.md` (mục mới), "Nhật ký thay đổi số liệu" trong `GAME_DESIGN_TFT.md`.
- Nhánh hiện tại là `tft`; nhắc người dùng nếu khoảng commit chứa commit chưa push.

## 2. Phân loại
Tính năng mới · Cải thiện · Sửa lỗi · Cân bằng (ghi số cũ → mới) · AI tướng · Đồ hoạ/UI · Hạ tầng/công cụ · Tài liệu. Nhóm theo làn: LOGIC, VIEW, ART, STORE.

## 3. Đầu ra
- **Nội bộ** (mặc định): đủ hash, nhóm theo làn, liệt kê API mới/đổi (lấy từ HANDOFF), việc roadmap đã xong, vấn đề còn tồn.
- **Người chơi** (`play`): tiếng Việt đơn giản, không hash/tên class, ≤ 500 ký tự cho mục "Có gì mới" của Google Play; có thể kèm bản tiếng Anh.
Không bịa thay đổi: chỉ ghi điều có trong commit hoặc tài liệu.

## 4. Lưu
Hỏi người dùng có muốn ghi vào `Docs/CHANGELOG.md` (thêm lên đầu, có ngày) hay `Store/` cho bản Google Play không.
