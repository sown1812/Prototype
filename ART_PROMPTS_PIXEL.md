# Order ChatGPT – đồ họa pixel art fantasy (bản TFT)

Thay `Docs/legacy-sap/ART_PROMPTS_CHATGPT.md` (bộ thú/con giáp kiểu cũ). Danh sách tướng, tộc/hệ, trang bị lấy từ `GAME_DESIGN_TFT.md`.
Mỗi khối `text` là **một tin nhắn gửi ChatGPT = một ảnh**. Prompt viết tiếng Anh vì ChatGPT vẽ đúng ý hơn.

## Tổng số ảnh: 210 (134 gốc + 76 bổ sung H–M)

| Nhóm | Nội dung | Số ảnh | Kích thước pixel sau xử lý | Cần trước |
|---|---|---|---|---|
| A | 30 tướng × (dáng đứng + dáng đánh) | 60 | 48 × 48 | A1–A2 trước tuần 8 |
| B | 3 quái PvE × 2 dáng | 6 | 48 × 48 | tuần 9 |
| C | 12 icon tộc/hệ | 12 | 24 × 24 | tuần 8 |
| D | 5 thành phần + 15 đồ ghép | 20 | 32 × 32 | tuần 8 |
| E | Bàn cờ và nền | 4 | xem bảng E | tuần 8 |
| F | Khung UI + icon giao diện | 23 | xem bảng F | tuần 8 |
| G | Hiệu ứng giao tranh | 9 | 16–48 | tuần 9 |
| H | Khung + icon giao diện bổ sung (ô trang bị, huy hiệu tộc/hệ, băng-rôn, HUD, menu, mức AI) | 19 | xem bảng H | tuần 8 |
| I | Ô sáng khi kéo thả + nền menu | 2 | xem bảng I | tuần 8 |
| J | Hiệu ứng kỹ năng bổ sung | 15 | 16–48 | tuần 9 |
| K | Avatar 8 người chơi | 8 | 32 × 32 | tuần 9 |
| L | Icon ứng dụng (+ ảnh bìa nếu làm Google Play) | 2 | 512 × 512 | tuần 11 |
| M | Icon kỹ năng 30 tướng (nếu kịp) | 30 | 24 × 24 | tuần 10 |

**Thứ tự làm:** A1 (8 tướng giá 1) → E (bàn cờ) → I → F (UI) → H → C → D → A2 → A3 → A4 → A5 → G → J → B → K → L → M.

---

## Cách làm (đọc một lần)

1. **Mỗi nhóm một cuộc chat mới.** Tin đầu tiên luôn là khối **Thiết lập style** của nhóm đó. Từ khi đã có ảnh đạt, đính kèm thêm **2–3 ảnh đã duyệt** của nhóm vào tin đầu tiên để ChatGPT bám theo.
2. **Mỗi tin một ảnh.** Không gộp nhiều tướng vào một tin, ChatGPT sẽ vẽ chung một hình.
3. **Dáng đánh làm ngay sau dáng đứng của cùng tướng**, trong cùng chat, đính kèm lại ảnh dáng đứng (xem mẫu ở mục A).
4. **Lưu ảnh gốc đúng tên file** vào `ArtRaw/<thư mục>/` ở gốc repo (vd `ArtRaw/champions/shield_knight.png`). Không thả thẳng vào `Assets/`. Thư mục theo nhóm:

   | Nhóm | Thư mục | Nhóm | Thư mục |
   |---|---|---|---|
   | A tướng | `champions` | E bàn cờ, nền | `board` |
   | B quái | `creeps` | F khung UI, icon giao diện | `ui` |
   | C tộc/hệ | `traits` | G, J hiệu ứng | `fx` |
   | D trang bị | `items` | H khung, icon bổ sung | `ui` |
   | I ô sáng, nền menu | `board` | K avatar | `avatars` |
   | L icon ứng dụng | `store` (xuất ra `Store/`) | M icon kỹ năng | `abilities` |

5. Chạy công cụ xử lý ảnh:
   ```
   python Tools/Art/pixelize.py --preview            # mọi nhóm
   python Tools/Art/pixelize.py champions --preview  # một nhóm
   ```
   Công cụ tự tách nền (cả nền trắng hoặc caro), cắt theo alpha, thu nhỏ về đúng lưới pixel, ép về bảng màu chung Endesga 32. Kết quả nằm ở `Assets/_Game/Art/Pixel/<thư mục>/`. Mở `ArtRaw/_preview.png` (phóng ×4) để soát cả bộ cạnh nhau. Thêm `--outline` nếu viền tướng bị đứt sau khi thu nhỏ, `--no-palette` nếu muốn giữ màu gốc.
6. **Kiểm tra** theo danh sách cuối file. Ảnh chưa đạt thì dùng **prompt sửa**, đừng tạo lại từ đầu.

---

## A. Tướng (60 ảnh)

### Thiết lập style – tướng và quái (tin nhắn đầu tiên)

