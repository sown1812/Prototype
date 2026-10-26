# Nền sân làng — 2026-10-20

Sau phản hồi về độ rõ của UI, nền đang dùng đã chuyển sang mesh màu phẳng trong `PlayfieldScenery`. Bộ PNG dưới đây được giữ làm art nguồn của lượt trước.

Tạo bằng công cụ imagegen tích hợp. Mỗi mục là một lượt tạo; ảnh tham chiếu dùng để giữ phong cách. Các ảnh ngang thay thế bg_prep.png và bg_battle.png, hai ảnh dọc là asset mới. Không chỉnh bitmap bằng code.

## Assets/_Game/Art/UI/bg_prep.png

```text
Use case: stylized-concept.
Asset type: actual production background for the preparation/shop screen of a cute Vietnamese folklore 2D auto-battler, landscape 1920x1080 / 16:9.
Input images are STYLE REFERENCES ONLY: otter and turtle sprites, use their simple chunky shapes and warm chocolate outlines, do not include any animals.
Create an empty Vietnamese village market courtyard. A few small terracotta-tiled low village roofs and a little bamboo market stall with muted ochre cloth are confined to the distant upper-left and upper-right perimeter. Bamboo and a broad simple banyan canopy frame only the extreme upper corners; distant low jade hills under a pale warm teal sky. Gently elevated camera, shallow depth, ground horizon very high at 22% from the TOP.
CRITICAL GAME LAYOUT: the entire area from 25% to 95% image height is an unobstructed spacious FLAT EMPTY pale sage-green and warm buff earth clearing. Keep center 85% width simple and low contrast with large broad flat color regions. This must work behind two rows of colorful animal sprites and dark brown wood UI. Ground behind ALL gameplay rows. A few stylized grass tufts confined to outermost edges and bottom corners, not across the center. No curved central path or focal objects.
Style: clean flat 2D cartoon mobile-game background, restrained cel shading, crisp simplified silhouettes, smooth dark desaturated olive-brown outlines weaker/thinner than character outlines. NOT detailed painting, NOT realistic, NOT 3D. Warm cozy afternoon, diffuse even lighting, sage/moss ground, terracotta/bamboo accents, muted colors so bright game characters stand out. No texture noise, no tiny details, no dramatic shadows or bloom.
No people, animals, food, UI, panels, pedestals, platforms, cards, text, lettering, signs, watermarks or border. No European castle, pine forests, snowy mountains, river/lake or cliffs. Full bleed opaque illustration, no transparency.
```

## Assets/_Game/Art/UI/bg_battle.png

```text
Use case: stylized-concept.
Asset type: production combat battlefield background for a cute Vietnamese folklore 2D mobile auto-battler. Landscape 16:9.
Input image: STYLE AND WORLD REFERENCE, the Vietnamese market courtyard. Keep exactly its warm simple cartoon style, sage/olive ground, terracotta roofs, bamboo, dark olive-brown outlines, restrained cel shading and calm diffuse light. Create the matching BATTLE LOCATION, a quiet village festival clearing, not a market.
Composition: shallow elevated camera, horizon at 24% from TOP, pale teal sky and distant rounded jade hills. A small low terracotta-roofed Vietnamese village communal hall far back at upper-left, simple bamboo fence and bamboo clusters at upper-right. Buildings and vegetation small and confined to the upper quarter and extreme edges. A few little muted red/ochre festival pennants near the hall, no lettering. Very modest foliage in bottom corners.
CRITICAL: 75% of the image is broad FLAT EMPTY ground, a pale desaturated sage/moss grass clearing mixed with a few large soft-edged warm buff earth regions. The entire center 90% width at heights 30-85% must remain flat, open, visually quiet and evenly lit, to hold TEN colorful animal sprites and damage numbers. No central path, circles, arena lines, objects, platforms, pedestals, rocks, plants or hard shadows in gameplay area. No water, lakes, cliffs, castle, conifers or snowy mountains.
Clean flat 2D casual mobile game illustration, simple chunky forms, low detail, not realistic, not textured painting, not 3D. Background should recede behind bright cute animals and dark wood interface.
No animals, people, UI, panels, text, symbols, logos, watermarks, borders. Opaque full bleed.
```

## Assets/_Game/Art/UI/bg_prep_portrait.png

```text
Use case: stylized-concept.
Asset type: PORTRAIT 9:16 game background, 1080x1920, preparation/shop screen.
Input image: style/world/composition REFERENCE of our existing landscape Vietnamese market background. Make a newly composed TALL portrait version for a mobile screen. Preserve the exact same muted sage and warm buff palette, simple outlined cel shaded cartoon rendering, bamboo, terracotta roofs and tiny ochre market stalls.
CRITICAL portrait composition: keep the horizon at only 15% from the TOP. A tiny Vietnamese village market roof/stall on each upper side, simple banyan leaves/bamboo canopy at the top corners, pale warm teal sky and low hazy jade hills visible only at the top. Everything below the top 20% is one broad EMPTY FLAT ground clearing extending to the bottom. Keep the middle 90% image width quiet and unobstructed throughout the tall image, as the first row of game animals is at 26-33% height, shop at 64-73%, and food at 80-85%. All three rows MUST be over ground, never over sky/buildings/water.
Ground: low contrast pale desaturated sage-green and warm buff earth, a few large simple natural color patches, no noise/texture, no focal path or heavy shadows. Sparse chunky grass tufts only at the outermost edges. Tiny foliage at very bottom corners allowed.
Friendly flat 2D mobile game art, restrained cel shading and simple chunky forms, thin olive-brown lines, diffuse afternoon light, less saturated and less detailed than bright animal sticker sprites. NOT a detailed painting.
No animals, people, UI, pedestals, platforms, panels, text, signs, letters, numbers, symbols, watermark, frame. No ponds, rivers, cliffs or European architecture. Full bleed opaque portrait illustration.
```

## Assets/_Game/Art/UI/bg_battle_portrait.png

```text
Use case: stylized-concept.
Asset type: PORTRAIT 9:16 production combat battlefield background for our Vietnamese folklore 2D auto-battler.
Input image 1 is the exact BATTLE LOCATION and STYLE reference (landscape village festival clearing). Input image 2 is a PORTRAIT COMPOSITION reference (market clearing). Make a tall portrait battlefield matching image 1 while following image 2's high horizon and very large empty ground.
Tiny terracotta-roofed Vietnamese communal hall at upper-left, low bamboo fence and bamboo cluster at upper-right, a few muted ochre/red festival pennants by the hall. Pale warm teal sky with jade hill behind. Top corner tree canopy. All scenery confined to TOP 16% and extreme edges. Ground horizon at 15% from TOP. No market stalls.
The remaining 80% is EMPTY flat desaturated sage/olive grass and warm buff earth, large broad gentle flat color regions, center 90% width unobstructed. Ten battle animals will be layered at center, so no objects, foreground plants or shadows behind them. Keep sparse simple grass tufts only on extreme outside edges and modest leaves at bottom corners. No path, stage, arena circle, pedestals, platforms or ground symbols.
Exact same smooth olive-brown outlines, chunky simple forms, restrained cel shading and muted palette as references. Friendly clean casual mobile game illustration, even diffuse afternoon light, not painterly/detail-heavy/realistic/3D. No people, animals, text, signs, UI, cards, panels, lettering, symbols, logos, watermark or border. No river, lake, cliffs, castle, pine or snowy mountains. Opaque full bleed.
```

