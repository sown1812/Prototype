# Quy tắc chung cho mọi agent (Claude Code, Codex)

Dự án: game auto-battler 2D trên Unity 6. Lộ trình ở `ROADMAP.md` – chỉ làm task được giao, xong thì đánh dấu [x].

## Phân làn
- Agent LOGIC: chỉ sửa `Assets/_Game/Scripts/Logic/`, `Assets/_Game/Tests/` và `Tools/Balance/` (công cụ cân bằng, xem `BALANCE_AI.md`).
- Agent VIEW: chỉ sửa `Assets/_Game/Scripts/View/`, `Assets/_Game/Scripts/Data/`, `Assets/_Game/Data/`, `Assets/_Game/Prefabs/`, `Assets/_Game/Scenes/`.
- Muốn thay đổi file của làn kia (vd đổi API trong Logic): KHÔNG sửa, ghi đề xuất vào `HANDOFF.md`.

## Quy tắc code
- Code trong `Logic` là C# thuần: không `using UnityEngine`, không MonoBehaviour, không `UnityEngine.Random` – dùng `IRandom`.
- Mọi hàm public trong Logic phải có EditMode test.
- View chỉ gọi Logic và hiển thị, không tự tính luật chơi.
- Luôn commit kèm file `.meta` của file mới tạo.
- Không sửa `ProjectSettings/`, `Packages/manifest.json` trừ khi task yêu cầu.
- Commit nhỏ, message dạng `M2: add ShopLogic.Buy + tests`.

## Kết thúc mỗi task
- Đảm bảo compile không lỗi và test pass.
- Cập nhật checkbox trong `ROADMAP.md`, ghi ngắn vào `HANDOFF.md` nếu làn kia cần biết (API mới, tên class, thay đổi).
