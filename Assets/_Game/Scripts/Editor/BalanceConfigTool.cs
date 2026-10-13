using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Game.Data;
using Game.Logic;
using Game.Net;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// B1 – đồng bộ số cân bằng giữa Unity và công cụ Tools/Balance (BalanceSim, autobalance, advisor).
    /// - Export: UnitData + <c>Data/Balance/balance.json</c> (kỹ năng, kinh tế) → config JSON định dạng BalanceSim.
    /// - Import: config JSON (vd <c>configs/v3-advisor.json</c> đã duyệt) → công/máu trong UnitData (có Undo)
    ///   + ghi <c>Data/Balance/balance.json</c> – server đọc file này làm bản cân bằng mặc định và gửi xuống client.
    /// Luôn hiện danh sách thay đổi để xác nhận trước khi ghi.
    /// </summary>
    public static class BalanceConfigTool
    {
        public const string BalanceAssetPath = "Assets/_Game/Data/Balance/balance.json";
        private const string UnitsFolder = "Assets/_Game/Data/Units";
        private static string ConfigsDir => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Tools", "Balance", "configs"));

        [MenuItem("Game/Balance/Export config (Unity → JSON)…")]
        public static void ExportMenu()
        {
            string path = EditorUtility.SaveFilePanel("Xuất config cân bằng", ConfigsDir, "unity-export", "json");
            if (string.IsNullOrEmpty(path)) return;
            File.WriteAllText(path, ToConfigJson(Path.GetFileNameWithoutExtension(path), LoadUnits(), CurrentBalance()), new UTF8Encoding(false));
            Debug.Log("[Balance] Đã xuất " + path);
        }

        [MenuItem("Game/Balance/Import config (JSON → Unity)…")]
        public static void ImportMenu()
        {
            string path = EditorUtility.OpenFilePanel("Nhập config cân bằng", ConfigsDir, "json");
            if (string.IsNullOrEmpty(path)) return;
            BalanceDto incoming;
            try
            {
                incoming = BalanceDto.FromConfigJson(File.ReadAllText(path));
            }
            catch (System.FormatException e)
            {
                EditorUtility.DisplayDialog("Config lỗi", e.Message, "OK");
                return;
            }
            if (string.IsNullOrEmpty(incoming.version)) incoming.version = Path.GetFileNameWithoutExtension(path);

            var units = LoadUnits();
            var changes = Diff(incoming, units, CurrentBalance());
            if (changes.Count == 0)
            {
                EditorUtility.DisplayDialog("Không có thay đổi", $"Config '{incoming.version}' trùng với dữ liệu hiện tại.", "OK");
                return;
            }
            string preview = string.Join("\n", changes.Take(25)) + (changes.Count > 25 ? $"\n… và {changes.Count - 25} thay đổi khác" : "");
            if (!EditorUtility.DisplayDialog($"Áp config '{incoming.version}'?", preview, "Áp dụng", "Huỷ")) return;
            Apply(incoming, units);
            Debug.Log($"[Balance] Đã áp '{incoming.version}' ({changes.Count} thay đổi):\n" + string.Join("\n", changes));
        }

        /// <summary>Danh sách thay đổi dạng chữ (để xem trước / log). Không sửa gì.</summary>
        public static List<string> Diff(BalanceDto incoming, IList<UnitData> units, BalanceDto current)
        {
            var list = new List<string>();
            var byId = units.Where(u => u != null).ToDictionary(u => u.ToDef().Id);
            foreach (var u in incoming.units)
            {
                if (!byId.TryGetValue(u.id, out var data))
                {
                    list.Add($"⚠ quân '{u.id}' không có trong {UnitsFolder} – bỏ qua");
                    continue;
                }
                if (data.attack != u.attack) list.Add($"{data.displayName}: công {data.attack} → {u.attack}");
                if (data.health != u.health) list.Add($"{data.displayName}: máu {data.health} → {u.health}");
                if (!u.enabled) list.Add($"{data.displayName}: tắt khỏi pool (chỉ server áp – UnitData giữ nguyên)");
            }
            var cur = current.abilities.ToDictionary(a => a.id);
            foreach (var a in incoming.abilities)
            {
                cur.TryGetValue(a.id, out var c);
                if (c == null || c.value != a.value || c.count != a.count)
                    list.Add($"kỹ năng {a.id}: value {c?.value.ToString() ?? "?"}→{a.value}, count {c?.count.ToString() ?? "?"}→{a.count}");
            }
            var ce = current.CreateEconomy();
            var ne = incoming.CreateEconomy();
            void Eco(string name, int before, int after)
            {
                if (before != after) list.Add($"kinh tế {name}: {before} → {after}");
            }
            Eco("giá quân", ce.UnitCost, ne.UnitCost);
            Eco("giá bán", ce.SellValue, ne.SellValue);
            Eco("reroll", ce.RerollCost, ne.RerollCost);
            Eco("đồ ăn", ce.FoodCost, ne.FoodCost);
            Eco("vàng mỗi vòng", ce.GoldPerRound, ne.GoldPerRound);
            if (!ce.LossDamage.SequenceEqual(ne.LossDamage))
                list.Add($"kinh tế mất máu: {string.Join("/", ce.LossDamage)} → {string.Join("/", ne.LossDamage)}");
            return list;
        }

        private static void Apply(BalanceDto incoming, IList<UnitData> units)
        {
            var byId = units.Where(u => u != null).ToDictionary(u => u.ToDef().Id);
            var touched = incoming.units.Where(u => byId.ContainsKey(u.id)).Select(u => byId[u.id]).Distinct().ToArray();
            Undo.RecordObjects(touched, "Áp config cân bằng " + incoming.version);
            foreach (var u in incoming.units)
            {
                if (!byId.TryGetValue(u.id, out var data)) continue;
                if (data.attack == u.attack && data.health == u.health) continue;
                data.attack = u.attack;
                data.health = u.health;
                EditorUtility.SetDirty(data);
            }
            AssetDatabase.SaveAssets();

            // balance.json = toàn bộ config đã áp (kể cả công/máu, khớp UnitData) – server đọc làm bản mặc định.
            Directory.CreateDirectory(Path.GetDirectoryName(BalanceAssetPath));
            File.WriteAllText(BalanceAssetPath, ToConfigJson(incoming.version, units, incoming), new UTF8Encoding(false));
            AssetDatabase.ImportAsset(BalanceAssetPath);
        }

        /// <summary>Kỹ năng + kinh tế đang dùng: balance.json nếu có, không thì mặc định trong code.</summary>
        public static BalanceDto CurrentBalance()
        {
            if (File.Exists(BalanceAssetPath))
            {
                try { return BalanceDto.FromConfigJson(File.ReadAllText(BalanceAssetPath)); }
                catch (System.FormatException e) { Debug.LogWarning("[Balance] balance.json lỗi, dùng mặc định: " + e.Message); }
            }
            var defaults = AbilityRegistry.CreateDefault();
            var eco = new Economy();
            return new BalanceDto
            {
                version = "default",
                abilities = defaults.All.OrderBy(a => a.Id, System.StringComparer.Ordinal)
                    .Select(a => new AbilityParamDto { id = a.Id, value = a.Value, count = a.Count }).ToArray(),
                economy = new EconomyDto
                {
                    unitCost = eco.UnitCost, sellValue = eco.SellValue, rerollCost = eco.RerollCost,
                    foodCost = eco.FoodCost, goldPerRound = eco.GoldPerRound, lossDamage = eco.LossDamage,
                },
            };
        }

        private static List<UnitData> LoadUnits() =>
            AssetDatabase.FindAssets("t:UnitData", new[] { UnitsFolder })
                .Select(g => AssetDatabase.LoadAssetAtPath<UnitData>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(u => u != null && !string.IsNullOrEmpty(u.id))
                .OrderBy(u => u.id, System.StringComparer.Ordinal)
                .ToList();

        /// <summary>Định dạng config của BalanceSim (Tools/Balance/BalanceSim/BalanceConfig.cs) – đọc được bằng BalanceDto.FromConfigJson.</summary>
        public static string ToConfigJson(string version, IList<UnitData> units, BalanceDto balance)
        {
            var enabled = balance.units.ToDictionary(u => u.id, u => u.enabled);
            var eco = balance.CreateEconomy();
            var sb = new StringBuilder();
            sb.Append("{\n  \"version\": ").Append(Q(version)).Append(",\n");
            sb.Append("  \"economy\": {\n");
            sb.Append("    \"unitCost\": ").Append(eco.UnitCost).Append(",\n");
            sb.Append("    \"sellValue\": ").Append(eco.SellValue).Append(",\n");
            sb.Append("    \"rerollCost\": ").Append(eco.RerollCost).Append(",\n");
            sb.Append("    \"foodCost\": ").Append(eco.FoodCost).Append(",\n");
            sb.Append("    \"goldPerRound\": ").Append(eco.GoldPerRound).Append(",\n");
            sb.Append("    \"lossDamage\": [").Append(string.Join(", ", eco.LossDamage)).Append("]\n  },\n");
            sb.Append("  \"units\": [");
            bool first = true;
            // Công/máu luôn lấy từ UnitData (nguồn sự thật trong Unity); balance chỉ góp cờ enabled + kỹ năng + kinh tế.
            foreach (var u in units)
            {
                var d = u.ToDef();
                sb.Append(first ? "\n" : ",\n");
                first = false;
                sb.Append("    { \"id\": ").Append(Q(d.Id)).Append(", \"name\": ").Append(Q(d.Name))
                  .Append(", \"attack\": ").Append(u.attack).Append(", \"health\": ").Append(u.health)
                  .Append(", \"tier\": ").Append(u.tier).Append(", \"ability\": ").Append(Q(u.abilityId ?? ""))
                  .Append(", \"zodiac\": ").Append(u.zodiac ? "true" : "false")
                  .Append(", \"enabled\": ").Append(!enabled.TryGetValue(d.Id, out var en) || en ? "true" : "false")
                  .Append(", \"locked\": false }");
            }
            sb.Append("\n  ],\n  \"abilities\": {");
            first = true;
            foreach (var a in balance.abilities.OrderBy(a => a.id, System.StringComparer.Ordinal))
            {
                sb.Append(first ? "\n" : ",\n");
                first = false;
                sb.Append("    ").Append(Q(a.id)).Append(": { \"value\": ").Append(a.value.ToString(CultureInfo.InvariantCulture))
                  .Append(", \"count\": ").Append(a.count.ToString(CultureInfo.InvariantCulture)).Append(", \"locked\": false }");
            }
            sb.Append("\n  }\n}\n");
            return sb.ToString();
        }

        private static string Q(string s)
        {
            var sb = new StringBuilder("\"");
            foreach (char c in s ?? "")
            {
                if (c == '"' || c == '\\') sb.Append('\\').Append(c);
                else if (c < 0x20) sb.Append("\\u").Append(((int)c).ToString("x4"));
                else sb.Append(c);
            }
            return sb.Append('"').ToString();
        }
    }
}
