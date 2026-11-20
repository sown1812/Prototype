# Prompt pixel art chi tiết cho PixelLab (`create_image_pro`)

Lô thử 8 asset quan trọng nhất, viết theo nguyên tắc art của **TFT / Hearthstone Battlegrounds** và nghề pixel art.
Công cụ: https://www.pixellab.ai/create?tool=create_image_pro (docs: *Create S-XL image (Pro)*)

> Bộ art flat cartoon hiện tại (`ART_ORDER.md`, `ART_PROMPTS_CHATGPT.md`) vẫn giữ. Lưu PNG thử ra ngoài project trước —
> tên file trùng sẽ bị `ArtAutoImporter` gán đè vào `Unit_*.asset` / `UiSkin.asset`.

---

## 1. Học được gì từ TFT (và tại sao prompt phải nói rõ những thứ dưới đây)

| Bài học | Áp vào prompt thế nào |
|---|---|
| Người chơi reroll shop rất nhanh, **phải phân biệt quân trong ~1 giây**, lại còn phải đọc được icon tộc + tên đè lên art | Mỗi prompt bắt buộc tả **silhouette riêng** (dáng tổng thể + 1 phụ kiện nhận diện). Không để 2 quân cùng khối dáng + cùng tông màu |
| Item TFT hiển thị chỉ **12–16 px** nên art phải *phóng đại* mới rõ | Prompt nói rõ "exaggerated, chunky shapes, readable at 120 px", bỏ mọi chi tiết nhỏ hơn 3 px |
| **Mỗi tộc có bảng màu riêng** để nhìn là biết tộc | 12 quân con giáp dùng **khăn rằn đỏ + chuông đồng** giống hệt nhau = dấu hiệu "tộc con giáp" |
| Rarity theo **màu viền**: 1 xám · 2 xanh lá · 3 xanh dương · 4 tím · 5 vàng | Dự án đã có đúng hệ này trong [Ui.cs:45](Assets/_Game/Scripts/View/Ui.cs#L45). Prompt gắn **màu accent = màu tier** vào phụ kiện của quân → nhìn phát biết tier |
| Riot đang phải sửa vì **2-star khó phân biệt** và viền rarity thiếu tương phản | **Không vẽ sao/level vào sprite** — View tự vẽ chip tier và level. Sprite chỉ là con vật |
| Readability trên bàn được tinh chỉnh bằng **lighting + độ bão hoà**, không chỉ bằng hình | Prompt yêu cầu **rim light sáng ở viền trên-trái** để quân tách khỏi nền cỏ xanh và thanh HUD gỗ nâu |

Nguyên tắc pixel art kèm theo (áp cho mọi prompt):
- **Silhouette trước**: nhận ra con gì khi tô đen toàn bộ.
- **3 tông cho mỗi vật liệu** (base + shadow + highlight), tổng **12–24 màu** cho cả sprite. Nhiều hơn là thành ảnh mờ, không phải pixel art.
- **Hue shifting**: vùng tối ngả lạnh (tím/xanh), vùng sáng ngả ấm (vàng/cam). Không lấy một màu rồi chỉ giảm độ sáng.
- **Nguồn sáng cố định trên-trái** cho cả 32 quân, không đổi giữa các con.
- **Một chi tiết chữ ký** mỗi con (bánh chưng, nón, khăn…) — đó là thứ người chơi dùng để gọi tên con đó.

## 2. Sự thật về công cụ (đã tra docs — khác những gì tôi viết lần trước)

- `create_image_pro` cho canvas **16 → 512 px/cạnh**, tối đa ~¼ megapixel; hỗ trợ tỉ lệ 1:1, 5:4, 4:3, 3:2, 16:9, 21:9 (rộng nhất 792×336).
- **Description nhận cả mô tả rất chi tiết** — docs ghi rõ "descriptions can range from simple to highly detailed". Nên lần này prompt dài là đúng cách; lần trước tôi khuyên ngắn là theo tool `pixflux`, không phải bản Pro.
- Có **Style Image** (copy palette/outline/detail/shading) + **tối đa 4 Reference Image** → đây là cách khoá style, mạnh hơn mọi câu chữ.
- Có **Color Palette** (dán hex / Lospec / preset) và **Max Colours** → dùng để ép đúng bảng màu dự án.
- Có **Seed**, **No Background**.
- Lưu ý: dropdown *Outline / Shading / Detail / Camera view / Direction* thuộc tool `pixflux`/`bitforge`. Bản Pro khoá style bằng **Style Image**, nên phải tả outline/shading **bằng chữ trong description** — các prompt dưới đã làm vậy.

**Kích thước nên dùng: `256 × 256` cho quân.** Trong game quân vẽ trong ô `PortraitSize = 150` ([UnitView.cs:38](Assets/_Game/Scripts/View/UnitView.cs#L38)); canvas scaler `ScaleWithScreenSize` nên cỡ thật trên màn là **~150–300 px**. 256 là điểm cân giữa "đủ chỗ cho chi tiết" và "pixel còn sắc". Trong Unity đặt `Filter Mode = Point`, `Compression = None`.
*Pixel-perfect thật sự cần View scale theo số nguyên — việc đó thuộc làn VIEW, ghi `HANDOFF.md` nếu chốt đi pixel art.*

## 3. Bảng màu dự án — dán vào ô Color Palette

Lấy từ [Ui.cs](Assets/_Game/Scripts/View/Ui.cs#L27) để quân không bị "lạc" khỏi UI.

```
#33211F #4F3824 #FCF7E8 #26333B #296E61 #FFD133 #F28C26 #E63340
```

Màu **accent theo tier** (dùng cho phụ kiện của quân, trùng chip tier trong game):

| Tier | Hex | Tông |
|---|---|---|
| 1 | `#667A73` | xám-lục |
| 2 | `#458263` | xanh lá |
| 3 | `#3D75A8` | xanh dương |
| 4 | `#855CAB` | tím |
| 5 | `#BA6338` | cam đồng |
| 6 | `#A67D24` | vàng kim |

**Max Colours: 24** cho quân, **32** cho nền.

## 4. Quy trình khoá style (quan trọng hơn bản thân prompt)

1. Gen `rat.png` trước, gen 4–6 lần, chọn con đẹp nhất. **Lưu seed.**
2. Mọi quân sau: để chính `rat.png` vào **Style Image**, bật copy *color palette + outline + shading + detail*.
3. Quân cùng nhóm (ví dụ 4 con chim) thì thêm con đã xong vào **Reference Image** để tỉ lệ đầu/thân khớp nhau.
4. Không đổi Max Colours / canvas size giữa các con.

---

## 5. Tám prompt chi tiết

### 5.1 `rat.png` — Chuột (Tý) · Tier 1 · **con chuẩn style, gen đầu tiên**

```text
A cute chibi pixel-art mascot rat, side view facing RIGHT, standing upright on its hind legs.

SILHOUETTE: pear-shaped body, head about 40% of total height, two big round ears reading as clear circles above the skull line, a long thin pink tail curling up behind in a single readable S-curve, short stubby arms held forward at chest height. The whole shape must be recognizable as a rat when filled solid black.

PALETTE: charcoal-grey fur base #6B6F78, cool purple-grey shadow #474A5C, warm light-grey highlight #A9ADB5 on the top of the head, shoulder and back. Inner ears, nose, paws and tail in soft pink #E8A0A8 with a darker rose shadow. Exactly three tones per material, 20 colours total, hue-shifted: shadows lean purple, highlights lean warm.

SIGNATURE DETAIL: it holds a small square green rice cake wrapped in a banana leaf and tied with pale string (Vietnamese banh chung), offered forward in both front paws, big enough to read at 120 px.

CLAN MARK: a red-and-dark-red checked Vietnamese scarf (khan ran) tied around the neck with a small round brass bell hanging at the front. Chunky and clearly visible, reused identically on every zodiac unit.

TIER ACCENT: the bell cord is grey-green #667A73.

RENDERING: crisp pixel art, 1 px dark brown outline #33211F all around, flat cel shading in hard-edged clusters, no dithering, no anti-aliasing, no gradients, no blur. Single light source from the upper LEFT, plus a 1 px warm cream rim light along the upper-left contour so the sprite separates from both a green grass background and a dark brown wooden UI bar. Big glossy eyes, one white catchlight pixel cluster each, friendly confident expression.

FRAMING: exactly one character, full body, nothing cropped, centred in a 256x256 canvas with about 8% empty margin on every side. Transparent background.

KEEP SIMPLE: the lower third of the sprite (feet area) stays plain and uncluttered because UI stat badges are drawn over it.
```

**Negative description** (dùng chung cho cả 4 quân):

```text
text, letters, numbers, stars, level badge, watermark, signature, background, ground, floor, cast shadow, frame, border, UI panel, two characters, weapon, armour, blur, anti-aliasing, dithering, smooth gradient, 3d render, photorealistic, cropped limbs, cluttered tiny details
```

### 5.2 `toad.png` — Cóc · Tier 1 · test khối nặng

```text
A cute chibi pixel-art mascot toad, side view facing RIGHT, sitting proudly on its powerful back legs with the chest puffed out.

SILHOUETTE: a wide low triangle — broad heavy base, narrow rounded top. Front feet planted apart with three fat toes each, back legs folded as two clear chunky wedges, no neck. Must read as "squat stubborn guardian" in solid black, clearly different from any four-legged unit.

PALETTE: olive green base #6E8C3F, cool blue-green shadow #3F5A33, warm yellow-green highlight #A8BF5C across the back and brow ridge. Pale cream-yellow belly #E8D9A0. Three tones per material, 18 colours, shadows hue-shifted toward blue, highlights toward yellow.

SIGNATURE DETAIL: bumpy warts drawn as 2x2 px lighter-green clusters scattered sparsely on the back only, never on the face, and a wide closed-mouth smug smile as one clean dark line. Big golden eyes #F2C94C with black horizontal pupils, one white catchlight each.

TIER ACCENT: a small grey-green #667A73 lotus leaf collar resting on its shoulders.

RENDERING: crisp pixel art, 1 px dark brown outline #33211F, flat cel shading in hard clusters, no dithering, no anti-aliasing, no gradient. Light from the upper LEFT, 1 px warm cream rim light on the upper-left contour for separation from green and dark brown backgrounds.

FRAMING: one character, full body, centred in 256x256, 8% margin, transparent background. Lower third plain for UI badges.
```

### 5.3 `tiger.png` — Hổ (Dần) · Tier 5 · test chi tiết, dữ tợn mà vẫn cute

```text
A cute but fierce chibi pixel-art mascot tiger, side view facing RIGHT, crouched low in a pounce stance ready to spring.

SILHOUETTE: a long horizontal body with the shoulders raised higher than the hips, head low and forward, thick tail lifted in a bold hook behind. Four stubby legs, front paws planted wide. Reads as a coiled predator in solid black, instantly different from the dog and the cat units.

PALETTE: saturated orange fur base #E08A2E, deep red-brown shadow #8C4A1E, pale warm highlight #F7C06B along the spine and brow. Cream chest, muzzle and inner ears #F7E3C0. Stripes in near-black brown #3A2318 drawn as 3-4 px thick confident bars — only 6 to 8 stripes in total, spaced wide, never thin hatching. 22 colours, three tones per material, shadows hue-shifted toward red-purple.

SIGNATURE DETAIL: a broad white-cream brow pattern over the eyes giving it a frowning determined look, and two small fangs showing at the corner of a closed mouth. Amber-gold eyes with round pupils and one catchlight, confident rather than angry.

CLAN MARK: the same red-and-dark-red checked Vietnamese scarf (khan ran) with a brass bell around the neck, identical to the other zodiac units.

TIER ACCENT: a copper-orange #BA6338 patterned cloth band on the right foreleg.

RENDERING: crisp pixel art, 1 px dark brown outline #33211F, flat hard-edged cel shading, no dithering, no anti-aliasing, no gradient. Single light from the upper LEFT plus a 1 px warm rim light on the upper-left contour. Exaggerated chunky forms, nothing smaller than 3 px, fully readable at 120 px.

FRAMING: one character, full body including the whole tail, centred in 256x256, 8% margin, transparent background. Lower third plain for UI badges.
```

### 5.4 `dragon.png` — Rồng (Thìn) · Tier 6 · quân "wow", trần của style

```text
A cute chibi pixel-art Vietnamese dragon mascot, side view facing RIGHT, body coiled in a compact upright S-curve so the whole creature fits a square frame.

SILHOUETTE: a long serpentine body folding into two clear loops, big rounded head held high at the upper right, four short clawed legs, a flowing mane and tail fin. The S-shape plus the mane must read as "dragon" in solid black and must be the most eye-catching silhouette of the whole roster.

PALETTE: golden-yellow scales base #E8B23C with jade-green #4E8C5A along the spine ridge, deep bronze-brown shadow #8A5F1E, pale cream-gold highlight #F9DE93 on the chest and the top of each loop. Mane, whiskers and fins in warm red #D0452F with a darker crimson shadow. 24 colours, three tones per material, shadows hue-shifted toward brown-purple, highlights toward cream.

SIGNATURE DETAIL: large simple belly scutes as 4 px horizontal bands on the front of the body, two long curling whiskers from the snout, deer-like antler nubs, and a flowing red mane along the back of the head. Scales suggested with broad rounded rows, never one pixel per scale.

TIER ACCENT: a gold #A67D24 ornamental ring around the base of the neck.

RENDERING: crisp pixel art, 1 px dark brown outline #33211F, flat cel shading in hard clusters, no dithering, no anti-aliasing, no gradient, no glow, no particles, no magic effects. Light from the upper LEFT plus a 1 px warm cream rim light on the upper-left contour. Friendly confident face, big glossy eyes with catchlights — majestic but still cute and chibi, head about 35% of total height.

FRAMING: one character, full body, nothing cropped, centred in 256x256, 8% margin, transparent background. Lower third plain for UI badges.
```

### 5.5 `bg_battle.png` — Nền trận đánh · diện tích hiển thị lớn nhất

Canvas **16:9, to nhất có thể (≈ 680×384)**. **No Background: TẮT.** Max Colours **32**.

```text
A side-view pixel-art game background: a rural northern-Vietnam rice-field arena at mid morning.

LAYOUT (strict): the lower 42% of the image is flat bare packed-dirt ground where units will stand; the horizon line sits at exactly 55% of the image height from the top. The entire central area — both the sky and the ground across the middle 60% of the width — stays empty and low-contrast because characters and UI are drawn on top.

LAYERS back to front: a soft blue morning sky #8FC7E8 fading to pale cream #E8E2C8 at the horizon with two or three simple flat clouds high up near the left and right edges; a band of distant blue-grey limestone karst hills #7A8CA3 reduced in contrast; terraced green rice paddies #6E9C4A in soft horizontal bands; a cluster of tall bamboo #4E7A3A at the far LEFT edge and a small tiled-roof shrine at the far RIGHT edge, both pushed fully into the margins; then the flat dirt ground #B99A68 with a darker earth shadow #8C6E47 and a thin strip of short grass tufts along the horizon line.

RENDERING: crisp pixel art, lineless or very soft outlines only, flat cel shading in broad clusters, warm natural saturated palette, no dithering, no anti-aliasing, no gradient banding, no texture noise. Light from the upper LEFT. Background elements deliberately lower in saturation and contrast than the foreground characters so sprites pop against them.

AVOID: characters, animals, people, UI, HUD, text, watermark, any object in the centre, strong vignette, heavy clutter, busy detail near the ground line.
```

### 5.6 `bg_prep.png` — Nền pha chuẩn bị

Cùng thiết lập. Phải **ấm hơn và tối hơn một chút** so với `bg_battle` để người chơi phân biệt hai pha chỉ bằng màu.

```text
A side-view pixel-art game background: a cosy Vietnamese village market stall in warm late-afternoon light.

LAYOUT (strict): the lower 40% is a flat swept courtyard of pale stone and dirt where shop pedestals will stand; the horizon sits at about 58% of the height. The centre of the image stays open and low-contrast; all scenery is pushed into the left and right thirds.

LAYERS back to front: a warm amber-cream sky #F2D9A8 with soft dusty light; behind, the silhouetted roofs of a village in muted brown-grey #8A7560; at the LEFT, a market stall with a dark red-brown tiled roof #8C4A33, bamboo poles and a hanging bundle of dried herbs; at the RIGHT, two round red paper lanterns #C44536 on a string and a few stacked woven baskets #C9A96B; across the top edge, a thin strip of straw awning in warm tan #D9B577 framing the scene. Foreground ground in warm tan #CBAE82 with a soft earth shadow #9A7E55.

RENDERING: crisp pixel art, lineless or soft outlines, flat cel shading in broad clusters, warm cosy saturated palette, no dithering, no anti-aliasing, no gradient banding. Light from the upper LEFT. Everything softer and lower in contrast than the characters that will stand on top.

AVOID: characters, animals, people, UI, HUD, text, watermark, objects in the centre, clutter, busy detail near the ground line.
```

### 5.7 `slot_shop.png` — Khung ô shop (9-slice)

Canvas **64×64**, **No Background: BẬT**, Max Colours **12**.
`ArtAutoImporter` tính border 9-slice theo **tỉ lệ**, nên 64 px vẫn tự đúng — không phải sửa số.

```text
A pixel-art game UI slot frame: a top-down wooden crate border, empty in the middle.

STRUCTURE (strict): a rounded square border occupying only the outer 10 px of a 64x64 canvas. The entire inner area is FULLY TRANSPARENT — a real alpha hole, not a painted fill — because a character sprite is drawn inside it. The border is uniform in thickness on all four sides so it can be stretched as a 9-slice without distorting.

APPEARANCE: dark brown wooden planks #4F3824 with a deeper shadow #33211F on the inner edge and a warm tan highlight #8A6239 on the top-left edge, a few short wood-grain lines, and one small round iron nail in each of the four corners. Crisp 1 px dark outline on both the outer and the inner edge of the border.

RENDERING: crisp pixel art, flat cel shading in hard clusters, no dithering, no anti-aliasing, no gradient, light from the upper LEFT.

AVOID: text, numbers, items, animals, any decoration in the centre, painted centre fill, drop shadow outside the frame, perspective, isometric tilt.
```

Xong `slot_shop` thì nhân bản prompt cho:
- `slot_board.png` — đổi sang *light honey wood #A87C4F*, bỏ đinh, viền trong sáng hơn.
- `panel.png` — 128×128, nền **kem đặc #FCF7E8**, viền nâu đậm, giữa trống trơn.
- `button.png` — 128×48, dạng viên thuốc, **trắng/xám nhạt** để code tô màu.

### 5.8 `icon_gold.png` — Icon vàng và hai badge chỉ số

Canvas **32×32** (phóng nearest-neighbor ×4 → 128), **No Background: BẬT**, Max Colours **8**.

```text
A pixel-art game UI icon: a single shiny gold coin, front view, filling the frame.

STRUCTURE: one perfect circle centred in a 32x32 canvas with 2 px margin, drawn so the circular edge has clean stair-stepped pixel clusters and no stray pixels.

APPEARANCE: bright gold base #FFD133, deep amber shadow #B8860F along the lower-right rim, pale cream highlight #FFF2B2 as a small crescent on the upper-left, and a slightly raised inner ring suggested by one 2 px darker circle inside the edge. A thin 1 px dark brown outline #33211F all around.

RENDERING: crisp pixel art, flat cel shading, no dithering, no anti-aliasing, no gradient, light from the upper LEFT. Bold and chunky so it still reads at 24 px.

AVOID: text, letters, numbers, currency symbols, stacks of multiple coins, sparkles, glow, drop shadow, background.
```

Hai badge dưới đây là **nền cho con số trắng**, nên phần giữa bắt buộc phẳng:
- `icon_attack.png`: `A pixel-art round orange badge icon #F28C26 with a simple 4-toed paw print silhouette in dark brown at the top, the centre left deliberately flat and empty for a number drawn over it, 1 px dark outline, flat shading, light from upper left, 32x32, transparent background, no text.`
- `icon_health.png`: `A pixel-art round red badge icon #E63340 with a small heart silhouette at the top, the centre left deliberately flat and empty for a number drawn over it, 1 px dark outline, flat shading, light from upper left, 32x32, transparent background, no text.`

---

## 6. Nghiệm thu — làm đúng thứ tự này

**Kiểm tra từng ảnh**
- [ ] Quay sang **PHẢI**, đủ tai/sừng/đuôi/chân, lề ~8%, không bị cắt.
- [ ] Nền trong suốt thật; không bóng đổ, không ô caro vẽ vào ảnh.
- [ ] Không chữ, số, sao, level, watermark, khung viền quanh con vật.
- [ ] Đếm màu ≤ 24; không dither, viền không bị làm mịn (anti-alias).
- [ ] 1/3 dưới của sprite gọn, không chi tiết rối → badge Công/Máu đè lên vẫn đọc được.

**Ba bài test kiểu TFT (quan trọng nhất, đừng bỏ)**
1. **Test squint / 120 px**: thu ảnh về 120 px rồi nhìn — vẫn biết con gì? Không thì **đơn giản hoá** silhouette, đừng thêm chi tiết.
2. **Test tô đen**: fill toàn sprite màu đen. Hai con bất kỳ trong cùng tier không được ra cùng một bóng.
3. **Test đặt lên nền**: dán sprite lên `bg_battle.png` (cỏ xanh) **và** lên dải HUD gỗ nâu. Con nào "chìm" thì tăng rim light trên-trái, đừng đổi màu thân.

**Kiểm tra cả bộ (sau 4 quân đầu)**
- [ ] Cùng một hướng sáng (trên-trái) ở cả 4 con.
- [ ] Outline cùng độ dày 1 px, cùng màu `#33211F`.
- [ ] Tỉ lệ đầu/thân nhất quán (đầu ~35–40% chiều cao).
- [ ] Khăn rằn + chuông của các quân con giáp giống hệt nhau.
- [ ] Màu accent khớp đúng tier trong bảng ở mục 3.

---

## Nguồn tham khảo

- PixelLab: [Create S-XL image (Pro)](https://www.pixellab.ai/docs/tools/create-sl-image-pro) · [Create medium-XL image (pixflux)](https://www.pixellab.ai/docs/tools/create-image-flux) · [Outline options](https://www.pixellab.ai/docs/options/outline) · [Style support (bitforge)](https://www.pixellab.ai/docs/tools/style) · [Getting started](https://www.pixellab.ai/docs/getting-started)
- TFT: [Teamfight Tactics UI Design – Zach Roberson (Behance)](https://www.behance.net/gallery/133371555/Teamfight-Tactics-UI-Design) · [TFT – Follow the Fix (clarity feedback)](https://followthefix.teamfighttactics.leagueoflegends.com/en-us/) · [Riot dev on clarity in League](https://www.sportskeeda.com/esports/riot-dev-talks-clarity-league-legends) · [Champion costs and rarity](https://tft.ninja/guides/game-mechanics/champions/costs-and-rarity) · [TFT:Champion – LoL Wiki](https://wiki.leagueoflegends.com/en-us/TFT:Champion)
- Pixel art: [Character design, silhouette first](https://the-pixel.art/articles/pixel-art-character-design/) · [How to draw a pixel art character](https://spritegen.io/guides/how-to-draw-a-pixel-art-character/) · [Spritesheet tutorial](https://www.spritesheets.ai/blog/pixel-art-spritesheet-tutorial)
