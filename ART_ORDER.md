# ART ORDER – bộ art prototype đã bàn giao

**Đã hoàn tất bộ art prototype ngày 2026-10-12: 22/22 PNG** — 21 ảnh tạo bằng imagegen tích hợp, panel dựng bằng vector và xuất PNG. Đã gán trực tiếp vào 10 UnitData cùng 12 trường của UiSkin. Mở scene `Assets/_Game/Scenes/Game.unity` và chạy Play để dùng bộ ảnh.

- [x] A — 10 nhân vật, 512×512, quay phải, nền trong suốt.
- [x] B — 2 nền, 1920×1080, không có nhân vật/UI vẽ sẵn.
- [x] C — 4 khung/nút, alpha và Border 9-slice đã cấu hình.
- [x] D — 6 icon, 128×128, nền trong suốt.
- [x] Gán sprite, kiểm tra kích thước/alpha/GUID và chạy kiểm tra import bằng Unity.

File `.meta` đi kèm giữ GUID, cấu hình Sprite và Border. Khi thay ảnh, ghi đè PNG cùng tên và giữ nguyên `.meta` để không mất tham chiếu.

> **Tự động hoá:** chỉ cần **đặt đúng tên file** (cột "File") và thả vào bất kỳ đâu trong `Assets/_Game/Art/`. Unity sẽ tự:
> chuyển sang Sprite, đặt viền 9-slice cho khung/nút/panel, và gán vào `Unit_*.asset` / `UiSkin.asset` (chỉ gán vào ô đang trống).
> Muốn gán đè sau khi đổi tên/thay hình: menu **Game → Gán lại toàn bộ art**. Các bước thủ công bên dưới chỉ cần khi muốn chỉnh tay.

## Quy ước chung

- **Style prefix** – dán vào đầu MỌI prompt để các hình đồng bộ:
  > `Cute flat 2D cartoon game asset in the style of a casual mobile auto-battler, thick dark outline, soft cel shading, bright saturated colors, simple shapes, no text, no watermark.`
- Hình nhân vật / icon / khung: yêu cầu **"transparent background, PNG"**. Bộ bàn giao dùng alpha thật; không có nền trắng hoặc caro vẽ vào ảnh.
- Nhân vật **quay mặt sang PHẢI** (code tự lật cho phe địch).
- Cấu hình đã có trong `.meta`: **Sprite (2D and UI)**, Single, Pivot Center, 100 PPU, Full Rect, Bilinear, Clamp, không mipmap, không nén, Max Size 2048. Unity đọc tự động khi import.
- Khung 9-slice (đánh dấu ✂) đã đặt Border (Left, Bottom, Right, Top): `slot_board` và `slot_shop` = **40/40/40/40 px**; `panel` = **64/64/64/64 px**; `button` = **80/40/80/40 px**. View tự chọn Image.Type.Sliced khi Border khác 0.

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
| 12 | `bg_battle.png` | Battle Background | `Wide 16:9 side-view game battle arena background, grassy field with distant hills and blue sky, flat grassy ground near 55 percent of image height from the top, empty center, no characters, no text, 1920x1080.` |

---

## C. Khung & nút (4 hình) – ưu tiên TRUNG BÌNH

- Thư mục: `Assets/_Game/Art/UI/` · Nền trong suốt · ✂ = cần đặt Border 9-slice.

| # | File | Ô trong UiSkin | Kích thước | Prompt |
|---|------|----------------|-----------|--------|
| 13 | `slot_board.png` ✂ | Board Slot | 256×256 | `A rounded square empty slot frame made of light wood, thick outline, center is a real transparent alpha hole, top-down UI element, transparent background, PNG.` |
| 14 | `slot_shop.png` ✂ | Shop Slot | 256×256 | `A rounded square market crate slot frame, dark wood with small nails in the corners, empty center, UI element, transparent background, PNG.` |
| 15 | `panel.png` ✂ | Panel | 512×512 | `A rounded rectangle UI panel, solid opaque cream parchment fill with dark brown border, simple, no decorations in center, transparent background, PNG.` |
| 16 | `button.png` ✂ | Button | 512×192 | `A glossy rounded pill-shaped game button, white/light grey so it can be tinted, thick dark outline, subtle bottom shadow, no text, transparent background, PNG.` |