```text
I'm making sprites for a 2D pixel-art fantasy auto-battler game (like Teamfight Tactics, but pixel art). Every image I ask for next must follow these rules EXACTLY so the whole roster looks like one set.

PIXEL STYLE
- Authentic low-resolution pixel art, as if drawn on a 48x48 pixel grid and then scaled up with nearest-neighbor: every pixel is a crisp, equal-sized square block.
- 16-bit SNES-era fantasy RPG look. Chunky, readable silhouette.
- At most about 16 colors per sprite. 1-pixel dark navy outline around the whole silhouette.
- Simple shading: base color + one shadow tone + one highlight, light from the top-left.
- NO anti-aliasing, NO gradients, NO blur, NO soft glow, NO noise texture, NO dithering.

COMPOSITION (always)
- Exactly ONE character, full body, nothing cut off.
- Three-quarter side view, the character FACES RIGHT and looks right.
- Feet near the bottom of the canvas with a small margin; character centered horizontally.
- Size by cost: cost 1-2 = compact, about 70% of the canvas height; cost 3-4 = about 80%; cost 5 = about 95% and more ornate.
- Square 1024x1024 image, TRANSPARENT background (real alpha). No ground, no shadow, no scenery, no frame, no particles around the character.
- No text, no letters, no numbers, no watermark.

FACTION COLORS (keep them consistent)
- KINGDOM: royal blue + gold + silver steel.
- SYLVAN: leaf green + bark brown + soft yellow glow.
- UNDEAD: bone white + dark purple + ghost green.
- DRAGONKIN: red-orange scales + cream belly + gold.
- BEASTFOLK: warm brown/tan fur + tribal red paint + bone.
- DWARF: steel grey + bronze + leather brown, big braided beards.

Reply "OK" and wait. I will send one character per message.
```

### Mẫu dáng đánh (gửi ngay sau ảnh dáng đứng, đính kèm lại ảnh đó)

```text
Create sprite: <id>_atk.png
The SAME character as the attached image: identical colors, outfit, proportions, outline and pixel size. Now in ATTACK pose: <tư thế ở bảng dưới>.
Still facing RIGHT, same canvas size, feet at the same position. Transparent background, no motion lines, no effects, no text.
```

### A1 – Tướng giá 1 (8 tướng)

#### `shield_knight.png` — Hiệp Sĩ Khiên (giá 1 · Vương Quốc · Hộ Vệ)
```text
Create sprite: shield_knight.png
A stout young knight in blue-and-silver plate armor, open-face helmet with a small blue plume, holding a big round blue shield with a gold rim in front of his body and a short sword low behind it. Steady defensive stance. Cost 1, KINGDOM colors.
```

#### `royal_archer.png` — Cung Thủ Hoàng Gia (giá 1 · Vương Quốc · Xạ Thủ)
```text
Create sprite: royal_archer.png
A slim archer wearing a blue tabard with gold trim over a brown leather vest, a feathered blue cap and a quiver on the back, holding a wooden longbow at rest. Cost 1, KINGDOM colors.
```

#### `sprite.png` — Tinh Linh Rừng (giá 1 · Rừng Thiêng · Trợ Thủ)
```text
Create sprite: sprite.png
A tiny forest fairy floating slightly above the ground, with two leaf-shaped green wings, a dress made of flower petals, rosy cheeks and a dandelion wand. Small and cute. Cost 1, SYLVAN colors.
```

#### `skeleton.png` — Chiến Binh Xương (giá 1 · Tử Linh · Đấu Sĩ)
```text
Create sprite: skeleton.png
A grinning skeleton warrior with a rusty half-helmet, a cracked round wooden shield and a chipped hand axe, small glowing purple lights in the eye sockets. Hunched, ready to fight. Cost 1, UNDEAD colors.
```

#### `whelp.png` — Rồng Con (giá 1 · Long Tộc · Pháp Sư)
```text
Create sprite: whelp.png
A small round baby dragon standing on two stubby legs, orange scales, cream belly, tiny wings, two little horns, puffing a small grey smoke ring from its nose. Cute and chubby. Cost 1, DRAGONKIN colors.
```

#### `panther.png` — Báo Đen (giá 1 · Thú Nhân · Sát Thủ)
```text
Create sprite: panther.png
A sleek black panther-folk hunter standing on two legs in a low crouch, red tribal face paint, bone necklace, short leather kilt and steel claws on both wrists. Cost 1, BEASTFOLK colors (black fur instead of brown).
```

#### `dwarf_guard.png` — Vệ Binh Lùn (giá 1 · Người Lùn · Hộ Vệ)
```text
Create sprite: dwarf_guard.png
A short, very wide dwarf with a braided red beard, a round iron helmet, a big square iron shield with bronze rivets and a war hammer. Planted stance. Cost 1, DWARF colors.
```

#### `saboteur.png` — Thợ Mìn Lùn (giá 1 · Người Lùn · Sát Thủ)
```text
Create sprite: saboteur.png
A sneaky dwarf with brass goggles pushed up on his forehead, a short black beard, a leather apron full of pouches, holding a round black bomb with a lit fuse. Mischievous grin. Cost 1, DWARF colors.
```

### A2 – Tướng giá 2 (7 tướng)

#### `court_mage.png` — Pháp Sư Cung Đình (giá 2 · Vương Quốc · Pháp Sư)
```text
Create sprite: court_mage.png
An elderly court mage in deep blue robes embroidered with small gold stars, a tall pointed hat, a long white beard, holding a wooden staff topped with a glowing blue crystal. Cost 2, KINGDOM colors.
```

#### `elf_ranger.png` — Du Hiệp Tiên (giá 2 · Rừng Thiêng · Xạ Thủ)
```text
Create sprite: elf_ranger.png
A long-eared elf ranger with a green hooded cloak, leaf-patterned leather armor, soft boots and an elegant curved wooden bow. Calm, alert posture. Cost 2, SYLVAN colors.
```

#### `treant.png` — Người Cây (giá 2 · Rừng Thiêng · Đấu Sĩ)
```text
Create sprite: treant.png
A chunky walking tree creature: thick bark body, mossy shoulders, a small leafy crown, two glowing amber eyes, heavy branch arms with knotty fists and short root legs. Cost 2, SYLVAN colors.
```

