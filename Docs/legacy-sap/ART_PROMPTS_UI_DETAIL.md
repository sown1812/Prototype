# UI nhiều chi tiết — 2026-10-20

Tạo bằng công cụ imagegen tích hợp. Hai ảnh nền dùng phong cảnh sân làng nhiều lớp; ba sprite tách riêng để bố cục hàng quân vẫn co giãn theo màn hình. PNG giữ nguyên dữ liệu sinh ra; đá và biển gỗ được cắt phần alpha thừa bằng Sprite Editor metadata của Unity.

## Assets/_Game/Art/UI/bg_prep.png

```text
Use case: stylized-concept.
Production game asset: richly illustrated but readable 2D cartoon game BACKGROUND, landscape 16:9, 1920x1080.
Style references: image 1 is an animal sprite for outline language and warm cel shading; image 2 is our Vietnamese village world reference. Rebuild this as a more beautiful, finished casual game environment with authored shapes and layered detail.
Scene: a lush sunny Vietnamese village garden clearing, warm terracotta tiled roofs peeking behind a bamboo fence at the distant upper left, a small ochre market canopy at the far upper right, broad sculpted banyan leaves framing the upper corners, blue-green distant foothills, soft rounded clouds. Layered foliage: individual rounded leaf clusters, darker interior shapes, rim-lit leaves, bamboo canes, a few tiny yellow flowers at far edges, varied grasses and small stones near extreme lower corners. Rich storybook mobile-game illustration, smooth confident chocolate/olive outlines, 2-3 cel-shaded planes per form, subtle soft painted material touches, no grain or photographic detail. Warm afternoon sunlight from upper left, gentle soft ambient shadows, emerald and sage greens, warm cream/gold ground accents. Depth through overlapping silhouettes and atmospheric distance; NO primitive triangle mountains or plain blob bushes.
CRITICAL GAME COMPOSITION: high horizon at 22% down from TOP. Main field from y=28% to y=91% is a continuous FLAT open soft moss/sage meadow, low contrast in the central 85% width, with broad natural patches and scattered small grasses. Our game adds separate horizontal dirt lanes later at 44% and 76% image height: DO NOT paint any paths, circles, lines or objects through these row areas. Keep those gameplay areas quiet. Put richer detail into upper scenery, extreme sides and bottommost corners. No central focal object, no building or plant across the play area.
Do not include UI, panels, buttons, text, signs with lettering, borders, animals, humans, food, platforms or pedestals. Full-bleed opaque illustration.
```

## Assets/_Game/Art/UI/bg_prep_portrait.png

```text
Use case: stylized-concept.
Production asset: PORTRAIT 9:16 background illustration for a mobile Vietnamese animal auto-battler.
Reference image: exact art direction/world/palette reference, the detailed illustrated village clearing. Recompose it as a tall portrait background, not a cropped horizontal view.
Keep high-quality hand-drawn storybook casual game style: confident warm outlines, 2-3 cel-shaded surfaces, luminous overlapping foliage, bamboo, rounded tree crowns, terracotta village roofs and tiny market canopy, soft blue mountains, sculpted clouds, warm afternoon light, small flower and rock detail at extreme edges. Match reference finish and warm green palette.
PORTRAIT LAYOUT: all sky, distant landscape, village buildings and background tree line belong to the TOP 18% of the tall image. Upper corner canopy allowed. From 22% to 93% is a huge empty flat meadow, soft moss/sage grass with subtle natural color patches, a few tiny grass tufts, no central objects. Make the central 85% width calm enough for three rows of animals and UI. Rich vegetation near the extreme left/right edge and very bottom corners, NOT behind the animals. Game renders separate horizontal paths at 31%, 59%, 78% height: do not paint paths, lines, circles, platforms, pedestals or objects in those lanes.
Opaque full bleed 9:16 illustration, no humans, animals, food, UI, panel, button, symbols, letters, numbers, text, watermark or frame. Do not turn it into flat vector primitives, generic geometric mountains or empty solid-color grass.
```

## Assets/_Game/Art/UI/terrain_lane.png

