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
            { "ui_panel", new Vector2Int(48,48) }, { "ui_frame", new Vector2Int(48,48) },
            { "ui_button", new Vector2Int(48,24) }, { "ui_button_plain", new Vector2Int(24,16) },
            { "ui_surface", new Vector2Int(16,16) }, { "ui_card_frame", new Vector2Int(48,64) },
            { "ui_item_slot", new Vector2Int(32,32) }, { "ui_trait_badge", new Vector2Int(32,32) },
            { "ui_banner", new Vector2Int(96,32) }, { "ui_bar", new Vector2Int(12,8) },
            { "arena_bg", new Vector2Int(960,540) }, { "menu_bg", new Vector2Int(960,540) },
            { "hex_tile", new Vector2Int(48,56) }, { "hex_tile_dark", new Vector2Int(48,56) },
            { "hex_highlight", new Vector2Int(48,56) }, { "bench_slot", new Vector2Int(48,48) }
        };

        public static float Scale(TextureImporter importer)
        {
            string path = importer.assetPath.Replace('\\','/').ToLowerInvariant();
            string key = Path.GetFileNameWithoutExtension(path);
            Vector2Int baseline;
            if (!UiSizes.TryGetValue(key, out baseline))
            {
                int side;
                if (path.Contains("/champions/") || path.Contains("/creeps/")) side=48;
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