#### `bone_archer.png` — Cung Thủ Xương (giá 2 · Tử Linh · Xạ Thủ)
```text
Create sprite: bone_archer.png
A skeleton archer wearing a tattered dark purple hood, a quiver of bone-white arrows, holding a bow made of curved ribs tied with string. Glowing ghost-green eyes. Cost 2, UNDEAD colors.
```

#### `drake_knight.png` — Kỵ Sĩ Rồng (giá 2 · Long Tộc · Hộ Vệ)
```text
Create sprite: drake_knight.png
A dragonkin warrior in red scale armor with a horned helmet, a scaly tail behind, holding a kite shield shaped like a dragon head and a short spear. Cost 2, DRAGONKIN colors.
```

#### `werewolf.png` — Người Sói (giá 2 · Thú Nhân · Đấu Sĩ)
```text
Create sprite: werewolf.png
A hulking grey werewolf standing on two legs, torn brown trousers, leather wrist wraps, bushy tail, snarling with sharp claws spread. Cost 2, BEASTFOLK colors (grey fur).
```

#### `rune_priest.png` — Thầy Rune (giá 2 · Người Lùn · Trợ Thủ)
```text
Create sprite: rune_priest.png
A dwarf priest in grey robes with a long white braided beard, a belt of small bronze rune stones, holding up a stone tablet with a glowing cyan rune. Cost 2, DWARF colors.
```

### A3 – Tướng giá 3 (6 tướng)

#### `gladiator.png` — Đấu Sĩ Giác Đấu (giá 3 · Vương Quốc · Đấu Sĩ)
```text
Create sprite: gladiator.png
A muscular arena fighter with a bronze crested helmet, a blue sash across the chest, one big shoulder pauldron, holding a heavy spiked mace and a small round buckler. Cost 3, KINGDOM colors.
```

#### `night_blade.png` — Kiếm Khách Ánh Trăng (giá 3 · Rừng Thiêng · Sát Thủ)
```text
Create sprite: night_blade.png
An agile elf assassin in dark green and silver clothing, a half mask over the lower face, long ears, holding two crescent-moon-shaped silver daggers in a low ready crouch. Cost 3, SYLVAN colors (darker green).
```

#### `vampire.png` — Ma Cà Rồng (giá 3 · Tử Linh · Sát Thủ)
```text
Create sprite: vampire.png
A pale noble vampire in a black-and-crimson cape with a tall collar, slicked-back dark hair, red eyes, long clawed fingers held ready. Elegant and menacing. Cost 3, UNDEAD colors (crimson accents).
```

#### `dragonborn.png` — Chiến Binh Long Tộc (giá 3 · Long Tộc · Đấu Sĩ)
```text
Create sprite: dragonborn.png
A muscular humanoid dragon warrior with red scales, swept-back horns, bare arms with gold bracers, fists wrapped in cloth, a short tail, fighting stance. Cost 3, DRAGONKIN colors.
```

#### `fox_archer.png` — Cung Thủ Cáo (giá 3 · Thú Nhân · Xạ Thủ)
```text
Create sprite: fox_archer.png
A nimble orange fox-folk archer standing on two legs, green scarf, leather vest, short recurve bow, big fluffy white-tipped tail. Cost 3, BEASTFOLK colors.
```

#### `shaman.png` — Pháp Sư Thú Tộc (giá 3 · Thú Nhân · Trợ Thủ)
```text
Create sprite: shaman.png
An old owl-headed shaman with a feathered brown cloak, a carved totem staff hung with bone charms, and a small glowing blue spirit wisp floating beside the staff. Cost 3, BEASTFOLK colors.
```

### A4 – Tướng giá 4 (5 tướng)

#### `high_priestess.png` — Thánh Nữ (giá 4 · Vương Quốc · Trợ Thủ)
```text
Create sprite: high_priestess.png
A serene high priestess in white and gold robes with a royal blue cape, a golden circlet, holding a holy book in one hand and a sun-shaped golden staff in the other. Cost 4, KINGDOM colors.
```

#### `death_knight.png` — Kỵ Sĩ Tử Thần (giá 4 · Tử Linh · Hộ Vệ)
```text
Create sprite: death_knight.png
A towering knight in black spiked plate armor with glowing purple runes, a horned helmet with ghost-green glowing eyes, a tattered dark cape, holding a huge dark greatsword planted point-down in front. Cost 4, UNDEAD colors.
```

#### `lich.png` — Vua Tử Linh (giá 4 · Tử Linh · Pháp Sư)
```text
Create sprite: lich.png
A floating skeletal sorcerer in ragged dark purple robes and a bone crown, ghost-green flames in the eye sockets, holding a staff topped with a small skull. No legs: the robe ends in wispy tatters. Cost 4, UNDEAD colors.
```

#### `shadow_drake.png` — Rồng Bóng Đêm (giá 4 · Long Tộc · Sát Thủ)
```text
Create sprite: shadow_drake.png
A sleek dark purple-black dragon standing on two legs in a low stalking pose, blade-like folded wings, glowing magenta eyes, long whip tail. Cost 4, DRAGONKIN family but dark shadow palette with magenta accents.
```

#### `runesmith.png` — Thợ Rèn Rune (giá 4 · Người Lùn · Pháp Sư)
```text
Create sprite: runesmith.png
A burly dwarf blacksmith with a soot-stained leather apron, rolled-up sleeves, a thick brown beard, carrying a huge forge hammer engraved with glowing orange runes. Cost 4, DWARF colors.
```

### A5 – Tướng giá 5 (4 tướng)

