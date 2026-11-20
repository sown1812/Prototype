---
name: tech-debt
description: "Quét và xếp hạng nợ kỹ thuật: TODO/FIXME/HACK, code chết, vi phạm phân làn Logic/View, View tự tính luật, thiếu test luật lõi, magic number lệch tài liệu. 'Nợ kỹ thuật', 'dọn code gì trước'."
argument-hint: "[scan|report] [Logic|View|Tools|Server]"
---

# Tech Debt

Mặc định `scan` toàn bộ `Assets/_Game/Scripts/`, `Tools/`, `Server/` (bỏ `Library/`, `bin/`, `obj/`, `Docs/legacy-sap/`).

## Dấu hiệu cần quét
1. **Ghi chú nợ:** `TODO|FIXME|HACK|XXX|tạm|tạm thời` – kèm `git blame` để biết tuổi.
2. **Vi phạm kiến trúc (ưu tiên cao):**
   - Logic dùng UnityEngine / MonoBehaviour / Random không qua `IRandom`.
   - View tự tính luật chơi (công thức sát thương, vàng, lãi, mốc tộc/hệ, xác suất cửa hàng) thay vì gọi Logic – tìm số và công thức trong `Scripts/View/` trùng với `TftRules`/`EffectNumbers`.
   - `Server/` sao chép luật thay vì dùng chung Logic.
3. **Thiếu test luật lõi:** cửa hàng, nâng sao, tộc/hệ, trang bị, giao tranh tất định, thuật toán AI (`Assets/_Game/Tests/`). Không đòi test cho getter.
4. **Code chết:** class/hằng không còn ai tham chiếu (vd hằng khai báo nhưng không dùng), mã bản Super Auto Pets cũ (`BotPlayer`, `GhostPool`, `SearchAgent`, `Battle/`…) – chỉ đánh dấu, đừng xoá: một số vẫn dùng cho báo cáo/BalanceSim `run-legacy`. Kiểm tra tham chiếu bằng Grep trước khi kết luận.
5. **Số cứng lệch tài liệu:** số trong code khác `GAME_DESIGN_TFT.md`.
6. **File quá lớn:** `.cs` > 800 dòng hoặc hàm > 150 dòng.

## Báo cáo
```
## Tech Debt – <phạm vi> – <ngày>
| # | Loại | File:dòng | Mô tả | Rủi ro (C/T/Th) | Công (S/M/L) | Làn |
### Làm trước (rủi ro cao, công thấp)
```
Xếp theo rủi ro / công. Cột "Làn" cho biết ai được sửa (LOGIC / VIEW). `report` chỉ in bảng; hỏi người dùng có lưu vào `Docs/qa/tech-debt.md` không (cập nhật, không nhân bản dòng cũ).
