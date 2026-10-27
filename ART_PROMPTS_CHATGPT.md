# Prompt tạo art bằng ChatGPT — 25 quân + 4 đồ ăn

Mỗi khối `text` bên dưới là **một prompt hoàn chỉnh**: copy nguyên khối, dán vào ChatGPT, nhận 1 ảnh. Không cần ghép prefix/suffix như `ART_ORDER.md`.

## Cách làm (đọc 1 lần)

1. **Mở 1 cuộc chat mới** dành riêng cho bộ art này và làm hết trong cùng chat đó, để style giữ đồng bộ.
2. **Tin nhắn đầu tiên:** đính kèm 3 ảnh mẫu `Assets/_Game/Art/Units/otter.png`, `turtle.png`, `ant.png`, rồi dán khối **"Thiết lập style"** ngay dưới. Đợi ChatGPT trả lời "OK", chưa tạo ảnh.
3. **Mỗi tin tiếp theo = 1 prompt** (1 quân). Đừng gộp nhiều quân vào một  tin, vì ChatGPT sẽ vẽ chung một ảnh.
4. **Kiểm tra ảnh** theo danh sách ở cuối file. Ảnh chưa đạt thì dùng **prompt sửa** ở mục cuối, đừng tạo lại từ đầu.
5. **Tải ảnh về, đặt đúng tên file** (cột "File"), thả vào:
   - Quân: `Assets/_Game/Art/Units/`
   - Đồ ăn: `Assets/_Game/Art/UI/`

   Unity tự chuyển sang Sprite và gán vào `Unit_*.asset` / `UiSkin` theo tên file. Ảnh 1024×1024 của ChatGPT dùng thẳng được, không cần thu nhỏ.

**Thứ tự nên làm:** tier 1–2 trước (xuất hiện nhiều nhất trong shop), sau đó tier 3–4, rồi tier 5–6, cuối cùng là token và đồ ăn.

---

## Thiết lập style (tin nhắn đầu tiên, kèm 3 ảnh mẫu)

```text
I'm making sprites for a cute 2D mobile auto-battler game with a Vietnamese folklore theme. The 3 attached images are existing sprites from the game. Every image I ask for next must match them EXACTLY in style:

STYLE
- Cute flat 2D cartoon sticker style, like a casual mobile game.
- Thick, smooth dark chocolate-brown outline (about 6–8 px at 1024 px), same weight on every part.
- Soft cel shading: one flat base color + one darker shade + one small light highlight. No gradients, no painterly texture, no realistic fur or scales.
- Bright, saturated, warm colors. Big expressive glossy eyes with a white catchlight. Friendly, slightly chibi proportions (head about 35–40% of body height).
- Simple chunky shapes. No tiny details that disappear when the sprite is shown at 120 px.

COMPOSITION (always)
- Exactly ONE character, full body, nothing cut off (ears, horns, tail, wings, feet all inside).
- Side / three-quarter side view, the character FACES RIGHT: head on the right side of the image, looking right.
- Centered in a square 1024x1024 image with about 8% empty margin on every side.
- TRANSPARENT background (real alpha PNG). No ground, no cast shadow, no scenery, no frame, no glow or particles around the character.
- No text, no letters, no numbers, no watermark, no signature.

ZODIAC CHARACTERS
When I say "ZODIAC", the animal wears the same family accessory: a small red Vietnamese checked scarf (khăn rằn pattern, red and dark red squares) tied around the neck, with a small round brass bell. Keep the accessory simple and clearly visible.

Reply "OK" and wait. I will send one character per message.
```

---

## Tier 1

### `toad.png` — Cóc (T1 · khi bị hạ triệu hồi Cóc con)
```text
Create sprite: toad.png
A squat, chubby olive-green toad sitting firmly on its back legs, chest puffed out like a proud, stubborn little guardian. Rounded bumpy warts drawn as simple lighter-green circles, a pale yellow-cream belly, big golden eyes with black horizontal pupils, and a wide confident closed-mouth smile. Front feet planted, toes spread.
Match the attached reference style exactly. Faces RIGHT. Full body, centered, 8% margin, 1024x1024, transparent background, no ground, no shadow, no text.
```

