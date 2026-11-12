using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>Preserves sprite world size and nine-slice rims when source art gains pixels.</summary>
    internal static class TftPixelDensity
    {
        private static readonly Dictionary<string, Vector2Int> UiSizes = new Dictionary<string, Vector2Int>
        {
            { "ui_panel", new Vector2Int(48,48) }, { "ui_panel_lite", new Vector2Int(48,48) }, { "ui_frame", new Vector2Int(48,48) },
            { "ui_button", new Vector2Int(48,24) }, { "ui_button_plain", new Vector2Int(24,16) },
            { "ui_surface", new Vector2Int(16,16) }, { "ui_card_frame", new Vector2Int(48,64) },
            { "ui_item_slot", new Vector2Int(32,32) }, { "ui_trait_badge", new Vector2Int(32,32) },
            { "ui_banner", new Vector2Int(96,32) }, { "ui_bar", new Vector2Int(12,8) },
            { "arena_bg", new Vector2Int(1200,720) }, { "menu_bg", new Vector2Int(960,540) },
            { "hex_tile", new Vector2Int(48,56) }, { "hex_tile_dark", new Vector2Int(48,56) },
            { "hex_highlight", new Vector2Int(48,56) }, { "bench_slot", new Vector2Int(48,48) },
            { "fx_arrow", new Vector2Int(16,8) }, { "fx_bolt", new Vector2Int(16,16) },
            { "fx_bomb", new Vector2Int(16,16) }, { "fx_burn", new Vector2Int(16,16) },
            { "fx_claw", new Vector2Int(32,32) }, { "fx_explosion", new Vector2Int(32,32) },
            { "fx_fireball", new Vector2Int(24,16) }, { "fx_heal", new Vector2Int(16,16) },
            { "fx_hit", new Vector2Int(16,16) }, { "fx_levelup", new Vector2Int(32,48) },
            { "fx_lifesteal", new Vector2Int(16,16) }, { "fx_lightning", new Vector2Int(32,16) },
            { "fx_loot_orb", new Vector2Int(24,24) }, { "fx_poison", new Vector2Int(16,16) },
            { "fx_ring", new Vector2Int(48,48) }, { "fx_rune", new Vector2Int(24,24) },
            { "fx_shield", new Vector2Int(48,48) }, { "fx_slash", new Vector2Int(32,32) },
            { "fx_slow", new Vector2Int(16,16) }, { "fx_sparkle", new Vector2Int(16,16) },
            { "fx_stun", new Vector2Int(24,12) }, { "fx_taunt", new Vector2Int(16,16) },
            { "fx_vines", new Vector2Int(32,32) }, { "fx_wave", new Vector2Int(32,16) }
        };

        public static float Scale(TextureImporter importer)
        {
            string path = importer.assetPath.Replace('\\','/').ToLowerInvariant();
            string key = Path.GetFileNameWithoutExtension(path);
            Vector2Int baseline;
            if (!UiSizes.TryGetValue(key, out baseline))
            {
                int side;
                if (path.Contains("/tftscenery/")) side=64;
                else if (path.Contains("/champions/") || path.Contains("/creeps/")) side=48;
                else if (path.Contains("/items/") || path.Contains("/avatars/")) side=32;
                else if (path.Contains("/traits/") || path.Contains("/abilities/") || path.Contains("/ui/")) side=24;
                else return 1f;
                baseline=new Vector2Int(side,side);
            }
            importer.GetSourceTextureWidthAndHeight(out int width,out int height);
            float x=width/(float)baseline.x,y=height/(float)baseline.y;
            // Only full, proportional density steps are supported. Arbitrary crops keep legacy size.
            int density=Mathf.RoundToInt(x);
            return density>=1 && Mathf.Abs(x-density)<.001f && Mathf.Abs(y-density)<.001f ? density : 1f;
        }
    }
}
