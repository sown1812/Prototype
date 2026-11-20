---
name: consistency-check
description: "Tìm mâu thuẫn giữa tài liệu và code: số liệu GAME_DESIGN_TFT.md vs TftCatalog/TftRules/Data, ROADMAP vs HANDOFF vs CODEX_TASKS_TFT, API trong HANDOFF còn tồn tại không. 'Tài liệu có khớp code không'."
argument-hint: "[units|traits|items|economy|docs|api|all]"
---

# Consistency Check

Chỉ đọc và báo cáo. Grep trước, chỉ đọc sâu chỗ nghi lệch.

## Nguồn sự thật
- **Luật và số liệu:** `GAME_DESIGN_TFT.md` (bản chốt) + "Nhật ký thay đổi số liệu". Bản cũ `Docs/legacy-sap/` không tính.
- **Code:** `Assets/_Game/Scripts/Logic/Tft/` (`TftCatalog.cs`, `Defs.cs`, `TftRules.cs`, `EffectNumbers.cs`, `Combat/TraitEffects.cs`, `Combat/AbilityBook.cs`), `Assets/_Game/Data/Tft/`, `Server/GameServer/UnitDataLoader.cs`.
- **Kế hoạch:** `ROADMAP_TFT.md`, `UI_ROADMAP.md`, `CODEX_TASKS_TFT.md`, `HANDOFF.md`.

## Kiểm tra
1. **units:** 30 tướng – tên/id, giá, tộc/hệ, máu, công, tốc đánh, giáp, kỹ năng; số tướng mỗi mức giá (8/7/6/5/4); mỗi tộc/hệ đúng 5 tướng.
2. **traits:** 12 tộc/hệ, mốc 2/4, hiệu ứng từng mốc.
3. **items:** 5 thành phần, 15 đồ ghép, công thức ghép, tối đa 3 món/tướng.
4. **economy:** vàng mỗi vòng, lãi, chuỗi, XP/cấp, giá reroll/XP, tỉ lệ cửa hàng theo cấp, kích thước kho tướng.
5. **docs:** việc [x] trong ROADMAP có commit/code thật; ROADMAP / UI_ROADMAP / CODEX_TASKS không mâu thuẫn trạng thái; ghi chú HANDOFF đã lỗi thời (vd bị đính chính về sau).
6. **api:** class/method/field nhắc trong HANDOFF và CODEX_TASKS_TFT còn tồn tại với đúng chữ ký (Grep tên).

Số trong code khác số trong tài liệu: tra `git log -S"<số hoặc tên>"` để xem bên nào đổi sau – bên mới hơn có thể đúng và bên kia chưa cập nhật.

## Báo cáo
```
## Consistency Check: <phạm vi> – <ngày>
### Mâu thuẫn | Mục | Tài liệu (file:dòng) | Code (file:dòng) | Bên nào mới hơn | Đề xuất |
### Tài liệu lỗi thời
### Không kiểm được (thiếu nguồn)
### Khớp: N mục
```
Không tự sửa. Đề xuất sửa code trong làn mình hoặc sửa tài liệu; thay đổi ở làn kia → ghi HANDOFF.md.