#### `archdruid.png` — Đại Tư Tế Rừng (giá 5 · Rừng Thiêng · Pháp Sư)
```text
Create sprite: archdruid.png
A tall ancient druid wearing a wooden mask with large antlers, a robe of moss and bark, glowing green eyes behind the mask, holding a gnarled staff with a glowing green seed at the top, small vines curling around the arms. Cost 5, SYLVAN colors, ornate.
```

#### `elder_dragon.png` — Rồng Cổ Đại (giá 5 · Long Tộc · Trợ Thủ)
```text
Create sprite: elder_dragon.png
A majestic ancient golden dragon sitting upright, long whiskers, a jade-green mane, wise calm eyes, holding a glowing white pearl in one front claw, wings folded. The largest sprite in the set, fills the canvas. Cost 5, DRAGONKIN colors with gold and jade.
```

#### `lion_king.png` — Vua Sư Tử (giá 5 · Thú Nhân · Hộ Vệ)
```text
Create sprite: lion_king.png
A regal lion-folk king with a huge golden mane, bronze armor, a red royal cape, holding a tall bronze tower shield and a spear. Proud, imposing stance. Cost 5, BEASTFOLK colors, ornate.
```

#### `gunner.png` — Pháo Thủ (giá 5 · Người Lùn · Xạ Thủ)
```text
Create sprite: gunner.png
A dwarf in bronze armor with goggles and a magnificent grey braided beard, standing behind a big brass hand-cannon mounted on a small two-wheeled carriage, one hand on the cannon. Cost 5, DWARF colors, ornate.
```

### Dáng đánh cho 30 tướng (dùng mẫu ở đầu mục A)

| File | Tư thế đánh (dán vào `<...>`) |
|---|---|
| `shield_knight_atk.png` | bashing forward with the shield, body leaning right |
| `royal_archer_atk.png` | bow fully drawn, arrow nocked and pointing right |
| `sprite_atk.png` | wand pointed right, wings spread wide |
| `skeleton_atk.png` | axe raised high mid-swing |
| `whelp_atk.png` | mouth open breathing a small fireball to the right |
| `panther_atk.png` | lunging forward with both claws extended |
| `dwarf_guard_atk.png` | hammer swung down over the shield |
| `saboteur_atk.png` | arm stretched forward, throwing the bomb |
| `court_mage_atk.png` | staff thrust forward, crystal flaring brighter |
| `elf_ranger_atk.png` | bow fully drawn, arrow pointing right |
| `treant_atk.png` | one huge branch fist punching forward |
| `bone_archer_atk.png` | rib bow fully drawn, bone arrow pointing right |
| `drake_knight_atk.png` | charging forward with the dragon shield |
| `werewolf_atk.png` | both claws swiping forward, mouth open |
| `rune_priest_atk.png` | tablet raised high, rune glowing brighter |
| `gladiator_atk.png` | mace raised overhead mid-swing |
| `night_blade_atk.png` | lunging forward, both daggers slashing |
| `vampire_atk.png` | claw swipe lunge, cape flaring behind |
| `dragonborn_atk.png` | flaming fist punch forward |
| `fox_archer_atk.png` | bow fully drawn, tail raised |
| `shaman_atk.png` | totem staff raised, spirit wisp growing |
| `high_priestess_atk.png` | sun staff raised, book open |
| `death_knight_atk.png` | greatsword raised for a downward cleave |
| `lich_atk.png` | bony hand thrust forward casting green magic |
| `shadow_drake_atk.png` | pouncing forward, claws extended, wings half open |
| `runesmith_atk.png` | hammer slammed down, runes flaring |
| `archdruid_atk.png` | staff raised high, vines swirling around |
| `elder_dragon_atk.png` | wings spread, pearl raised and glowing |
| `lion_king_atk.png` | roaring, shield pushed forward |
| `gunner_atk.png` | cannon firing with a small muzzle flash |

---

## B. Quái PvE (6 ảnh) – cùng chat/style với nhóm A

```text
Create sprite: slime.png
A round green slime blob with a glossy highlight, two simple dot eyes and a small smile. Neutral monster, no faction colors. Compact, about 55% of the canvas height.
```
```text
Create sprite: dire_wolf.png
A lean grey wild wolf on four legs, ragged fur, yellow eyes, growling. Neutral monster. About 65% of the canvas height.
```
```text
Create sprite: stone_golem.png
A bulky golem made of grey boulders with green moss patches and glowing blue cracks for eyes, heavy stone fists. Neutral boss monster, about 95% of the canvas height.
```
Dáng đánh: `slime_atk.png` – squashed flat then leaping forward · `dire_wolf_atk.png` – mid-pounce, jaws open · `stone_golem_atk.png` – both fists raised for a smash.

---

## C. Icon tộc/hệ (12 ảnh)

### Thiết lập style – icon (tin nhắn đầu tiên của chat icon, dùng chung cho nhóm C, D, F)
```text
I'm making icons for a 2D pixel-art fantasy auto-battler game. Every icon I ask for next must follow these rules EXACTLY:
- Authentic low-resolution pixel art, as if drawn on a 32x32 pixel grid and scaled up with nearest-neighbor: crisp square pixels, NO anti-aliasing, NO gradients, NO blur, NO glow.
- One single object, centered, filling about 85% of the canvas, bold readable silhouette, 1-pixel dark navy outline.
- At most about 10 colors, simple 2-tone shading, light from the top-left.
- Square 1024x1024, TRANSPARENT background. No frame, no circle badge, no text, no numbers, no watermark.
Reply "OK" and wait. One icon per message.
```

Mẫu tin: `Create icon: <file> — <mô tả>`