### `duck.png` — Vịt (T1 · khi bán +vàng)
```text
Create sprite: duck.png
A cheerful round white duck standing on orange webbed feet, one wing raised in a friendly wave. Sunny yellow-orange bill, rosy cheek blush, and a tiny brown cloth coin pouch hanging from a string around its neck (no visible coins, no symbols on the pouch). Soft cream-grey shading on the white feathers so the body still reads clearly against a white UI card.
Match the attached reference style exactly. Faces RIGHT. Full body, centered, 8% margin, 1024x1024, transparent background, no ground, no shadow, no text.
```

### `rat.png` — Chuột (Tý) (T1 · ZODIAC · khi mua buff đồng đội)
```text
Create sprite: rat.png
ZODIAC. A lively little charcoal-grey rat standing upright on its hind legs, big round pink-lined ears, a long curled pink tail, a pink nose and bright clever eyes. It holds a small round green rice cake wrapped in a leaf (bánh chưng style, tied with string) in both front paws, offering it forward like a gift. Wears the red checked zodiac scarf and brass bell.
Match the attached reference style exactly. Faces RIGHT. Full body, centered, 8% margin, 1024x1024, transparent background, no ground, no shadow, no text.
```

## Tier 2

### `carp.png` — Cá chép (T2 · cuối lượt tự lớn)
```text
Create sprite: carp.png
A plump orange-gold koi carp leaping upward in a gentle S-curve, as if jumping toward the Dragon Gate (Vietnamese "cá chép vượt vũ môn" legend). Large simple scales drawn as broad rounded rows, flowing red-orange fins and a fan-shaped tail, two short whiskers, a determined smile. A few small water droplets may stay touching the body but nothing floating away from it.
Match the attached reference style exactly. Faces RIGHT (head at upper right). Full body, centered, 8% margin, 1024x1024, transparent background, no water surface, no shadow, no text.
```

### `rooster.png` — Gà (Dậu) (T2 · ZODIAC · đầu lượt +vàng)
```text
Create sprite: rooster.png
ZODIAC. A proud Vietnamese village rooster standing tall, chest out, beak open mid-crow as if greeting the sunrise. Big red comb and wattles, glossy orange-red neck feathers, dark green-black curved tail feathers in a compact fan, strong yellow legs. Wears the red checked zodiac scarf and brass bell.
Match the attached reference style exactly. Faces RIGHT. Full body including the whole tail, centered, 8% margin, 1024x1024, transparent background, no ground, no shadow, no text.
```

### `cat.png` — Mèo (Mão) (T2 · ZODIAC · bị thương thì tăng công)
```text
Create sprite: cat.png
ZODIAC (Vietnam uses the Cat instead of the Rabbit). A feisty orange tabby cat in a ready-to-fight stance: back slightly arched, tail up and puffed, one front paw raised with tiny claws out, ears forward, determined grin. Simple dark-orange stripes, cream muzzle and chest, round cheeks. Wears the red checked zodiac scarf and brass bell.
Match the attached reference style exactly. Faces RIGHT. Full body, centered, 8% margin, 1024x1024, transparent background, no ground, no shadow, no text.
```

## Tier 3

### `crane.png` — Hạc (T3 · đầu trận buff con phía trước)
```text
Create sprite: crane.png
An elegant red-crowned crane (a classic Vietnamese temple motif) standing on one long leg, the other leg tucked. Pure white body, black neck and black wing tips, a bright red cap on the head, long pointed yellow-grey beak. One wing extended forward and to the right in a graceful blessing gesture. Neck curved compactly so the whole bird fits in a square frame.
Match the attached reference style exactly. Faces RIGHT. Full body including feet and beak, centered, 8% margin, 1024x1024, transparent background, no ground, no shadow, no text.
```

