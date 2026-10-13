using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Game.Logic;

namespace Game.Net
{
    /// <summary>
    /// Bản cân bằng áp lên dữ liệu gốc: chỉ số quân, tham số kỹ năng, kinh tế. Server gửi xuống client khi vào phòng
    /// (tin "balance") để client dự đoán shop và mô phỏng lại trận giống hệt server – không cần cập nhật app.
    /// File trên đĩa dùng đúng định dạng config của BalanceSim (<c>Tools/Balance/configs/*.json</c>), đọc bằng <see cref="FromConfigJson"/>.
    /// </summary>
    [Serializable]
    public class BalanceDto
    {
        public string version = "";
        /// <summary>Nhánh A/B ("a", "b"...) – server gán theo phòng, telemetry ghi lại.</summary>
        public string variant = "";
        public UnitStatDto[] units = new UnitStatDto[0];
        public AbilityParamDto[] abilities = new AbilityParamDto[0];
        /// <summary>Null/không có = giữ kinh tế mặc định.</summary>
        public EconomyDto economy;

        public bool IsEmpty => units.Length == 0 && abilities.Length == 0 && (economy == null || economy.goldPerRound == 0);

        /// <summary>Thay UnitDef trong từ điển bằng bản đã đổi công/máu (giữ nguyên id, tier, kỹ năng). Trả số quân đã đổi.</summary>
        public int ApplyDefs(IDictionary<string, UnitDef> defs)
        {
            int n = 0;
            foreach (var u in units)
            {
                if (u == null || !defs.TryGetValue(u.id, out var d)) continue;
                if (d.Attack == u.attack && d.Health == u.health) continue;
                defs[u.id] = new UnitDef(d.Id, d.Name, u.attack, u.health, d.Tier, d.AbilityId, d.IsZodiac);
                n++;
            }
            return n;
        }

        /// <summary>Danh sách quân mới (cho Match/ShopLogic) – quân bị tắt (enabled=false) bị bỏ khỏi pool.</summary>
        public List<UnitDef> ApplyDefs(IEnumerable<UnitDef> defs)
        {
            var byId = new Dictionary<string, UnitStatDto>();
            foreach (var u in units) if (u != null) byId[u.id] = u;
            var list = new List<UnitDef>();
            foreach (var d in defs)
            {
                if (!byId.TryGetValue(d.Id, out var u)) list.Add(d);
                else if (u.enabled) list.Add(new UnitDef(d.Id, d.Name, u.attack, u.health, d.Tier, d.AbilityId, d.IsZodiac));
            }
            return list;
        }

        /// <summary>Đặt Value/Count cho kỹ năng có trong bản cân bằng; kỹ năng khác trở về mặc định.</summary>
        public void ApplyAbilities(AbilityRegistry registry)
        {
            var defaults = AbilityRegistry.CreateDefault();
            foreach (var a in registry.All)
            {
                var d = defaults.Get(a.Id);
                if (d == null) continue;
                a.Value = d.Value;
                a.Count = d.Count;
            }
            foreach (var p in abilities)
            {
                var a = p == null ? null : registry.Get(p.id);
                if (a == null) continue;
                a.Value = p.value;
                a.Count = p.count;
            }
        }

        public Economy CreateEconomy()
        {
            var e = new Economy();
            // JsonUtility không giữ null cho object lồng nhau: thiếu "economy" → EconomyDto toàn 0 → coi như mặc định.
            if (economy == null || (economy.unitCost == 0 && economy.goldPerRound == 0)) return e;
            e.UnitCost = economy.unitCost;
            e.SellValue = economy.sellValue;
            e.RerollCost = economy.rerollCost;
            e.FoodCost = economy.foodCost;
            e.GoldPerRound = economy.goldPerRound;
            if (economy.lossDamage != null && economy.lossDamage.Length > 0) e.LossDamage = (int[])economy.lossDamage.Clone();
            return e;
        }

