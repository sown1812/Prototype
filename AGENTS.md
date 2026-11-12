# Quy tắc chung cho mọi agent (Claude Code, Codex)

Dự án (đồ án tốt nghiệp): **BalanceKit – bộ công cụ tự cân bằng tham số dùng chung cho nhiều game**, dựa trên mô phỏng, thống kê và tối ưu – thiết kế gốc ở `AUTO_BALANCE.md` (trọng tâm từ 2026-11-12, đọc trước khi làm bất kỳ việc gì thuộc `Tools/Balance/`). Lõi `Tools/Balance/py/balancekit/` không được chứa gì riêng của một game; mọi thứ riêng game nằm trong adapter (TFT, SAP trong `BalanceSim`; Toy trong Python).
Môi trường thử nghiệm là game auto-battler kiểu TFT, 2D pixel art trên Unity 6 (Pixel Beast Tactics) – luật và số liệu ở `GAME_DESIGN_TFT.md`. Game là một trong ba game thử nghiệm của công cụ (cùng Toy và bản Super Auto Pets cũ). **AI điều khiển tướng (L0/L1/L2, RL) đã đóng băng, không phải lõi đồ án** – không sửa, không huấn luyện thêm; bot Dễ/Thường/Khó + L1 chỉ là chính sách chơi thử của adapter TFT.
Lộ trình ở `ROADMAP_TFT.md` (việc chính: mục M11) – chỉ làm task được giao, xong thì đánh dấu [x]. (Tài liệu bản kiểu Super Auto Pets cũ nằm ở `Docs/legacy-sap/`, chỉ để tham khảo; `Docs/legacy-sap/BALANCE_AI.md` có bài học kiểm định dùng lại được.)

## Phân làn
- Agent LOGIC: chỉ sửa `Assets/_Game/Scripts/Logic/`, `Assets/_Game/Tests/`, `Tools/Balance/` (BalanceKit, adapter, mô phỏng) và `Tools/Art/` (công cụ xử lý ảnh).
- Agent VIEW (Codex): chỉ sửa `Assets/_Game/Scripts/View/`, `Assets/_Game/Scripts/Data/`, `Assets/_Game/Scripts/Editor/`, `Assets/_Game/Data/`, `Assets/_Game/Prefabs/`, `Assets/_Game/Scenes/`, cấu hình import trong `Assets/_Game/Art/` và `Assets/Settings/` khi task ghi rõ. **Danh sách việc và hợp đồng API: `CODEX_TASKS_TFT.md`.**
- Muốn thay đổi file của làn kia (vd đổi API trong Logic): KHÔNG sửa, ghi đề xuất vào `HANDOFF.md`.

## Quy tắc code
- Code trong `Logic` là C# thuần: không `using UnityEngine`, không MonoBehaviour, không `UnityEngine.Random` – dùng `IRandom`.
- Luật lõi (cửa hàng, nâng sao, tộc/hệ, trang bị, giao tranh tất định) và thuật toán AI trong Logic phải có EditMode test; không cần test cho từng hàm nhỏ.
- Ảnh gốc từ ChatGPT để trong `ArtRaw/` (không commit), chạy `python Tools/Art/pixelize.py` để xuất vào `Assets/_Game/Art/Pixel/`.
- View chỉ gọi Logic và hiển thị, không tự tính luật chơi.
- Luôn commit kèm file `.meta` của file mới tạo.
- Không sửa `ProjectSettings/`, `Packages/manifest.json` trừ khi task yêu cầu.
- Commit nhỏ, message dạng `M2: add ShopLogic.Buy + tests`.

## Kết thúc mỗi task
- Đảm bảo compile không lỗi và test pass.
- Cập nhật checkbox trong `ROADMAP_TFT.md`, ghi ngắn vào `HANDOFF.md` nếu làn kia cần biết (API mới, tên class, thay đổi).