> Nút nên để **màu trắng/xám nhạt** – code sẽ tô màu (cam = Kết thúc lượt, xanh dương = Đổi shop, đỏ = Bán).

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

## Thứ tự tạo khi bổ sung art
1. Nhân vật (A) – thấy khác biệt ngay.
2. Nền battle + prep (B).
3. Nút + khung (C).
4. Icon (D).

Khi thêm đơn vị mới: gen thêm 1 hình theo mẫu ở mục A và thêm dòng vào bảng này.

## Kiểm tra bàn giao

Unity 6000.3.21f1 trên bản sao project: **91/91 EditMode test pass** (88 Logic + 3 kiểm tra art/UI), không lỗi compile. Đã kiểm tra 22 sprite tải được, kích thước/alpha, tham chiếu UnitData/UiSkin, Image.Type.Sliced và hướng lật quân. Ảnh xem tổng hợp: `ART_PREVIEW.png`. Chưa thực hiện M8 chơi thử ~10 ván.

## Prompt sản xuất và nguồn panel

21 ảnh dùng từng lần gọi imagegen riêng. Nhân vật/khung/icon dùng `transparent_background=true`; hai nền dùng `false`. PNG được chuẩn hóa kích thước sau khi tạo, giữ alpha và tỷ lệ nhân vật/icon. Panel được dựng từ `Assets/_Game/Art/UI/Sources/panel.svg`, xuất PNG với góc ngoài trong suốt và phần giữa màu kem kín hoàn toàn; các bản panel gen bị lỗi alpha đã loại bỏ.

<details>
<summary>ant.png</summary>

```text
Use case: stylized-concept. Asset type: single transparent sprite for a Unity 2D casual animal auto-battler. Cute flat 2D cartoon game asset, thick dark chocolate outline, soft cel shading, bright saturated colors, simple rounded shapes, no text, no watermark. Subject: A brave little red ant warrior, no weapons or armor, full body, side view facing RIGHT, friendly confident expression. Composition: exactly one character centered in a square 512x512 PNG, entire antennae and legs visible, about 8% clear margin, readable silhouette at 120 pixels, no ground, no cast shadow, genuinely transparent background with alpha; no checkerboard painted into the art. All future animals will use matching outlines and lighting.
```

</details>

<details>
<summary>mosquito.png</summary>

```text
Use case: stylized-concept. Asset type: single transparent sprite for a Unity 2D casual animal auto-battler. Cute flat 2D cartoon game asset, thick dark chocolate outline, soft cel shading, bright saturated colors, simple rounded shapes, no text, no watermark. Subject: A cheeky grey mosquito with a long needle nose, hovering, compact rounded body, small translucent wings, side view facing right. Composition: exactly one full-body animal centered, square 512x512 PNG, entire ears and feet visible, 8% clear margin, clean readable silhouette at 120 pixels. Genuinely transparent background, no ground, no cast shadow, no checkerboard pattern. Use chunky dark brown contours, large expressive eyes, simple 2-tone highlights, avoid thin tiny detail.
```

</details>

<details>
<summary>pig.png</summary>

```text
Use case: stylized-concept. Asset type: single transparent sprite for a Unity 2D casual animal auto-battler. Cute flat 2D cartoon game asset, thick dark chocolate outline, soft cel shading, bright saturated colors, simple rounded shapes, no text, no watermark. Subject: A chubby pink pig with a coin-slot on its back like a piggy bank, cheerful smile, side view facing right. Composition: exactly one full-body animal centered, square 512x512 PNG, entire ears and feet visible, 8% clear margin, clean readable silhouette at 120 pixels. Genuinely transparent background, no ground, no cast shadow, no checkerboard pattern. Use chunky dark brown contours, large expressive eyes, simple 2-tone highlights, avoid thin tiny detail.
```

</details>

<details>
<summary>otter.png</summary>