        /// <summary>Băm nội dung (không gồm version/variant) – hai bản cân bằng giống số thì cùng mã.</summary>
        public string Hash()
        {
            var parts = new List<string>();
            foreach (var u in units) if (u != null) parts.Add("u:" + u.id + ":" + u.attack + ":" + u.health + ":" + (u.enabled ? 1 : 0));
            foreach (var a in abilities) if (a != null) parts.Add("a:" + a.id + ":" + a.value + ":" + a.count);
            if (economy != null)
                parts.Add("e:" + economy.unitCost + ":" + economy.sellValue + ":" + economy.rerollCost + ":" + economy.foodCost + ":" +
                          economy.goldPerRound + ":" + string.Join(",", economy.lossDamage ?? new int[0]));
            parts.Sort(string.CompareOrdinal);
            ulong h = 14695981039346656037UL;
            foreach (byte c in Encoding.UTF8.GetBytes(string.Join("|", parts)))
            {
                h ^= c;
                h *= 1099511628211UL;
            }
            return h.ToString("x16");
        }

        /// <summary>
        /// Đọc file config của BalanceSim: <c>{ version, economy{unitCost..lossDamage[]}, units[{id,attack,health,enabled}],
        /// abilities{ id: {value,count} } }</c>. Trường thiếu = giữ mặc định. Lỗi định dạng → FormatException.
        /// </summary>
        public static BalanceDto FromConfigJson(string json)
        {
            if (!(MiniJson.Parse(json) is Dictionary<string, object> root)) throw new FormatException("Config cân bằng phải là object JSON.");
            var dto = new BalanceDto { version = Str(root, "version") };

            if (root.TryGetValue("units", out var unitsObj) && unitsObj is List<object> unitList)
            {
                var list = new List<UnitStatDto>();
                foreach (var o in unitList)
                {
                    if (!(o is Dictionary<string, object> u)) continue;
                    string id = Str(u, "id");
                    if (id.Length == 0) continue;
                    list.Add(new UnitStatDto
                    {
                        id = id, attack = Int(u, "attack", 1), health = Int(u, "health", 1),
                        enabled = !u.TryGetValue("enabled", out var en) || !(en is bool b) || b,
                    });
                }
                dto.units = list.ToArray();
            }

            if (root.TryGetValue("abilities", out var abObj))
            {
                var list = new List<AbilityParamDto>();
                if (abObj is Dictionary<string, object> map)
                {
                    foreach (var kv in map)
                        if (kv.Value is Dictionary<string, object> a)
                            list.Add(new AbilityParamDto { id = kv.Key, value = Int(a, "value", 0), count = Int(a, "count", 0) });
                }
                else if (abObj is List<object> arr) // dạng mảng (giống tin "balance") cũng nhận
                {
                    foreach (var o in arr)
                        if (o is Dictionary<string, object> a)
                            list.Add(new AbilityParamDto { id = Str(a, "id"), value = Int(a, "value", 0), count = Int(a, "count", 0) });
                }
                list.Sort((x, y) => string.CompareOrdinal(x.id, y.id));
                dto.abilities = list.ToArray();
            }

            if (root.TryGetValue("economy", out var ecoObj) && ecoObj is Dictionary<string, object> eco)
            {
                var def = new Economy();
                var loss = new List<int>();
                if (eco.TryGetValue("lossDamage", out var ld) && ld is List<object> ldl)
                    foreach (var x in ldl) loss.Add(Convert.ToInt32(x, CultureInfo.InvariantCulture));
                dto.economy = new EconomyDto
                {
                    unitCost = Int(eco, "unitCost", def.UnitCost),
                    sellValue = Int(eco, "sellValue", def.SellValue),
                    rerollCost = Int(eco, "rerollCost", def.RerollCost),
                    foodCost = Int(eco, "foodCost", def.FoodCost),
                    goldPerRound = Int(eco, "goldPerRound", def.GoldPerRound),
                    lossDamage = loss.Count > 0 ? loss.ToArray() : (int[])def.LossDamage.Clone(),
                };
            }
            return dto;
        }

        private static string Str(Dictionary<string, object> o, string key) =>
            o.TryGetValue(key, out var v) && v is string s ? s : "";

        private static int Int(Dictionary<string, object> o, string key, int fallback) =>
            o.TryGetValue(key, out var v) && v is double d ? (int)Math.Round(d) : fallback;
    }

    [Serializable]
    public class UnitStatDto
    {
        public string id = "";
        public int attack;
        public int health;
        public bool enabled = true;
    }

    [Serializable]
    public class AbilityParamDto
    {
        public string id = "";
        public int value;
        public int count;
    }

