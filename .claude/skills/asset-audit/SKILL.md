---
name: asset-audit
description: "Soát asset pixel art: đặt tên, kích thước đúng ART_PROMPTS_PIXEL.md, bảng màu Endesga 32, alpha nhị phân, cài đặt import (Point, Sprite, không nén), thiếu .meta, asset mồ côi hoặc bị tham chiếu mà không tồn tại. 'Soát art', 'thiếu ảnh tướng nào'."
argument-hint: "[champions|items|traits|board|avatars|creeps|fx|ui|all]"
---

# Asset Audit

Chỉ đọc và báo cáo. Đo bằng Python/Bash, không ước lượng. Không có file để quét → **NOT ASSESSED**, không phải "đạt".

## 1. Chuẩn
- Kích thước từng nhóm và quy ước tên: `ART_PROMPTS_PIXEL.md` (và `ART_PROMPTS_PIXELLAB.md`, `SCENERY_COMPONENTS.md`, `UI_ROADMAP.md` mục 8 cho board/UI).
- Quy trình: `ArtRaw/<nhóm>/` → `python Tools/Art/pixelize.py <nhóm>` → `Assets/_Game/Art/Pixel/<nhóm>/` (nhóm `store` → `Store/`). Board/UI sinh bằng `Tools/Art/gen_pixel_art.py`, `pixelgen/`.
- Import: `Assets/_Game/Scripts/Editor/ArtAutoImporter.cs` đặt `filterMode: 0` (Point), `textureType: 8` (Sprite), `textureCompression: 0`. Đọc file này để lấy PPU/pivot đúng.
- Danh sách cần có: 30 tướng (`GAME_DESIGN_TFT.md` mục 5, id trong `Logic/Tft/TftCatalog.cs`), 20 đồ (5 thành phần + 15 ghép, mục 6), 12 biểu tượng tộc/hệ, quái PvE.

## 2. Kiểm tra (viết script Python tạm trong scratchpad, chạy với PIL)
1. **Đủ bộ:** mỗi id trong catalog có sprite; mỗi sprite có id tương ứng (mồ côi). Tìm tham chiếu thêm trong `Assets/_Game/Data/` (`.asset`, theo GUID của `.meta`) và `Scripts/View/`.
2. **Kích thước** đúng nhóm; **alpha** chỉ 0/255; **màu** thuộc Endesga 32 (trừ khi nhóm được tạo bằng `--no-palette` – ghi chú, không tính lỗi nếu tài liệu cho phép).
3. **`.meta`:** mỗi PNG có `.meta`; trong meta đúng filter/type/compression (bỏ qua khối platform có `overridden: 0`).
4. **Tên:** chữ thường, `snake_case`, tiền tố đúng nhóm; không trùng tên khác hoa/thường.
5. **Không commit ảnh gốc:** `ArtRaw/` không nằm trong git (`git ls-files ArtRaw`).
6. **Dung lượng:** PNG nào > 256 KB trong `Art/Pixel` là đáng ngờ với pixel art.

## 3. Báo cáo
```
## Asset Audit: <nhóm> – <ngày>
Đã quét: N file ở <thư mục>
| Loại lỗi | File | Chi tiết | Cách sửa |
### Thiếu (có id, không có ảnh) / Mồ côi (có ảnh, không ai dùng)
**Kết luận: NOT ASSESSED / ĐẠT / CẢNH BÁO / KHÔNG ĐẠT**
```
Sửa: ảnh sai thì chạy lại pixelize/gen (làn LOGIC sở hữu `Tools/Art/`); sửa `.meta` hoặc cấu hình import thuộc làn VIEW → ghi HANDOFF.md. Ghi đè PNG thì **giữ nguyên `.meta`** để không đứt GUID.