### `dog.png` — Chó (Tuất) (T3 · ZODIAC · đầu trận +máu cho con giáp)
```text
Create sprite: dog.png
ZODIAC. A loyal golden-brown Vietnamese village dog (Phú Quốc ridgeback style, short coat) standing alert like a guardian, chest out, head high, one ear up and one ear folded, tail curled up and wagging. Cream chest and muzzle, a brave friendly expression. Wears the red checked zodiac scarf and brass bell.
Match the attached reference style exactly. Faces RIGHT. Full body, centered, 8% margin, 1024x1024, transparent background, no ground, no shadow, no text.
```

### `goat.png` — Dê (Mùi) (T3 · ZODIAC · cuối lượt +máu đồng đội)
```text
Create sprite: goat.png
ZODIAC. A gentle cream-white mountain goat with small curved grey horns, a rounded little beard and calm half-closed happy eyes, chewing a sprig of green herbs held in its mouth. Sturdy hooves, short fluffy tail. Wears the red checked zodiac scarf and brass bell.
Match the attached reference style exactly. Faces RIGHT. Full body, centered, 8% margin, 1024x1024, transparent background, no ground, no shadow, no text.
```

### `monkey.png` — Khỉ (Thân) (T3 · ZODIAC · cuối lượt buff con đầu hàng)
```text
Create sprite: monkey.png
ZODIAC. A playful warm-brown monkey with a peach-colored face, big round ears and a long curled tail, standing on its hind legs and holding up a round pink peach with a green leaf in one hand as if handing it forward. Cheeky toothy grin. Wears the red checked zodiac scarf and brass bell.
Match the attached reference style exactly. Faces RIGHT. Full body including the whole tail, centered, 8% margin, 1024x1024, transparent background, no ground, no shadow, no text.
```

## Tier 4

### `bear.png` — Gấu (T4 · khi bị hạ buff 2 con phía sau)
```text
Create sprite: bear.png
A big, stout honey-brown Asian black bear standing on all fours, with a cream crescent "V" mark on its chest, broad light-brown muzzle, small round ears and huge rounded paws. Protective, brave but kind expression, like a big brother shielding others. Heavy, solid silhouette that fills the frame more than smaller animals.
Match the attached reference style exactly. Faces RIGHT. Full body, centered, 8% margin, 1024x1024, transparent background, no ground, no shadow, no text.
```

### `snake.png` — Rắn (Tỵ) (T4 · ZODIAC · bị thương thì phản đòn)
```text
Create sprite: snake.png
ZODIAC. An emerald-green snake coiled in a compact spring-like spiral, upper body raised in an S-curve ready to strike, head on the right with a sly confident smirk and a tiny forked red tongue. Pale yellow belly scales drawn as simple wide bands, a few darker green diamond markings on the back. Wears the red checked zodiac scarf (tied just below the head) and brass bell.
Match the attached reference style exactly. Faces RIGHT. Full body, centered, 8% margin, 1024x1024, transparent background, no ground, no shadow, no text.
```

### `horse.png` — Ngựa (Ngọ) (T4 · ZODIAC · đầu trận +công cả đội)
```text
Create sprite: horse.png
ZODIAC. A sturdy chestnut horse rearing slightly with one front leg raised high, like it is rallying its team into battle. Flowing dark-brown mane and tail, white blaze on the face, bright determined eyes, strong compact legs (chibi proportions so it fits a square frame). Wears the red checked zodiac scarf and brass bell.
Match the attached reference style exactly. Faces RIGHT. Full body including all hooves and tail, centered, 8% margin, 1024x1024, transparent background, no ground, no shadow, no text.
```

## Tier 5