| File | Mô tả (EN) |
|---|---|
| `trait_kingdom.png` | a small gold crown on a royal blue shield |
| `trait_sylvan.png` | a single bright green leaf with a glowing yellow vein |
| `trait_undead.png` | a bone-white skull with ghost-green eyes |
| `trait_dragonkin.png` | a red dragon head in profile with a gold horn |
| `trait_beastfolk.png` | a brown animal paw print with red tribal stripes |
| `trait_dwarf.png` | a bronze anvil with a small steel hammer on top |
| `trait_guardian.png` | a heavy steel tower shield |
| `trait_brawler.png` | a clenched fist wrapped in cloth |
| `trait_ranger.png` | a drawn bow with an arrow pointing up-right |
| `trait_mage.png` | a staff topped with a glowing blue star |
| `trait_assassin.png` | a curved dark dagger with a purple gleam |
| `trait_mystic.png` | a glowing cyan rune circle with an eye in the middle |

Icon tộc/hệ sau xử lý chỉ 24 × 24, nên nếu ảnh quá nhiều chi tiết thì nhắn: `Simplify: fewer details, thicker shapes, it must read at 24x24 pixels.`

---

## D. Trang bị (20 ảnh) – cùng chat icon

| File | Mô tả (EN) |
|---|---|
| `item_sword.png` | a simple iron short sword, blade pointing up-right |
| `item_bow.png` | a small wooden recurve bow with string |
| `item_rod.png` | a short wooden wand with a small purple gem on top |
| `item_flask.png` | a round glass flask with glowing blue liquid and a cork |
| `item_vest.png` | a grey chainmail vest |
| `item_greatblade.png` | a huge two-handed greatsword with a gold crossguard |
| `item_windblade.png` | two crossed thin swords with light green wind streaks |
| `item_spellblade.png` | a sword with a purple glowing blade and rune marks |
| `item_mana_edge.png` | a dagger with a blue crystal blade |
| `item_guardian_sword.png` | a sword crossed in front of a small round shield |
| `item_stormbow.png` | a bow crackling with small yellow lightning bolts |
| `item_arcane_crossbow.png` | a crossbow with a glowing purple bolt loaded |
| `item_swift_charm.png` | a small winged boot charm on a string |
| `item_thorn_mail.png` | a breastplate covered in sharp spikes |
| `item_wizard_hat.png` | a tall purple wizard hat with gold stars |
| `item_scepter.png` | a golden scepter topped with a blue orb |
| `item_flame_cloak.png` | a red cloak with flames along the bottom edge |
| `item_origin_gem.png` | a large faceted cyan gem with a white sparkle |
| `item_amulet.png` | a gold amulet with a green stone on a chain |
| `item_steel_shield.png` | a polished steel kite shield with a bronze border |

---

## E. Bàn cờ và nền (4 ảnh)

### Thiết lập style – cảnh (chat mới)
```text
I'm making environment art for a 2D pixel-art fantasy auto-battler game. Rules for every image:
- Authentic pixel art with crisp square pixels, as if drawn at low resolution and scaled up with nearest-neighbor. NO anti-aliasing, NO gradients, NO blur, NO painterly texture.
- 16-bit SNES-era fantasy style, muted earthy colors so characters stand out on top.
- No characters, no text, no UI, no watermark.
Reply "OK" and wait.
```

| File | Khung ChatGPT | Sau xử lý | Prompt (gửi sau thiết lập) |
|---|---|---|---|
| `hex_tile.png` | 1024 × 1024 | 48 × 56 | `Create tile: hex_tile.png — ONE single pointy-top hexagon floor tile seen from straight above, grey-beige flagstone with a few subtle cracks, a 1-pixel lighter bevel on the top edges and darker on the bottom edges. The hexagon fills the canvas width, transparent background outside the hexagon.` |
| `hex_tile_dark.png` | 1024 × 1024 | 48 × 56 | `Create tile: hex_tile_dark.png — the SAME hexagon tile as the attached image, same shape and size, but darker slate-blue stone (used for the enemy half of the board).` |
| `bench_slot.png` | 1024 × 1024 | 48 × 48 | `Create tile: bench_slot.png — one square wooden floor plank slot seen from above, dark brown wood with iron corner brackets, empty center, transparent background outside the square.` |
| `arena_bg.png` | 1536 × 1024 (ngang) | 960 × 540 | `Create background: arena_bg.png — a wide landscape fantasy battle arena seen from a high three-quarter top-down angle. The whole center (about 60% width, 70% height) is an EMPTY flat dark-grass and packed-earth plaza where the board will be drawn. Around the edges: crumbling stone ruins, a few trees, torches, banners and rocks. Dusk lighting, calm muted colors.` |

---

## F. Khung UI và icon giao diện (23 ảnh) – cùng chat icon

### Khung (3 ảnh, kéo giãn 9-slice)
| File | Sau xử lý | Mô tả (EN) |
|---|---|---|
| `ui_panel.png` | 48 × 48, viền 12 px | a square UI panel: dark slate-blue interior, a 3-pixel gold-and-dark-wood border with small square rivets in the 4 corners, flat interior with no pattern (it will be stretched) |
| `ui_button.png` | 48 × 24, viền 8 px | a horizontal rectangular button: warm wood plank with a 2-pixel gold border, light top edge and dark bottom edge so it looks pressable, flat center |
| `ui_card_frame.png` | 48 × 64, viền 8 px | a vertical card frame for the shop, NEUTRAL GREY metal border 3 pixels thick with small corner gems, transparent center (the frame is tinted by cost in code) |

Mẫu tin: `Create UI element: <file> — <mô tả>. Pixel art, crisp pixels, transparent background outside the shape.`

### Icon giao diện (20 ảnh, 24 × 24)
Mẫu tin: `Create icon: <file> — <mô tả>`

