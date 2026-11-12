using System.Collections.Generic;
using System.IO;
using Game.Data;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Thả PNG vào Assets/_Game/Art/ là xong:
    /// - tự chuyển sang Sprite (2D and UI), tắt mipmap;
    /// - khung/nút/panel tự đặt viền 9-slice;
    /// - tự gán vào UnitData (theo tên file = id đơn vị, vd "ant.png") và UiSkin (theo bảng trong ART_ORDER.md).
    /// Menu "Game/Gán lại toàn bộ art" để gán đè.
    /// </summary>
    public sealed class ArtAutoImporter : AssetPostprocessor
    {
        private const string ArtRoot = "Assets/_Game/Art/";
        private const string PixelRoot = "Assets/_Game/Art/Pixel/";
        private const string UnitsFolder = "Assets/_Game/Data/Units";
        private const string SkinPath = "Assets/_Game/Data/UiSkin.asset";
        private const string TftDatabasePath = "Assets/_Game/Data/Tft/Resources/TftDatabase.asset";

        /// <summary>Tên file (không đuôi) → field trong UiSkin.</summary>
        private static readonly Dictionary<string, string> SkinFields = new Dictionary<string, string>
        {
            { "bg_prep", nameof(UiSkin.prepBackground) },
            { "bg_battle", nameof(UiSkin.battleBackground) },
            { "slot_board", nameof(UiSkin.boardSlot) },
            { "slot_shop", nameof(UiSkin.shopSlot) },
            { "panel", nameof(UiSkin.panel) },
            { "button", nameof(UiSkin.button) },
            { "icon_gold", nameof(UiSkin.iconGold) },
            { "icon_heart", nameof(UiSkin.iconHeart) },
            { "icon_trophy", nameof(UiSkin.iconTrophy) },
            { "icon_attack", nameof(UiSkin.iconAttack) },
            { "icon_health", nameof(UiSkin.iconHealth) },
            { "icon_timer", nameof(UiSkin.iconTimer) },
            { "food_apple", nameof(UiSkin.foodApple) },
            { "food_salad", nameof(UiSkin.foodSalad) },
            { "food_chocolate", nameof(UiSkin.foodChocolate) },
            { "food_pear", nameof(UiSkin.foodPear) },
        };

        /// <summary>Ảnh cần viền 9-slice (tỉ lệ viền so với cạnh ngắn).</summary>
        private static readonly Dictionary<string, float> NineSlice = new Dictionary<string, float>
        {
            { "slot_board", 0.28f },
            { "slot_shop", 0.28f },
            { "panel", 0.2f },
            { "button", 0.4f },
        };

        private static readonly List<string> Pending = new List<string>();

        private static bool IsArt(string path)
        {
            if (!path.StartsWith(ArtRoot)) return false;
            string ext = Path.GetExtension(path).ToLowerInvariant();
            return ext == ".png" || ext == ".jpg" || ext == ".jpeg" || ext == ".psd" || ext == ".tga";
        }

        private static string Key(string path) => Path.GetFileNameWithoutExtension(path).ToLowerInvariant();

        private static bool IsPixelArt(string path) => path.StartsWith(PixelRoot, System.StringComparison.OrdinalIgnoreCase);

        private static bool IsPixelCharacter(string path)
        {
            string normalized = path.Replace('\\', '/').ToLowerInvariant();
            return normalized.Contains("/pixel/champions/") || normalized.Contains("/pixel/creeps/");
        }

        private static float PixelPpu(string path)
        {
            string normalized = path.Replace('\\', '/').ToLowerInvariant();
            return normalized.Contains("/pixel/ui/") || normalized.Contains("/pixel/traits/") ||
                   normalized.Contains("/pixel/items/") || normalized.Contains("/pixel/avatars/") ? 100f : 48f;
        }

        private void OnPreprocessTexture()
        {
            if (!IsArt(assetPath)) return;
            var ti = (TextureImporter)assetImporter;

            // Art/Pixel has its own strict import contract. Keep the legacy Art/Units and Art/UI
            // behavior below unchanged so the existing SAP-style scene is not affected.
            if (IsPixelArt(assetPath))
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.alphaIsTransparency = true;
                ti.mipmapEnabled = false;
                ti.filterMode = FilterMode.Point;
                ti.textureCompression = TextureImporterCompression.Uncompressed;
                ti.spritePixelsPerUnit = PixelPpu(assetPath) * TftPixelDensity.Scale(ti);
                ti.spritePivot = IsPixelCharacter(assetPath) ? new Vector2(0.5f, 0f) : new Vector2(0.5f, 0.5f);
                ti.maxTextureSize = 2048;
                return;
            }

            if (!assetImporter.importSettingsMissing) return;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.alphaIsTransparency = true;
            ti.mipmapEnabled = false;
            ti.maxTextureSize = 2048;
        }

        private static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            bool any = false;
            foreach (var p in imported)
            {
                if (!IsArt(p)) continue;
                Pending.Add(p);
                any = true;
            }
            if (!any) return;
            // Không sửa asset khác ngay trong callback import.
            EditorApplication.delayCall -= ProcessPending;
            EditorApplication.delayCall += ProcessPending;
        }

        /// <summary>
        /// Ảnh nhập trong lúc Play (compile bị hoãn) dùng importer cũ nên PPU/viền có thể sai mật độ.
        /// Sau mỗi lần nạp script, nhập lại ảnh Art/Pixel nào lệch để ô bàn cờ không phình gấp đôi.
        /// </summary>
        [InitializeOnLoadMethod]
        private static void RepairPixelDensityAfterReload()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { PixelRoot.TrimEnd('/') }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    if (!(AssetImporter.GetAtPath(path) is TextureImporter ti)) continue;
                    float ppu = PixelPpu(path) * TftPixelDensity.Scale(ti);
                    if (Mathf.Abs(ti.spritePixelsPerUnit - ppu) > 0.01f) ti.SaveAndReimport();
                    EnsureNineSlice(path);
                }
            };
        }

        private static void ProcessPending()
        {
            var paths = new List<string>(Pending);
            Pending.Clear();
            foreach (var p in paths) EnsureNineSlice(p);
            Assign(paths, false);
        }

        [MenuItem("Game/Gán lại toàn bộ art")]
        private static void ReassignAll()
        {
            var paths = new List<string>();
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { ArtRoot.TrimEnd('/') }))
            {
                var p = AssetDatabase.GUIDToAssetPath(guid);
                if (!IsArt(p)) continue;
                EnsureNineSlice(p);
                paths.Add(p);
            }
            int n = Assign(paths, true);
            Debug.Log("[Art] Đã gán " + n + " sprite.");
        }

        private static void EnsureNineSlice(string path)
        {
            if (IsPixelArt(path))
            {
                Vector4 border;
                switch (Key(path))
                {
                    case "ui_panel":
                    case "ui_panel_lite":
                    case "ui_frame": border = new Vector4(12, 12, 12, 12); break;
                    case "ui_button":
                    case "ui_card_frame": border = new Vector4(8, 8, 8, 8); break;
                    case "ui_button_plain": border = new Vector4(6, 5, 6, 5); break;
                    case "ui_surface": border = new Vector4(4, 4, 4, 4); break;
                    case "ui_item_slot": border = new Vector4(6, 6, 6, 6); break;
                    case "ui_banner": border = new Vector4(16, 8, 16, 8); break;
                    case "ui_bar": border = new Vector4(3, 3, 3, 3); break;
                    default: return;
                }

                var pixelImporter = AssetImporter.GetAtPath(path) as TextureImporter;
                if (pixelImporter != null) border *= TftPixelDensity.Scale(pixelImporter);
                if (pixelImporter == null || pixelImporter.spriteBorder == border) return;
                pixelImporter.spriteBorder = border;
                pixelImporter.SaveAndReimport();
                return;
            }

            if (!NineSlice.TryGetValue(Key(path), out float ratio)) return;
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null || ti.spriteBorder != Vector4.zero) return;
            ti.GetSourceTextureWidthAndHeight(out int w, out int h);
            float b = Mathf.Round(Mathf.Min(w, h) * ratio);
            ti.spriteBorder = new Vector4(b, b, b, b);
            ti.SaveAndReimport();
        }

        /// <summary>Gán sprite vào UnitData/UiSkin. overwrite=false thì chỉ gán vào ô đang trống.</summary>
        private static int Assign(List<string> paths, bool overwrite)
        {
            var units = new Dictionary<string, UnitData>();
            foreach (var guid in AssetDatabase.FindAssets("t:UnitData", new[] { UnitsFolder }))
            {
                var u = AssetDatabase.LoadAssetAtPath<UnitData>(AssetDatabase.GUIDToAssetPath(guid));
                if (u != null && !string.IsNullOrEmpty(u.id)) units[u.id.ToLowerInvariant()] = u;
            }
            var skin = AssetDatabase.LoadAssetAtPath<UiSkin>(SkinPath);
            var skinSo = skin != null ? new SerializedObject(skin) : null;

            int count = 0;
            foreach (var path in paths)
            {
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sprite == null) continue;
                string key = Key(path);

                if (IsPixelArt(path))
                {
                    count += AssignTftPixel(path, sprite, overwrite);
                    continue;
                }

                if (units.TryGetValue(key, out var unit))
                {
                    if (unit.sprite == null || overwrite)
                    {
                        Undo.RecordObject(unit, "Assign unit sprite");
                        unit.sprite = sprite;
                        EditorUtility.SetDirty(unit);
                        count++;
                        Debug.Log("[Art] " + path + " → " + unit.name);
                    }
                    continue;
                }

                if (skinSo != null && SkinFields.TryGetValue(key, out var field))
                {
                    var prop = skinSo.FindProperty(field);
                    if (prop != null && (prop.objectReferenceValue == null || overwrite))
                    {
                        prop.objectReferenceValue = sprite;
                        count++;
                        Debug.Log("[Art] " + path + " → UiSkin." + field);
                    }
                    continue;
                }

                Debug.LogWarning("[Art] Không biết gán '" + path + "' vào đâu – đặt tên file theo ART_ORDER.md.");
            }

            if (skinSo != null) skinSo.ApplyModifiedProperties();
            if (count > 0) AssetDatabase.SaveAssets();
            return count;
        }

        private static int AssignTftPixel(string path, Sprite sprite, bool overwrite)
        {
            var db = AssetDatabase.LoadAssetAtPath<TftDatabase>(TftDatabasePath);
            if (db == null) return 0;
            string normalized = path.Replace('\\', '/').ToLowerInvariant();
            string key = Key(path);

            if (normalized.Contains("/pixel/champions/"))
            {
                bool attack = key.EndsWith("_atk");
                string id = attack ? key.Substring(0, key.Length - 4) : key;
                var data = db.FindChampion(id);
                if (data == null) return 0;
                if (attack ? data.attack != null && !overwrite : data.idle != null && !overwrite) return 0;
                Undo.RecordObject(data, "Assign TFT champion sprite");
                if (attack) data.attack = sprite; else data.idle = sprite;
                EditorUtility.SetDirty(data);
                return 1;
            }

            if (normalized.Contains("/pixel/creeps/"))
            {
                bool attack = key.EndsWith("_atk");
                string id = attack ? key.Substring(0, key.Length - 4) : key;
                var data = db.FindCreep(id);
                if (data == null) return 0;
                if (attack ? data.attack != null && !overwrite : data.idle != null && !overwrite) return 0;
                Undo.RecordObject(data, "Assign TFT creep sprite");
                if (attack) data.attack = sprite; else data.idle = sprite;
                EditorUtility.SetDirty(data);
                return 1;
            }

            if (normalized.Contains("/pixel/traits/"))
            {
                string id = key.StartsWith("trait_") ? key.Substring(6) : key;
                var data = db.FindTrait(id);
                if (data == null || data.icon != null && !overwrite) return 0;
                Undo.RecordObject(data, "Assign TFT trait icon");
                data.icon = sprite;
                EditorUtility.SetDirty(data);
                return 1;
            }

            if (normalized.Contains("/pixel/items/"))
            {
                string id = key.StartsWith("item_") ? key.Substring(5) : key;
                var data = db.FindItem(id);
                if (data == null || data.icon != null && !overwrite) return 0;
                Undo.RecordObject(data, "Assign TFT item icon");
                data.icon = sprite;
                EditorUtility.SetDirty(data);
                return 1;
            }

            if (normalized.Contains("/pixel/ui/") || normalized.Contains("/pixel/board/") ||
                normalized.Contains("/pixel/fx/") || normalized.Contains("/pixel/avatars/"))
            {
                int existing = db.ui.FindIndex(s => s != null && s.name == sprite.name);
                if (existing >= 0 && (db.ui[existing] == sprite || !overwrite)) return 0;
                Undo.RecordObject(db, "Assign TFT UI sprite");
                db.ui.RemoveAll(s => s == null);
                if (existing >= 0) db.ui[db.ui.FindIndex(s => s.name == sprite.name)] = sprite; else db.ui.Add(sprite);
                EditorUtility.SetDirty(db);
                return 1;
            }

            return 0;
        }
    }
}