```text
Use case: stylized-concept. Asset type: single transparent sprite for a Unity 2D casual animal auto-battler. Cute flat 2D cartoon game asset, thick dark chocolate outline, soft cel shading, bright saturated colors, simple rounded shapes, no text, no watermark. Subject: A friendly brown otter holding a small shell, standing, side view facing right. Composition: exactly one full-body animal centered, square 512x512 PNG, entire ears and feet visible, 8% clear margin, clean readable silhouette at 120 pixels. Genuinely transparent background, no ground, no cast shadow, no checkerboard pattern. Use chunky dark brown contours, large expressive eyes, simple 2-tone highlights, avoid thin tiny detail.
```

</details>

<details>
<summary>beaver.png</summary>

```text
Use case: stylized-concept. Asset type: single transparent sprite for a Unity 2D casual animal auto-battler. Cute flat 2D cartoon game asset, thick dark chocolate outline, soft cel shading, bright saturated colors, simple rounded shapes, no text, no watermark. Subject: A hardworking brown beaver with big front teeth and a flat tail, holding a small log, side view facing right. Composition: exactly one full-body animal centered, square 512x512 PNG, entire ears and feet visible, 8% clear margin, clean readable silhouette at 120 pixels. Genuinely transparent background, no ground, no cast shadow, no checkerboard pattern. Use chunky dark brown contours, large expressive eyes, simple 2-tone highlights, avoid thin tiny detail.
```

</details>

<details>
<summary>hedgehog.png</summary>

```text
Use case: stylized-concept. Asset type: single transparent sprite for a Unity 2D casual animal auto-battler. Cute flat 2D cartoon game asset, thick dark chocolate outline, soft cel shading, bright saturated colors, simple rounded shapes, no text, no watermark. Subject: A grumpy but cute brown hedgehog with sharp dark spikes, curled slightly, side view facing right. Composition: exactly one full-body animal centered, square 512x512 PNG, entire appendages visible, 8% clear margin, clean readable silhouette at 120 pixels. Genuinely transparent background, no ground, no cast shadow, no checkerboard pattern. Use chunky dark brown contours, large expressive eyes, simple 2-tone highlights, avoid thin tiny detail.
```

</details>

<details>
<summary>dodo.png</summary>

```text
Use case: stylized-concept. Asset type: single transparent sprite for a Unity 2D casual animal auto-battler. Cute flat 2D cartoon game asset, thick dark chocolate outline, soft cel shading, bright saturated colors, simple rounded shapes, no text, no watermark. Subject: A goofy grey-blue dodo bird with a big pale yellow beak, tiny wings raised in a cheering pose, side view facing right. Composition: exactly one full-body animal centered, square 512x512 PNG, entire appendages visible, 8% clear margin, clean readable silhouette at 120 pixels. Genuinely transparent background, no ground, no cast shadow, no checkerboard pattern. Use chunky dark brown contours, large expressive eyes, simple 2-tone highlights, avoid thin tiny detail.
```

</details>

<details>
<summary>flamingo.png</summary>

```text
Use case: stylized-concept. Asset type: single transparent sprite for a Unity 2D casual animal auto-battler. Cute flat 2D cartoon game asset, thick dark chocolate outline, soft cel shading, bright saturated colors, simple rounded shapes, no text, no watermark. Subject: An elegant pink flamingo standing on one leg, curved neck and black beak tip, side view facing right. Make its body and neck chunky enough to read at small size. Composition: exactly one full-body animal centered, square 512x512 PNG, entire appendages visible, 8% clear margin, clean readable silhouette at 120 pixels. Genuinely transparent background, no ground, no cast shadow, no checkerboard pattern. Use chunky dark brown contours, large expressive eyes, simple 2-tone highlights, avoid thin tiny detail.
```

</details>

<details>
<summary>crocodile.png</summary>

```text
Use case: stylized-concept. Asset type: single transparent sprite for a Unity 2D casual animal auto-battler. Cute flat 2D cartoon game asset, thick dark chocolate outline, soft cel shading, bright saturated colors, simple rounded shapes, no text, no watermark. Subject: A tough green crocodile with a toothy grin, low stance, stout legs and curved tail, side view facing right. Composition: exactly one full-body animal centered, square 512x512 PNG, entire appendages visible, 8% clear margin, clean readable silhouette at 120 pixels. Genuinely transparent background, no ground, no cast shadow, no checkerboard pattern. Use chunky dark brown contours, large expressive eyes, simple 2-tone highlights, avoid thin tiny detail.
```