| File | Mô tả (EN) |
|---|---|
| `icon_gold.png` | a shiny gold coin seen slightly from the side |
| `icon_xp.png` | an open blue book with a small star above it |
| `icon_hp.png` | a red heart |
| `icon_reroll.png` | two curved arrows forming a circle, gold |
| `icon_lock.png` | a closed steel padlock |
| `icon_unlock.png` | an open steel padlock |
| `icon_star.png` | a five-pointed gold star |
| `icon_level.png` | an upward arrow on a small blue chevron badge |
| `icon_timer.png` | a small brass hourglass |
| `icon_sell.png` | a gold coin with a small plus sign made of pixels (no letters) |
| `stat_ad.png` | a short sword pointing up |
| `stat_ap.png` | a purple magic star |
| `stat_as.png` | a winged arrow |
| `stat_armor.png` | a small steel chestplate |
| `stat_mr.png` | a blue rune-marked cloak |
| `stat_hp.png` | a green plus cross |
| `stat_mana.png` | a blue water drop |
| `stat_range.png` | a bullseye target |
| `stat_crit.png` | a red exploding star burst |
| `stat_speed.png` | a small leather boot with motion |

---

## G. Hiệu ứng giao tranh (9 ảnh) – chat cảnh

Hiệu ứng vẽ **màu trắng/sáng** để code tô màu theo tộc/kỹ năng (trừ ghi chú khác).
Mẫu tin: `Create effect sprite: <file> — <mô tả>. Pixel art, crisp pixels, transparent background, centered, no text.`

| File | Sau xử lý | Mô tả (EN) |
|---|---|---|
| `fx_arrow.png` | 16 × 8 | a single arrow flying to the right, wooden shaft, steel tip |
| `fx_bolt.png` | 16 × 16 | a round magic orb, white core with a light blue ring |
| `fx_fireball.png` | 24 × 16 | a fireball flying to the right, orange and yellow, short flame tail on the left (keep these colors) |
| `fx_slash.png` | 32 × 32 | a white crescent slash arc |
| `fx_hit.png` | 16 × 16 | a small white impact star burst |
| `fx_heal.png` | 16 × 16 | a white plus cross with tiny sparkles |
| `fx_shield.png` | 48 × 48 | a white circular bubble outline, 2 pixels thick, empty center |
| `fx_stun.png` | 24 × 12 | three small yellow stars in a row (keep yellow) |
| `fx_burn.png` | 16 × 16 | a small white flame |

---

## H. Giao diện bổ sung (19 ảnh) – cùng chat icon

Dùng cho: hàng trang bị và bảng tộc/hệ (C3), băng-rôn Thắng/Thua (C4), HUD vòng đấu, menu, cài đặt, chọn mức AI tướng (C5), lớp phủ debug (C6).

### Khung (3 ảnh) – mẫu tin như khung F
| File | Sau xử lý | Mô tả (EN) |
|---|---|---|
| `ui_item_slot.png` | 32 × 32, viền 6 px | a small square inventory slot: dark recessed stone floor, a 2-pixel bronze border with tiny corner rivets, flat empty center |
| `ui_trait_badge.png` | 32 × 32 | a blank pointy-top hexagon badge in plain light-grey metal with a 2-pixel darker rim and a flat empty center (it is tinted bronze / silver / gold in code, the trait icon is drawn on top) |
| `ui_banner.png` | 96 × 32, viền 16 ngang / 8 dọc | a horizontal cloth ribbon banner with folded swallow-tail ends, plain white cloth with light-grey shading only (it is tinted green / red / grey in code), flat empty center, no text |

### Icon (16 ảnh, 24 × 24) – mẫu tin `Create icon: <file> — <mô tả>`
| File | Mô tả (EN) | Dùng ở |
|---|---|---|
| `icon_pvp.png` | two crossed steel swords | nhãn vòng PvP |
| `icon_pve.png` | a small green slime monster with two dot eyes | nhãn vòng PvE |
| `icon_settings.png` | a steel gear cog | nút cài đặt |
| `icon_sound_on.png` | a small speaker with two sound-wave arcs | âm thanh bật |
| `icon_sound_off.png` | a small speaker with a small red cross mark next to it | âm thanh tắt |
| `icon_speed.png` | two gold right-pointing triangles side by side (fast forward) | tốc độ ×1/×2 |
| `icon_skip.png` | one gold right-pointing triangle followed by a vertical bar (skip to end) | bỏ qua trận |
| `icon_back.png` | a curved arrow pointing left | quay lại |
| `icon_eye.png` | an open eye with a blue iris | xem bàn người khác |
| `icon_crown.png` | a gold crown with three red gems | hạng 1, người thắng |
| `icon_eliminated.png` | a grey cracked skull | người đã bị loại |
| `icon_language.png` | a small blue-and-green globe | đổi ngôn ngữ |
| `ai_rule.png` | a parchment scroll with three short ink lines | AI mức Luật (L0) |
| `ai_utility.png` | a bronze balance scale | AI mức Utility (L1) |
| `ai_rl.png` | a pink brain with small cyan sparkles | AI mức RL (L2) |
| `icon_debug.png` | a magnifying glass with a brass handle | bật lớp phủ debug AI |

---

## I. Ô sáng và nền menu (2 ảnh) – cùng chat cảnh