### `elephant.png` — Voi (T5 · bị thương buff con phía sau)
```text
Create sprite: elephant.png
A big rounded blue-grey war elephant in the style of Vietnamese Trưng Sisters legends, wearing a simple red cloth saddle blanket with a gold border on its back (no rider). Broad ears, short ivory tusks, trunk raised high and curled in a trumpeting pose, sturdy pillar legs. Calm, strong, protective expression. Large heavy silhouette.
Match the attached reference style exactly. Faces RIGHT. Full body including the whole trunk, centered, 8% margin, 1024x1024, transparent background, no ground, no shadow, no text.
```

### `saola.png` — Sao la (T5 · khi mua +kinh nghiệm đồng đội)
```text
Create sprite: saola.png
A saola, the rare Vietnamese forest antelope: slender warm chestnut-brown body, two long straight parallel dark horns sweeping back, striking white markings on the face (white stripes above the eyes and on the muzzle), pale cream belly. Standing calmly and gracefully, wise gentle eyes. A small green forest leaf tucked behind one ear as an accent.
Match the attached reference style exactly. Faces RIGHT. Full body including the full horns, centered, 8% margin, 1024x1024, transparent background, no ground, no shadow, no text.
```

### `liondance.png` — Lân (T5 · đầu trận gây sát thương 2 địch đầu)
```text
Create sprite: liondance.png
A Vietnamese lion-dance creature (múa lân) as a single cute character: a big round red-and-gold lion head with a single small horn, huge cheerful eyes with long fluffy eyelashes, bushy white-and-gold brows, mouth wide open in a fierce playful roar. The body is a short flowing red-gold cloth costume with fringe trim and four small furry legs. No human dancers visible.
Match the attached reference style exactly. Faces RIGHT. Full body, centered, 8% margin, 1024x1024, transparent background, no ground, no shadow, no text.
```

### `buffalo.png` — Trâu (Sửu) (T5 · ZODIAC · đầu trận +máu bản thân và con sau)
```text
Create sprite: buffalo.png
ZODIAC. A solid, heavy dark slate-grey Vietnamese water buffalo standing firm with planted hooves, wide sweeping crescent horns curving back, calm stubborn eyes, a light-grey muzzle and a small pink nose. Very sturdy, wall-like silhouette. Wears an indigo cloth headband between the horns plus the red checked zodiac scarf and brass bell.
Match the attached reference style exactly. Faces RIGHT. Full body including the full horns, centered, 8% margin, 1024x1024, transparent background, no ground, no shadow, no text.
```

### `tiger.png` — Hổ (Dần) (T5 · ZODIAC · khi bị hạ đánh địch đầu hàng)
```text
Create sprite: tiger.png
ZODIAC. A powerful but friendly orange tiger in a crouched, about-to-pounce pose, front paws forward, tail raised, a confident fierce grin showing two small fangs. Bold simple black stripes, white muzzle and chest, the Vietnamese "vương" (王-like) stripe pattern on the forehead drawn as three simple horizontal stripes. Wears the red checked zodiac scarf and brass bell.
Match the attached reference style exactly. Faces RIGHT. Full body including the tail, centered, 8% margin, 1024x1024, transparent background, no ground, no shadow, no text.
```

## Tier 6 (huyền thoại — chi tiết sang hơn, vẫn giữ outline và màu phẳng)

### `dragon.png` — Rồng (Thìn) (T6 · ZODIAC · đầu trận +/+ cho con giáp)
```text
Create sprite: dragon.png
ZODIAC, legendary. A benevolent Vietnamese Lý-dynasty style dragon: long slim golden body curled into a compact S-shape that fits a square frame, four short legs with small claws, a gentle wise face with flowing whiskers, a small lotus-flame shaped crest on the head, a soft green mane along the spine, and broad rounded golden scales. Holding a small glowing pearl in one front claw. Wears the red checked zodiac scarf and brass bell near the neck.
Match the attached reference style exactly. Faces RIGHT. Entire body and tail inside the frame, centered, 8% margin, 1024x1024, transparent background, no clouds, no glow halo, no shadow, no text.
```