```text
Use case: stylized-concept.
Production asset: horizontally repeating 2D game TERRAIN LANE tile on a REAL TRANSPARENT background, 3:1 wide aspect, 1536x512.
Reference image is ART STYLE AND PALETTE only; no scenery or buildings in this asset.
Draw ONE horizontal strip of a warm sandy ochre dirt path, viewed at a shallow overhead angle, stretching fully from LEFT EDGE to RIGHT EDGE. The path surface fills the central 60% of image height, is mostly smooth low-contrast warm sand with broad subtle color planes and a few tiny scattered stones. Along BOTH top and bottom edges, irregular tufts of yellow-green/sage grass, a few broad leaves and little moss patches overhang the dirt. A couple small rounded pebble groups along the outside edges, NEVER big rocks or plants in the center. Soft earthen bevel/shadow at grass edge gives shallow depth.
The TOP 12% and BOTTOM 12% should be truly transparent alpha with grass tips fading into the clear empty area by their natural silhouettes. LEFT and RIGHT edges are NOT transparent: the lane continues straight through them at exactly the same heights. Design the left and right boundary to TILE SEAMLESSLY horizontally; keep similar colors and continuation of the path/grass at both edges.
Style: high-quality illustrated casual game asset, matching reference's smooth olive/chocolate outlines, stylized cel shading, hand-authored grass tufts and material detail. Clear chunky shapes that survive display at 150px high. The middle path is quiet so game animals and stat numbers remain readable.
No scene, sky, trees, animals, people, UI, text, lettering, numbers, symbols, frame, pedestals, center markers, cast shadow around the whole strip, checkerboard or solid background. Real alpha PNG.
```

## Assets/_Game/Art/UI/stage_stone.png

```text
Use case: stylized-concept.
Production sprite: ONE small low STONE STANDING PLATFORM for a cute animal in a polished 2D mobile game. Transparent alpha PNG, wide 2:1 canvas.
Style references: first image is our detailed illustrated village clearing (material, palette, sunlight); second image is our animal sprite (smooth chocolate outlines, cel-shaded chunky forms).
Draw a single flat rounded rectangular stepping stone in shallow 3/4 overhead view, a warm light grey limestone slab with a broad flat top, modest thickness along the front edge, a few large beveled corners, 2-3 little short cracks, a small moss patch on ONE end, soft cream edge highlight from upper left and warm darker grey front bevel. A few tiny irregular chips give a hand-crafted shape, but keep the top broad and flat so an animal can stand on it. Slightly irregular rounded silhouette, NOT a perfect capsule UI button. Clear smooth medium-dark brown/grey outline matching the characters.
COMPOSITION: centered and fully visible, occupies about 90% canvas width and 62% canvas height, broad top surface in the middle, shallow base. No cast shadow or ground around it. It must look good at only 160px wide in the game, so bold useful material detail, no micro-noise or texturing.
No animals, people, grass clumps outside the slab, extra stones, scene, text, symbols, letters, numbers, frame, icon, checkerboard or colored background. Real transparent alpha.
```

## Assets/_Game/Art/UI/sign_wood.png

```text
Use case: stylized-concept.
Production asset: a BLANK WOODEN SIGN PLANK for a polished cute Vietnamese village 2D game UI, real transparent background, wide 3:1 canvas.
Style reference is the illustrated village garden; match warm cel-shaded mobile-game rendering and chocolate-brown outlines.
ONE front-facing horizontal golden honey wood plank, nearly rectangular with softly chipped/notched corners, thick dark wood outer edge, bevel catching warm light along the upper rim, subtle darker front/bottom edge for shallow thickness. 2 small recessed bronze nail heads at the left and right ends. A few attractive sweeping wood grain lines ONLY near the outer edges, little knot near one end. The CENTRAL 65% area must remain light warm amber, smooth, quiet and completely EMPTY so live UI text can be put on top. No writing, icons or engraved markings.
Layout for a stretchable 9-slice UI sprite: outer silhouette fills 98% width and 92% height, tiny transparent margins, left/right end details stay within outer 12%, top/bottom bevel and grain within outer 15%. The middle can stretch horizontally without distortion. A fully front-facing rectangle, no perspective skew or posts.
Natural crafted wood, not plastic, not glossy pill, not a heavy ornate frame. Smooth confident outlines, 2-3 illustrated shading planes, material detail readable when shown only 50px high.
No text, lettering, numbers, symbols, leaves, vines, rope, extra objects, background scene, ground shadow, checkerboard, watermark or border around the image. Real alpha PNG.
```