| File | Khung ChatGPT | Sau xử lý | Prompt (gửi sau thiết lập) |
|---|---|---|---|
| `hex_highlight.png` | 1024 × 1024 | 48 × 56 | `Create tile: hex_highlight.png — ONLY the outline of the SAME pointy-top hexagon as the attached hex_tile: a 2-pixel white border, completely transparent inside and outside. It is tinted green / red in code to show valid and invalid drop cells.` (đính kèm `hex_tile.png` đã duyệt) |
| `menu_bg.png` | 1536 × 1024 (ngang) | 960 × 540 | `Create background: menu_bg.png — a wide landscape fantasy scene at dusk: a castle on a far hill, a winding dirt road, six faction banners on poles along the road (royal blue, leaf green, dark purple, red-orange, warm brown, steel grey), a few hexagonal stone tiles set in the foreground grass. Keep the left 40% of the image calm and low-detail (open sky and grass) because the menu buttons are drawn there. Muted colors.` |

---

## J. Hiệu ứng kỹ năng bổ sung (15 ảnh) – chat cảnh, mẫu tin như G

Vẫn vẽ **trắng/sáng** để code tô màu, trừ dòng ghi "keep colors".

| File | Sau xử lý | Mô tả (EN) | Dùng cho |
|---|---|---|---|
| `fx_bomb.png` | 16 × 16 | a round black bomb with a short lit fuse (keep these colors) | Thợ Mìn Lùn, Pháo Thủ (thay `fx_bolt` tô đen) |
| `fx_explosion.png` | 32 × 32 | a round explosion burst: yellow core, orange flames, dark grey smoke puffs at the edge (keep these colors) | bom, pháo, Pháp Sư Cung Đình nổ vùng |
| `fx_lightning.png` | 32 × 16 | a jagged white lightning bolt going from left to right | Cung Bão nảy đòn, Vua Tử Linh (tô xanh ma) |
| `fx_wave.png` | 32 × 16 | a flat, wide white crescent energy wave moving to the right | Thợ Rèn Rune sóng hàng, Du Hiệp Tiên mũi tên xuyên |
| `fx_ring.png` | 48 × 48 | a flat white shockwave ring seen from a three-quarter top view (a wide ellipse), 2 pixels thick, empty center | Vua Sư Tử gầm, Pháp Sư Thú Tộc, Rồng Cổ Đại |
| `fx_claw.png` | 32 × 32 | three parallel white diagonal claw scratches | Báo Đen, Người Sói, Ma Cà Rồng, Rồng Bóng Đêm |
| `fx_vines.png` | 32 × 32 | thorny green vines coiling up from the ground (keep green) | Đại Tư Tế Rừng trói, Người Cây mọc rễ |
| `fx_rune.png` | 24 × 24 | a white circular rune sigil with simple geometric marks (no letters) | Thầy Rune, Thợ Rèn Rune |
| `fx_poison.png` | 16 × 16 | three small green bubbles rising (keep green) | Cung Thủ Xương |
| `fx_lifesteal.png` | 16 × 16 | a small red blood drop with a white highlight (keep red) | Chiến Binh Xương, Ma Cà Rồng, Kiếm Phép |
| `fx_taunt.png` | 16 × 16 | a red cross-shaped anger vein mark, like in anime (keep red) | Hiệp Sĩ Khiên khiêu khích |
| `fx_slow.png` | 16 × 16 | a small white downward double chevron | làm chậm |
| `fx_sparkle.png` | 16 × 16 | a white four-pointed sparkle star | ghép đồ, lên sao |
| `fx_levelup.png` | 32 × 48 | a vertical beam of white light rising from the ground with a few small sparkles | lên cấp, lên sao |
| `fx_loot_orb.png` | 24 × 24 | a round glowing orb, white with a light-grey inner ring and a small highlight (tinted grey / blue / gold by rarity in code) | quả cầu rơi đồ vòng PvE |

---

## K. Avatar người chơi (8 ảnh, 32 × 32) – chat mới

Dùng ở danh sách 8 người cột phải (C5) và màn kết quả. Bot dùng chung bộ này.

### Thiết lập style – avatar
```text
I'm making player portrait avatars for a 2D pixel-art fantasy auto-battler game. Every image I ask for next must follow these rules EXACTLY:
- Authentic low-resolution pixel art, as if drawn on a 32x32 pixel grid and scaled up with nearest-neighbor: crisp square pixels, NO anti-aliasing, NO gradients, NO blur, NO glow.
- Head-and-shoulders bust, three-quarter view facing RIGHT, centered, filling about 90% of the canvas.
- 1-pixel dark navy outline, at most about 12 colors, simple 2-tone shading, light from the top-left.
- Each avatar has ONE strong dominant color so 8 players are easy to tell apart in a small list.
- Square 1024x1024, TRANSPARENT background. No frame, no circle badge, no text, no watermark.
Reply "OK" and wait. One avatar per message.
```

Mẫu tin: `Create avatar: <file> — <mô tả>`

| File | Mô tả (EN) |
|---|---|
| `avatar_knight.png` | a young human commander in a blue helmet with a gold crest (dominant blue) |
| `avatar_elf.png` | an elf queen with long blond hair, a silver circlet and a green hood (dominant green) |
| `avatar_necro.png` | a hooded necromancer, face in shadow, glowing ghost-green eyes, dark purple hood (dominant purple) |
| `avatar_dragon.png` | a red-scaled dragonkin warlord with swept-back horns (dominant red) |
| `avatar_beast.png` | a tiger-folk chieftain with orange fur and white war paint (dominant orange) |
| `avatar_dwarf.png` | a dwarf king with a long braided white beard and a small iron crown (dominant grey) |
| `avatar_witch.png` | a young witch with a wide pink pointed hat and a cheeky smile (dominant pink) |
| `avatar_captain.png` | a one-eyed mercenary captain with a brown tricorn hat and a gold earring (dominant brown and gold) |

---

## L. Icon ứng dụng (2 ảnh) – chat cảnh