### `phoenix.png` — Phượng hoàng (T6 · khi bị hạ tái sinh thành Phượng non)
```text
Create sprite: phoenix.png
Legendary. A radiant Vietnamese phoenix (phượng hoàng) with crimson-red body and golden-orange wing feathers, wings spread wide and rounded, a lotus-shaped golden crest, and a flowing tail of three long curled feathers with eye-like tips. Feather tips shaped like stylized flames but drawn as solid colored shapes (no real fire, no sparks, no floating embers). Proud, noble expression.
Match the attached reference style exactly. Faces RIGHT. Entire wings and tail inside the frame, centered, 8% margin, 1024x1024, transparent background, no glow halo, no shadow, no text.
```

### `goldenturtle.png` — Kim Quy (T6 · đầu trận +máu 2 đồng đội đầu)
```text
Create sprite: goldenturtle.png
Legendary. Kim Quy, the Golden Turtle God from the Hoàn Kiếm Lake legend: a wise old turtle with golden skin, a long white beard and kind half-closed eyes, a tall rounded jade-green shell decorated with simple gold bronze-drum sun rings (a circle with radiating triangles). Standing on four sturdy legs like a shield, a small sheathed sword with a jade hilt strapped across the shell.
Match the attached reference style exactly. Faces RIGHT. Full body, centered, 8% margin, 1024x1024, transparent background, no water, no shadow, no text.
```

### `lacbird.png` — Chim Lạc (T6 · cuối lượt +/+ cả đội)
```text
Create sprite: lacbird.png
Legendary. A Lạc bird, the sacred bird from Đông Sơn bronze drums: a long slender curved beak, a tall feathered crest, a slim body, wings raised high and swept back, and a long straight tail. Colored like polished bronze and gold with teal-green accents, decorated with simple engraved line patterns from the bronze drums (parallel lines and small circles). Cute big eye, but elegant and ancient.
Match the attached reference style exactly. Faces RIGHT. Entire wings, crest and tail inside the frame, centered, 8% margin, 1024x1024, transparent background, no shadow, no text.
```

### `jaderabbit.png` — Thỏ Ngọc (T6 · khi mua +/+ cả đội)
```text
Create sprite: jaderabbit.png
Legendary. The Jade Rabbit of the Moon (Mid-Autumn legend): a gentle white rabbit with soft mint-green jade accents on the inner ears and paws, long rounded ears, sparkly kind eyes. Standing on its hind legs, pounding a small wooden mortar with a pestle held in both front paws. A tiny crescent-moon jade pendant on a red string around its neck.
Match the attached reference style exactly. Faces RIGHT. Full body including the mortar, centered, 8% margin, 1024x1024, transparent background, no moon behind it, no glow, no shadow, no text.
```

## Token (chỉ xuất hiện trong trận)

### `toad_baby.png` — Cóc con
```text
Create sprite: toad_baby.png
A tiny baby toad, clearly the child of the olive-green toad from earlier in this chat: same olive-green colors and rounded warts, but much rounder and smaller, oversized curious golden eyes, stubby little legs, a small happy open-mouth smile. Sitting pose.
Match the attached reference style exactly. Faces RIGHT. Draw it a bit smaller than usual so it fills about 60% of the frame. Centered, 1024x1024, transparent background, no ground, no shadow, no text.
```

### `phoenix_chick.png` — Phượng non
```text
Create sprite: phoenix_chick.png
A fluffy phoenix chick, clearly the baby of the crimson-and-gold phoenix from earlier in this chat: round fluffy crimson body, tiny stubby golden wings flapping, a small lotus-shaped crest, a short three-feather tail, big sparkly eyes, determined little expression.
Match the attached reference style exactly. Faces RIGHT. Draw it smaller so it fills about 60% of the frame. Centered, 1024x1024, transparent background, no fire, no glow, no shadow, no text.
```

## Đồ ăn (thả vào `Assets/_Game/Art/UI/`)

Đồ ăn không có mặt, không quay phải; vẫn giữ cùng outline và cel shading.

