# ART ORDER – danh sách hình cần gen bằng ChatGPT

Game hiện chạy bằng **ô màu tạm**. Hình nào gen xong chỉ cần thả vào đúng thư mục, gán vào asset là game tự dùng – không phải sửa code.

> **Tự động hoá:** chỉ cần **đặt đúng tên file** (cột "File") và thả vào bất kỳ đâu trong `Assets/_Game/Art/`. Unity sẽ tự:
> chuyển sang Sprite, đặt viền 9-slice cho khung/nút/panel, và gán vào `Unit_*.asset` / `UiSkin.asset` (chỉ gán vào ô đang trống).
> Muốn gán đè sau khi đổi tên/thay hình: menu **Game → Gán lại toàn bộ art**. Các bước thủ công bên dưới chỉ cần khi muốn chỉnh tay.

## Quy ước chung

- **Style prefix** – dán vào đầu MỌI prompt để các hình đồng bộ:
  > `Cute flat 2D cartoon game asset in the style of a casual mobile auto-battler, thick dark outline, soft cel shading, bright saturated colors, simple shapes, no text, no watermark.`
- Hình nhân vật / icon / khung: yêu cầu **"transparent background, PNG"**. Nếu ChatGPT trả nền trắng → xóa nền (remove.bg hoặc Canva) trước khi import.
- Nhân vật **quay mặt sang PHẢI** (code tự lật cho phe địch).
- Sau khi import vào Unity: chọn file → Inspector → **Texture Type = Sprite (2D and UI)** → Apply.
- Khung 9-slice (đánh dấu ✂): mở **Sprite Editor** → kéo 4 viền xanh (Border) vào trong phần góc bo → Apply.

---

## A. Nhân vật (10 hình) – ưu tiên CAO

- Thư mục: `Assets/_Game/Art/Units/`
- Kích thước: **512×512**, nền trong suốt, con vật nằm giữa, chừa ~8% lề.
- Gán: mở `Assets/_Game/Data/Units/Unit_<Tên>.asset` → kéo sprite vào ô **Sprite**.

| # | File | Asset | Prompt (sau style prefix) |
|---|------|-------|---------------------------|
| 1 | `ant.png` | Unit_Ant | `A brave little red ant warrior, full body, side view facing right, transparent background, PNG, 512x512.` |
| 2 | `mosquito.png` | Unit_Mosquito | `A cheeky grey mosquito with a long needle nose, hovering, side view facing right, transparent background, PNG, 512x512.` |
| 3 | `pig.png` | Unit_Pig | `A chubby pink pig with a coin-slot on its back like a piggy bank, side view facing right, transparent background, PNG, 512x512.` |
| 4 | `otter.png` | Unit_Otter | `A friendly brown otter holding a small shell, standing, side view facing right, transparent background, PNG, 512x512.` |
| 5 | `beaver.png` | Unit_Beaver | `A hardworking beaver with big front teeth and a flat tail, holding a small log, side view facing right, transparent background, PNG, 512x512.` |
| 6 | `hedgehog.png` | Unit_Hedgehog | `A grumpy hedgehog with sharp spikes, curled slightly, side view facing right, transparent background, PNG, 512x512.` |
| 7 | `dodo.png` | Unit_Dodo | `A goofy dodo bird with a big beak, cheering, side view facing right, transparent background, PNG, 512x512.` |
| 8 | `flamingo.png` | Unit_Flamingo | `An elegant pink flamingo standing on one leg, side view facing right, transparent background, PNG, 512x512.` |
| 9 | `crocodile.png` | Unit_Crocodile | `A tough green crocodile with a toothy grin, low stance, side view facing right, transparent background, PNG, 512x512.` |
| 10 | `turtle.png` | Unit_Turtle | `A calm sturdy sea turtle with a thick green shell, side view facing right, transparent background, PNG, 512x512.` |

---

## B. Nền (2 hình) – ưu tiên TRUNG BÌNH

- Thư mục: `Assets/_Game/Art/UI/`
- Kích thước: **1920×1080** (16:9), không trong suốt, KHÔNG có nhân vật.
- Gán: `Assets/_Game/Data/UiSkin.asset` → ô tương ứng.

| # | File | Ô trong UiSkin | Prompt |
|---|------|----------------|--------|
| 11 | `bg_prep.png` | Prep Background | `Wide 16:9 game background of a cozy wooden shop tent on a sunny meadow, empty center area for UI, soft blurred details, no characters, no text, 1920x1080.` |
| 12 | `bg_battle.png` | Battle Background | `Wide 16:9 side-view game battle arena background, grassy field with distant hills and blue sky, flat ground line at lower third, empty center, no characters, no text, 1920x1080.` |

---

## C. Khung & nút (4 hình) – ưu tiên TRUNG BÌNH

- Thư mục: `Assets/_Game/Art/UI/` · Nền trong suốt · ✂ = cần đặt Border 9-slice.

| # | File | Ô trong UiSkin | Kích thước | Prompt |
|---|------|----------------|-----------|--------|
| 13 | `slot_board.png` ✂ | Board Slot | 256×256 | `A rounded square empty slot frame made of light wood, thick outline, empty transparent-looking center, top-down UI element, transparent background, PNG.` |
| 14 | `slot_shop.png` ✂ | Shop Slot | 256×256 | `A rounded square market crate slot frame, dark wood with small nails in the corners, empty center, UI element, transparent background, PNG.` |
| 15 | `panel.png` ✂ | Panel | 512×512 | `A rounded rectangle UI panel, cream parchment fill with dark brown border, simple, no decorations in center, transparent background, PNG.` |
| 16 | `button.png` ✂ | Button | 512×192 | `A glossy rounded pill-shaped game button, white/light grey so it can be tinted, thick dark outline, subtle bottom shadow, no text, transparent background, PNG.` |

> Nút nên để **màu trắng/xám nhạt** – code sẽ tô màu (cam = Kết thúc lượt, xanh = Đổi shop, đỏ = Bán).

---

## D. Icon (6 hình) – ưu tiên THẤP

- Thư mục: `Assets/_Game/Art/UI/Icons/` · **128×128** · nền trong suốt · Gán vào UiSkin.
- Icon Công/Máu được vẽ làm nền cho con số trên quân, nên **phần giữa phải đủ trống/tối giản** để chữ trắng đọc được.

| # | File | Ô trong UiSkin | Prompt |
|---|------|----------------|--------|
| 17 | `icon_gold.png` | Icon Gold | `A shiny gold coin icon, front view, transparent background, PNG, 128x128.` |
| 18 | `icon_heart.png` | Icon Heart | `A red heart icon representing player lives, transparent background, PNG, 128x128.` |
| 19 | `icon_trophy.png` | Icon Trophy | `A golden trophy cup icon, transparent background, PNG, 128x128.` |
| 20 | `icon_attack.png` | Icon Attack | `A simple orange-brown fist / paw icon on a round badge, plain flat center, transparent background, PNG, 128x128.` |
| 21 | `icon_health.png` | Icon Health | `A simple red heart-shaped badge with a plain flat center, transparent background, PNG, 128x128.` |
| 22 | `icon_timer.png` | Icon Timer | `A small hourglass icon, transparent background, PNG, 128x128.` |

---

## Thứ tự gen gợi ý
1. Nhân vật (A) – thấy khác biệt ngay.
2. Nền battle + prep (B).
3. Nút + khung (C).
4. Icon (D).

Khi thêm đơn vị mới: gen thêm 1 hình theo mẫu ở mục A và thêm dòng vào bảng này.