</details>

<details>
<summary>turtle.png</summary>

```text
Use case: stylized-concept. Asset type: single transparent sprite for a Unity 2D casual animal auto-battler. Cute flat 2D cartoon game asset, thick dark chocolate outline, soft cel shading, bright saturated colors, simple rounded shapes, no text, no watermark. Subject: A calm sturdy green sea turtle with a thick rounded green shell and broad flippers, side view facing right. Composition: exactly one full-body animal centered, square 512x512 PNG, entire appendages visible, 8% clear margin, clean readable silhouette at 120 pixels. Genuinely transparent background, no ground, no cast shadow, no checkerboard pattern. Use chunky dark brown contours, large expressive eyes, simple 2-tone highlights, avoid thin tiny detail.
```

</details>

<details>
<summary>bg_prep.png</summary>

```text
Use case: stylized-concept. Cute flat 2D cartoon game asset in a casual mobile auto-battler, thick dark outline, soft cel shading, bright cheerful colors, simple shapes, no text, no watermark. Wide 16:9 1920x1080 game background of a cozy wooden shop tent on a sunny meadow. Tent posts and crates only near extreme left/right edges. Soft low-contrast scenery. Keep center and lower-middle open for UI. No characters, no text, no coins, no baked UI, no slots. Full-bleed opaque background.
```

</details>

<details>
<summary>bg_battle.png</summary>

```text
Use case: stylized-concept. Cute flat 2D cartoon game asset in a casual mobile auto-battler, thick dark outline, soft cel shading, bright cheerful colors, simple shapes, no text, no watermark. Wide 16:9 1920x1080 side-view battle arena background, grassy field with distant rolling hills and blue sky. The flat grassy ground starts at 55 percent of image height from top and fills bottom; characters will stand near that line. Broad horizontal open play area, no obstacles in the central 90 percent. Soft low-contrast scenery, empty sky for combat banners. No characters, no text, no baked UI. Full-bleed opaque background.
```

</details>

<details>
<summary>slot_board.png</summary>

```text
Use case: stylized-concept. Cute flat 2D cartoon game asset in a casual mobile auto-battler, thick dark outline, soft cel shading, bright cheerful colors, simple shapes, no text, no watermark. One square 256x256 empty light wood UI slot frame, straight-on front view, rounded corners, thick dark brown outline, subtle soft cel shading. Border occupies outer 32 pixels. Completely transparent center as a real alpha hole, completely transparent outside the rounded outline. Symmetric straight horizontal and vertical edges for Unity 9-slice stretching, no perspective, no text, no decorations in center, no cast shadow.
```

</details>

<details>
<summary>slot_shop.png</summary>

```text
Use case: stylized-concept. Cute flat 2D cartoon game asset in a casual mobile auto-battler, thick dark outline, soft cel shading, bright cheerful colors, simple shapes, no text, no watermark. One square 256x256 dark wood market crate UI slot frame, straight-on front view, rounded corners, thick dark brown outline, four tiny nails only in the corners. Border occupies outer 32 pixels. Completely transparent center as a real alpha hole, completely transparent outside the outline. Symmetric straight edges for Unity 9-slice stretching, no perspective, no text, no cast shadow.
```

</details>

<details>
<summary>panel.png</summary>

```text
Panel vector 512x512: outer rounded rectangle (8,8)-(504,504), radius 40, fill #4b2c1b; inset (20,20)-(492,492), radius 28, fill #f3dfb6; center (24,24)-(488,488), radius 24, fill #f8e9c9. Fully opaque center, transparent outside, no text. Render at 4x and downsample to 512x512; Border 64/64/64/64.
```

</details>

<details>
<summary>button.png</summary>

