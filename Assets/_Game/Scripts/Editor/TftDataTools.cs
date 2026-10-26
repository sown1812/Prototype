using System.Collections.Generic;
using System.IO;
using Game.Data;
using Game.Logic.Tft;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    public static class TftDataTools
    {
        public const string Root = "Assets/_Game/Data/Tft";
        public const string DatabasePath = Root + "/TftDatabase.asset";

        [MenuItem("Game/TFT/Tạo asset từ Catalog")]
        public static void CreateAssetsFromCatalog()
        {
            EnsureFolder("Assets/_Game/Data", "Tft");
            EnsureFolder(Root, "Champions");
            EnsureFolder(Root, "Traits");
            EnsureFolder(Root, "Items");
            EnsureFolder(Root, "Creeps");

            var db = AssetDatabase.LoadAssetAtPath<TftDatabase>(DatabasePath);
            if (db == null)
            {
                db = ScriptableObject.CreateInstance<TftDatabase>();
                AssetDatabase.CreateAsset(db, DatabasePath);
            }

            var catalog = TftCatalog.Default;
            db.champions = CreateAll<ChampionData, ChampionDef>(catalog.Champions, "Champions", d => d.Id);
            db.traits = CreateAll<TraitData, TraitDef>(catalog.Traits, "Traits", d => d.Id);
            db.items = CreateAll<ItemData, ItemDef>(catalog.Items, "Items", d => d.Id);
            db.creeps = CreateAll<CreepData, CreepDef>(catalog.Creeps, "Creeps", d => d.Id);
            EditorUtility.SetDirty(db);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[TFT Data] Catalog assets ready: {db.champions.Count} champions, {db.traits.Count} traits, {db.items.Count} items, {db.creeps.Count} creeps.");
        }

        [MenuItem("Game/TFT/Kiểm tra dữ liệu")]
        public static void ValidateData()
        {
            var db = AssetDatabase.LoadAssetAtPath<TftDatabase>(DatabasePath);
            if (db == null)
            {
                Debug.LogError("[TFT Data] Missing TftDatabase. Run Game/TFT/Tạo asset từ Catalog first.");
                return;
            }

            int errors = 0;
            errors += ValidateList(db.champions, TftCatalog.Default.Champions.Count, "champion", x => x.idle != null);
            errors += ValidateList(db.traits, TftCatalog.Default.Traits.Count, "trait", x => x.icon != null);
            errors += ValidateList(db.items, TftCatalog.Default.Items.Count, "item", x => x.icon != null);
            errors += ValidateList(db.creeps, TftCatalog.Default.Creeps.Count, "creep", x => x.idle != null);

            foreach (var trait in TftCatalog.Default.Traits)
            {
                int count = 0;
                foreach (var champion in TftCatalog.Default.Champions)
                    if (champion.HasTrait(trait.Id)) count++;
                if (count == 5) continue;
                Debug.LogError($"[TFT Data] Trait '{trait.Id}' belongs to {count} champions; expected 5.");
                errors++;
            }

            if (errors == 0) Debug.Log("[TFT Data] Validation passed.");
            else Debug.LogWarning($"[TFT Data] Validation completed with {errors} issue(s). Missing art is expected while placeholders are in use.");
        }

        private static List<TData> CreateAll<TData, TDef>(IReadOnlyList<TDef> defs, string folder, System.Func<TDef, string> idOf)
            where TData : TftVisualData
        {
            var result = new List<TData>(defs.Count);
            foreach (var def in defs)
            {
                string id = idOf(def);
                string path = $"{Root}/{folder}/{id}.asset";
                var data = AssetDatabase.LoadAssetAtPath<TData>(path);
                if (data == null)
                {
                    data = ScriptableObject.CreateInstance<TData>();
                    data.id = id;
                    AssetDatabase.CreateAsset(data, path);
                }
                else if (data.id != id)
                {
                    data.id = id;
                    EditorUtility.SetDirty(data);
                }
                result.Add(data);
            }
            return result;
        }

        private static int ValidateList<T>(IReadOnlyList<T> values, int expected, string label, System.Func<T, bool> hasSprite)
            where T : TftVisualData
        {
            int errors = 0;
            var ids = new HashSet<string>();
            if (values.Count != expected)
            {
                Debug.LogError($"[TFT Data] Expected {expected} {label}s, found {values.Count}.");
                errors++;
            }
            foreach (var value in values)
            {
                if (value == null || string.IsNullOrWhiteSpace(value.id))
                {
                    Debug.LogError($"[TFT Data] Null or empty {label} entry.");
                    errors++;
                    continue;
                }
                if (!ids.Add(value.id))
                {
                    Debug.LogError($"[TFT Data] Duplicate {label} id '{value.id}'.");
                    errors++;
                }
                if (!hasSprite(value))
                {
                    Debug.LogError($"[TFT Data] Missing sprite for {label} '{value.id}'.");
                    errors++;
                }
            }
            return errors;
        }

        private static void EnsureFolder(string parent, string name)
        {
            string path = parent + "/" + name;
            if (!AssetDatabase.IsValidFolder(path)) AssetDatabase.CreateFolder(parent, name);
        }
    }
}