### `food_apple.png` — Táo
```text
Create sprite: food_apple.png
One shiny round red apple, slightly glossy with one broad cream highlight on the upper left, a short brown stem and a single green leaf pointing to the right. No face. Same thick dark chocolate outline and flat cel shading as the character sprites.
Single object, centered, filling about 75% of the frame, 1024x1024, transparent background, no plate, no shadow, no text.
```

### `food_pear.png` — Lê
```text
Create sprite: food_pear.png
One ripe golden-green pear with a rounded bottom, a short brown stem and a single green leaf pointing to the right, a broad soft highlight on the left side and a few tiny brown speckles. No face. Same thick dark chocolate outline and flat cel shading as the character sprites.
Single object, centered, filling about 75% of the frame, 1024x1024, transparent background, no plate, no shadow, no text.
```

### `food_salad.png` — Salad
```text
Create sprite: food_salad.png
One small round cream ceramic bowl seen from a slight side angle so the top is visible, piled with chunky green lettuce leaves, red cherry-tomato halves and orange carrot slices, a thin blue line pattern around the bowl rim like Vietnamese Bát Tràng ceramics. No face. Same thick dark chocolate outline and flat cel shading as the character sprites.
Single object, centered, filling about 75% of the frame, 1024x1024, transparent background, no table, no shadow, no text.
```

### `food_chocolate.png` — Sô-cô-la
```text
Create sprite: food_chocolate.png
One chunky dark-brown chocolate bar with six large rounded squares, half wrapped in cream paper with a red band, the unwrapped end pointing to the right and one corner bitten off. No letters or logo on the wrapper. No face. Same thick dark chocolate outline and flat cel shading as the character sprites (make the outline a slightly darker brown than the chocolate so the shape still reads).
Single object, centered, filling about 75% of the frame, 1024x1024, transparent background, no shadow, no text.
```

---

## Kiểm tra từng ảnh trước khi lưu

- [ ] Nền **trong suốt thật**: mở bằng trình xem ảnh, không thấy nền trắng hoặc ô caro vẽ sẵn.
- [ ] Quân **quay mặt sang phải** (đầu ở nửa bên phải ảnh).
- [ ] Đủ toàn thân, không bị cắt tai, sừng, đuôi, cánh, chân.
- [ ] Không có chữ, số, chữ ký, mặt đất hay bóng đổ.
- [ ] Viền và màu giống otter / turtle / ant khi đặt cạnh nhau.
- [ ] Thu nhỏ còn khoảng 120 px vẫn nhận ra con gì. Quân Con giáp vẫn thấy khăn đỏ và chuông.
- [ ] Đúng tên file (chữ thường, có `_` như `toad_baby.png`).

## Prompt sửa nhanh (gửi ngay sau ảnh lỗi)

| Lỗi | Gửi |
|---|---|
| Nền trắng / caro | `Same image, but make the background fully transparent (real alpha PNG). Remove any white or checkerboard background.` |
| Quay sang trái | `Same character and pose, mirrored horizontally so it faces RIGHT.` |
| Bị cắt mất phần thân | `Same image, zoomed out so the whole body fits with an 8% empty margin on every side.` |
| Lệch style (quá chi tiết, có gradient) | `Redo this to match the attached reference sprites exactly: thicker dark chocolate outline, flat colors with one shade and one highlight, simpler chunky shapes, no gradients or texture.` |
| Có bóng / mặt đất / hào quang | `Same image without any ground, cast shadow, glow, sparkles or background elements. Only the character on a transparent background.` |
| Có chữ trong ảnh | `Same image with all text, letters and symbols removed.` |
| Khăn Con giáp bị mất | `Same character, add the small red Vietnamese checked zodiac scarf with a brass bell around the neck, clearly visible.` |

Nếu ChatGPT nhất định không xuất được nền trong suốt: tải ảnh về rồi xoá nền bằng remove.bg hoặc Photoshop (Remove Background), lưu PNG.