```text
Use case: stylized-concept. Asset type: single transparent sprite for a Unity 2D casual animal auto-battler. Cute flat 2D cartoon game asset, thick dark chocolate outline, soft cel shading, bright saturated colors, simple rounded shapes, no text, no watermark. Asset type: game UI sprite. A single wide 512x192 glossy rounded pill-shaped game button, WHITE / LIGHT NEUTRAL GREY so code can tint it blue, red and orange. Thick neutral charcoal outline, subtle bottom shadow within silhouette, blank large flat center for a runtime text label, no text. Left and right rounded caps each at most 72 pixels wide; top and bottom bevels at most 32 pixels. Straight uniform middle for Unity 9-slice resizing. Truly transparent outside the shape. No colorful accent. No checkerboard painted into image.
```

</details>

<details>
<summary>icon_gold.png</summary>

```text
Use case: stylized-concept. Asset type: single transparent sprite for a Unity 2D casual animal auto-battler. Cute flat 2D cartoon game asset, thick dark chocolate outline, soft cel shading, bright saturated colors, simple rounded shapes, no text, no watermark. Asset type: game UI sprite. A single shiny gold coin icon, front view, bold silhouette, simple embossed small circular center without letters, 128x128 square PNG, 10 percent clear margin, truly transparent background. No checkerboard painted into image.
```

</details>

<details>
<summary>icon_heart.png</summary>

```text
Use case: stylized-concept. Asset type: single transparent sprite for a Unity 2D casual animal auto-battler. Cute flat 2D cartoon game asset, thick dark chocolate outline, soft cel shading, bright saturated colors, simple rounded shapes, no text, no watermark. Asset type: game UI sprite. A single red heart icon representing player lives, simple bold silhouette and one small warm highlight, 128x128 square PNG, 10 percent clear margin, truly transparent background. No checkerboard painted into image.
```

</details>

<details>
<summary>icon_trophy.png</summary>

```text
Use case: stylized-concept. Asset type: single transparent sprite for a Unity 2D casual animal auto-battler. Cute flat 2D cartoon game asset, thick dark chocolate outline, soft cel shading, bright saturated colors, simple rounded shapes, no text, no watermark. Asset type: game UI icon. A single golden trophy cup icon, front view, two handles and sturdy base, bold simple silhouette with no letters or symbols, 128x128 square PNG, 10 percent clear margin. Genuinely transparent background with alpha, no cast shadow, no ground, no checkerboard pattern.
```

</details>

<details>
<summary>icon_attack.png</summary>

```text
Use case: stylized-concept. Asset type: single transparent sprite for a Unity 2D casual animal auto-battler. Cute flat 2D cartoon game asset, thick dark chocolate outline, soft cel shading, bright saturated colors, simple rounded shapes, no text, no watermark. Asset type: game UI icon. A single orange-brown circular attack stat badge with thick dark outline. Tiny simple fist/paw emblem restricted to the upper rim. Center 60 percent is flat dark burnt orange, empty for large WHITE numbers added by game code. No text, no digits, no central fist overlapping the empty center. 128x128 square PNG, 8 percent clear margin. Genuinely transparent background with alpha, no cast shadow, no ground, no checkerboard pattern.
```

</details>

<details>
<summary>icon_health.png</summary>

```text
Use case: stylized-concept. Asset type: single transparent sprite for a Unity 2D casual animal auto-battler. Cute flat 2D cartoon game asset, thick dark chocolate outline, soft cel shading, bright saturated colors, simple rounded shapes, no text, no watermark. Asset type: game UI icon. A single red heart-shaped health stat badge with thick dark outline. Center 60 percent is flat dark red, empty for large WHITE numbers added by game code. Small highlight restricted to upper left rim. No text, no digits, no emblem in center. 128x128 square PNG, 8 percent clear margin. Genuinely transparent background with alpha, no cast shadow, no ground, no checkerboard pattern.
```

</details>

<details>
<summary>icon_timer.png</summary>

```text
Use case: stylized-concept. Asset type: single transparent sprite for a Unity 2D casual animal auto-battler. Cute flat 2D cartoon game asset, thick dark chocolate outline, soft cel shading, bright saturated colors, simple rounded shapes, no text, no watermark. Asset type: game UI icon. A single small hourglass icon, warm wooden frame, pale blue glass, gold sand, bold compact silhouette, 128x128 square PNG, 10 percent clear margin. Genuinely transparent background with alpha, no cast shadow, no ground, no checkerboard pattern.
```

</details>