Công cụ xuất vào `Store/` (không vào `Assets/`). `app_icon` cần cho bản APK (C8). `feature_graphic` chỉ cần khi quay lại làm Google Play.

| File | Khung ChatGPT | Sau xử lý | Prompt (gửi sau thiết lập) |
|---|---|---|---|
| `app_icon.png` | 1024 × 1024 | 128 × 128, phóng ×4 = 512 × 512 | `Create app icon: app_icon.png — a square game app icon with a FULL-BLEED opaque background (no transparency, no rounded corners): a knight's helmet with a blue plume and a round gold-rimmed blue shield in front of it, on a dark green background of hexagon floor tiles, warm rim light from the top-left. Big bold shapes that read clearly at 128x128 pixels. No text.` |
| `feature_graphic.png` | 1536 × 1024 (ngang) | 512 × 250, phóng ×2 = 1024 × 500 | `Create banner: feature_graphic.png — this one is the exception: characters ARE allowed. A wide battle scene on a hexagon stone battlefield at dusk: a blue knight with a round shield, a green elf archer, a skeleton warrior, a chubby orange baby dragon and a dwarf holding a bomb charging from the left toward a huge mossy stone golem on the right. Keep all important content inside the middle horizontal band: the top 15% and bottom 15% will be cropped. No text.` |

---

## M. Icon kỹ năng (30 ảnh, 24 × 24) – chat icon, làm nếu kịp

Dùng trong bảng thông tin tướng khi chạm giữ (C2) và ảnh báo cáo. Tên file `ability_<id tướng>.png`. Mẫu tin `Create icon: <file> — <mô tả>`; quá rối thì gửi `Simplify: fewer details, thicker shapes, it must read at 24x24 pixels.`

| File | Mô tả (EN) |
|---|---|
| `ability_shield_knight.png` | a blue shield with a small red anger mark above it |
| `ability_royal_archer.png` | three arrows flying to the right in a fan |
| `ability_sprite.png` | a green leaf with a small pink heart on it |
| `ability_skeleton.png` | a rusty hand axe with a red drop on the blade |
| `ability_whelp.png` | a small orange fireball |
| `ability_panther.png` | a black claw with a yellow spark at the tips |
| `ability_dwarf_guard.png` | a square iron shield with a glowing white edge |
| `ability_saboteur.png` | a black bomb with a lit fuse |
| `ability_court_mage.png` | a blue magic orb bursting outward |
| `ability_elf_ranger.png` | a long arrow with a green light trail going right |
| `ability_treant.png` | thick brown roots with a green plus sign above |
| `ability_bone_archer.png` | a bone arrow dripping green poison |
| `ability_drake_knight.png` | a red dragon-head shield with a yellow stun star |
| `ability_werewolf.png` | a howling grey wolf head in front of a full moon |
| `ability_rune_priest.png` | a cyan glowing rune stone inside a shield outline |
| `ability_gladiator.png` | a spiked mace with small yellow stun stars |
| `ability_night_blade.png` | two crossed crescent-shaped silver daggers |
| `ability_vampire.png` | two white fangs with a red drop |
| `ability_dragonborn.png` | a fist wrapped in orange flames |
| `ability_fox_archer.png` | several arrows raining down diagonally |
| `ability_shaman.png` | a small blue spirit wisp shaped like a wolf |
| `ability_high_priestess.png` | a golden sun with a green plus sign in the middle |
| `ability_death_knight.png` | a dark greatsword with a purple crescent slash |
| `ability_lich.png` | a ghost-green lightning bolt zig-zagging |
| `ability_shadow_drake.png` | a dark purple wing with magenta claw marks |
| `ability_runesmith.png` | a forge hammer sending out an orange rune wave |
| `ability_archdruid.png` | green thorny vines forming a circle |
| `ability_elder_dragon.png` | a glowing white pearl held in a golden claw |
| `ability_lion_king.png` | a roaring golden lion head with yellow sound-wave arcs |
| `ability_gunner.png` | a brass cannon firing with a small explosion |

---

## Kiểm tra mỗi ảnh

- [ ] Đúng **một** đối tượng, không bị cắt mất phần nào.
- [ ] Tướng **quay phải**, chân sát đáy canvas, cỡ đúng theo giá.
- [ ] Nền **trong suốt thật** (không phải caro trắng-xám vẽ vào ảnh).
- [ ] Pixel vuông, không mờ, không gradient, viền tối 1 pixel.
- [ ] Màu đúng tộc (mục A). Xếp cạnh các tướng đã duyệt vẫn trông cùng một bộ.
- [ ] Dáng đánh: cùng màu, cùng trang phục, cùng cỡ với dáng đứng.
- [ ] Không có chữ, số, chữ ký.

## Prompt sửa (dùng trong cùng chat)

| Lỗi | Gửi |
|---|---|
| Nền caro/trắng | `Same image, but with a real transparent background (alpha). No checkerboard, no white.` |
| Bị mờ, giống tranh vẽ | `Redo as strict pixel art: crisp square pixels on a 48x48 grid, no anti-aliasing, no gradients, no soft shading.` |
| Quay trái | `Same character, mirrored so it faces RIGHT. Change nothing else.` |
| Quá nhiều chi tiết | `Simplify: fewer small details, bigger shapes, it must read clearly at 48x48 pixels.` |
| Lệch style so với bộ | `Match the attached approved sprites more closely: same outline, same shading, same pixel size, same color saturation.` |
| Dáng đánh khác nhân vật | `The character changed. Keep EXACTLY the outfit, colors and proportions of the first attached image; only change the pose.` |
| Bị cắt mất phần | `Zoom out a little so the whole character fits inside the canvas with a small margin.` |
