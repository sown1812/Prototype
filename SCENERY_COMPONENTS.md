# TFT scenery components

The arena and main menu assemble scenery from separate sprites. They no longer render
the flattened `arena_bg` or `menu_bg` backgrounds. Existing backgrounds remain available
for legacy callers and are not deleted.

In Play Mode, expand `ArenaComponents` under the board object:

- `Terrain`: tiled grass follows the camera and fills the viewport.
- `Platform`: tiled stone and four separate rim pieces stay anchored to `HexLayout`.
- `Torches`, `Flags`, `Trees`, `Props`: independent objects with their own transforms.

The main menu has `MenuSceneryComponents`: sky, tiled ground, castle, clouds, trees and flags
are independent uGUI objects. Menu controls remain separate interactive UI elements.

Assets: `Assets/_Game/Art/Pixel/Resources/TftScenery/`.
Each source sprite is 128×128 with Point filtering and 96 PPU. Ground tiles use Full Rect
meshes so SpriteRenderer Tiled mode can repeat the small textures without stretching.
Resources loading includes the pieces in player builds without additional database edits.

Regenerate only the components with:

```powershell
python Tools/Art/gen_scenery_components.py
```

The generator draws each piece independently on a transparent canvas. It does not cut
rectangles from a previously flattened background. Place new scenery in `TftScenery.Create`
for the arena or `TftScenery.BuildMenu` for the menu.

Validation: Game.View and Game.Editor compiled; 12 textures checked for dimensions,
PPU and unique valid GUIDs. The assembled scene still needs visual review in Play Mode.