    [Serializable]
    public class EconomyDto
    {
        public int unitCost;
        public int sellValue;
        public int rerollCost;
        public int foodCost;
        public int goldPerRound;
        public int[] lossDamage = new int[0];
    }

    /// <summary>
    /// Bộ đọc JSON tối giản (object → Dictionary, array → List, số → double, chuỗi, bool, null).
    /// Dùng được ở Unity (JsonUtility không đọc được dictionary) lẫn server .NET.
    /// </summary>
    public static class MiniJson
    {
        public static object Parse(string json)
        {
            int i = 0;
            var v = Value(json, ref i);
            Skip(json, ref i);
            if (i != json.Length) throw new FormatException("Ký tự thừa sau JSON ở vị trí " + i);
            return v;
        }

        private static object Value(string s, ref int i)
        {
            Skip(s, ref i);
            if (i >= s.Length) throw new FormatException("JSON kết thúc đột ngột");
            char c = s[i];
            if (c == '{') return Obj(s, ref i);
            if (c == '[') return Arr(s, ref i);
            if (c == '"') return Str(s, ref i);
            if (Lit(s, ref i, "true")) return true;
            if (Lit(s, ref i, "false")) return false;
            if (Lit(s, ref i, "null")) return null;
            return Num(s, ref i);
        }

        private static Dictionary<string, object> Obj(string s, ref int i)
        {
            var d = new Dictionary<string, object>();
            i++;
            Skip(s, ref i);
            if (i < s.Length && s[i] == '}') { i++; return d; }
            while (true)
            {
                Skip(s, ref i);
                if (i >= s.Length || s[i] != '"') throw new FormatException("Cần tên trường ở vị trí " + i);
                string key = Str(s, ref i);
                Skip(s, ref i);
                if (i >= s.Length || s[i] != ':') throw new FormatException("Cần ':' ở vị trí " + i);
                i++;
                d[key] = Value(s, ref i);
                Skip(s, ref i);
                if (i < s.Length && s[i] == ',') { i++; continue; }
                if (i < s.Length && s[i] == '}') { i++; return d; }
                throw new FormatException("Cần ',' hoặc '}' ở vị trí " + i);
            }
        }

        private static List<object> Arr(string s, ref int i)
        {
            var l = new List<object>();
            i++;
            Skip(s, ref i);
            if (i < s.Length && s[i] == ']') { i++; return l; }
            while (true)
            {
                l.Add(Value(s, ref i));
                Skip(s, ref i);
                if (i < s.Length && s[i] == ',') { i++; continue; }
                if (i < s.Length && s[i] == ']') { i++; return l; }
                throw new FormatException("Cần ',' hoặc ']' ở vị trí " + i);
            }
        }

        private static string Str(string s, ref int i)
        {
            var sb = new StringBuilder();
            i++;
            while (i < s.Length)
            {
                char c = s[i++];
                if (c == '"') return sb.ToString();
                if (c != '\\') { sb.Append(c); continue; }
                if (i >= s.Length) break;
                char e = s[i++];
                switch (e)
                {
                    case 'n': sb.Append('\n'); break;
                    case 't': sb.Append('\t'); break;
                    case 'r': sb.Append('\r'); break;
                    case 'b': sb.Append('\b'); break;
                    case 'f': sb.Append('\f'); break;
                    case 'u':
                        if (i + 4 > s.Length) throw new FormatException("\\u thiếu ký tự");
                        sb.Append((char)int.Parse(s.Substring(i, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture));
                        i += 4;
                        break;
                    default: sb.Append(e); break; // \" \\ \/
                }
            }
            throw new FormatException("Chuỗi chưa đóng");
        }

        private static double Num(string s, ref int i)
        {
            int start = i;
            while (i < s.Length && "+-0123456789.eE".IndexOf(s[i]) >= 0) i++;
            if (start == i) throw new FormatException("Giá trị không hợp lệ ở vị trí " + start);
            return double.Parse(s.Substring(start, i - start), NumberStyles.Float, CultureInfo.InvariantCulture);
        }

        private static bool Lit(string s, ref int i, string word)
        {
            if (string.CompareOrdinal(s, i, word, 0, word.Length) != 0) return false;
            i += word.Length;
            return true;
        }

        private static void Skip(string s, ref int i)
        {
            while (i < s.Length && char.IsWhiteSpace(s[i])) i++;
        }
    }
}
