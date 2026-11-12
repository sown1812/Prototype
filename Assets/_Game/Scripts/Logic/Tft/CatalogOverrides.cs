using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Game.Logic.Tft
{
    /// <summary>
    /// Ghi đè tham số số học lên một <see cref="TftCatalog"/> mà không sửa bản gốc (AUTO_BALANCE.md, adapter TFT).
    /// Mỗi tham số có một đường dẫn:
    /// <list type="bullet">
    /// <item><c>ability/&lt;abilityId&gt;/&lt;key&gt;</c>, <c>trait/&lt;traitId&gt;/&lt;key&gt;</c>, <c>item/&lt;itemId&gt;/&lt;key&gt;</c> – bảng số hiệu ứng;
    /// giá trị là 1 số (mọi bậc) hoặc mảng đúng số bậc (kỹ năng 3, tộc/hệ 2, trang bị 1).</item>
    /// <item><c>champion/&lt;id&gt;/&lt;stat&gt;</c> – <see cref="ChampionStats"/>; <c>item_stat/&lt;id&gt;/&lt;stat&gt;</c> – <see cref="ItemStats"/>;
    /// <c>creep/&lt;id&gt;/&lt;stat&gt;</c> – <see cref="CreepStats"/>. Một số.</item>
    /// </list>
    /// JSON: object phẳng <c>{"ability/court_mage/damage": [230, 345, 550], "champion/gladiator/max_hp": 700}</c>
    /// hoặc lồng nhau <c>{"ability": {"court_mage": {"damage": 230}}}</c> (các tầng nối bằng "/"). Đường dẫn sai là lỗi, không bỏ qua.
    /// </summary>
    public static class CatalogOverrides
    {
        public static readonly string[] ChampionStats =
            { "cost", "max_hp", "attack", "ability_power", "attack_speed", "armor", "magic_resist", "range", "mana_start", "mana_max" };
        public static readonly string[] ItemStats = { "attack", "ability_power", "attack_speed", "armor", "magic_resist", "mana" };
        public static readonly string[] CreepStats = { "max_hp", "attack", "attack_speed", "armor", "magic_resist", "range" };

        /// <summary>Catalog mới = <paramref name="baseCatalog"/> + ghi đè từ JSON. JSON rỗng/null → trả lại chính bản gốc.</summary>
        public static TftCatalog Apply(TftCatalog baseCatalog, string json) =>
            string.IsNullOrWhiteSpace(json) ? baseCatalog : Apply(baseCatalog, Parse(json));

        /// <summary>Catalog mới = <paramref name="baseCatalog"/> + ghi đè. Bản gốc (và các bảng <c>*.Default</c>) không đổi.</summary>
        public static TftCatalog Apply(TftCatalog baseCatalog, IReadOnlyDictionary<string, int[]> overrides)
        {
            if (baseCatalog == null) throw new ArgumentNullException(nameof(baseCatalog));
            if (overrides == null || overrides.Count == 0) return baseCatalog;

            AbilityNumbers abilities = null;
            TraitNumbers traitNumbers = null;
            ItemNumbers itemNumbers = null;
            var champ = new Dictionary<string, Dictionary<string, int>>();
            var item = new Dictionary<string, Dictionary<string, int>>();
            var creep = new Dictionary<string, Dictionary<string, int>>();

            foreach (var kv in overrides)
            {
                var parts = kv.Key.Split('/');
                if (parts.Length != 3) throw new ArgumentException("Đường dẫn phải có dạng <nhóm>/<id>/<khoá>: " + kv.Key);
                string group = parts[0], id = parts[1], key = parts[2];
                var values = kv.Value;
                if (values == null || values.Length == 0) throw new ArgumentException("Thiếu giá trị: " + kv.Key);
                try
                {
                    switch (group)
                    {
                        case "ability":
                            (abilities ?? (abilities = baseCatalog.AbilityNumbers.Clone())).Set(id, key, values);
                            break;
                        case "trait":
                            (traitNumbers ?? (traitNumbers = baseCatalog.TraitNumbers.Clone())).Set(id, key, values);
                            break;
                        case "item":
                            (itemNumbers ?? (itemNumbers = baseCatalog.ItemNumbers.Clone())).Set(id, key, values);
                            break;
                        case "champion":
                            Stat(champ, baseCatalog.FindChampion(id) != null, ChampionStats, id, key, values);
                            break;
                        case "item_stat":
                            Stat(item, baseCatalog.FindItem(id) != null, ItemStats, id, key, values);
                            break;
                        case "creep":
                            Stat(creep, baseCatalog.FindCreep(id) != null, CreepStats, id, key, values);
                            break;
                        default:
                            throw new ArgumentException("Nhóm không hỗ trợ: " + group);
                    }
                }
                catch (KeyNotFoundException)
                {
                    throw new ArgumentException("Không có tham số: " + kv.Key);
                }
            }

            var champions = new List<ChampionDef>();
            foreach (var d in baseCatalog.Champions)
                champions.Add(champ.TryGetValue(d.Id, out var o) ? WithStats(d, o) : d);
            var items = new List<ItemDef>();
            foreach (var d in baseCatalog.Items)
                items.Add(item.TryGetValue(d.Id, out var o) ? WithStats(d, o) : d);
            var creeps = new List<CreepDef>();
            foreach (var d in baseCatalog.Creeps)
                creeps.Add(creep.TryGetValue(d.Id, out var o) ? WithStats(d, o) : d);

            return new TftCatalog(champions, baseCatalog.Traits, items, creeps,
                abilities ?? baseCatalog.AbilityNumbers, traitNumbers ?? baseCatalog.TraitNumbers, itemNumbers ?? baseCatalog.ItemNumbers);
        }

        /// <summary>
        /// Mọi tham số ghi đè được của <paramref name="catalog"/> kèm giá trị hiện tại, theo thứ tự cố định
        /// (tướng → trang bị → quái → kỹ năng → tộc/hệ → hiệu ứng trang bị). Dùng cho <c>describe</c>/schema của adapter.
        /// </summary>
        public static IEnumerable<KeyValuePair<string, int[]>> Enumerate(TftCatalog catalog)
        {
            foreach (var d in catalog.Champions)
                foreach (var s in ChampionStats) yield return Pair("champion/" + d.Id + "/" + s, StatOf(d, s));
            foreach (var d in catalog.Items)
                foreach (var s in ItemStats) yield return Pair("item_stat/" + d.Id + "/" + s, StatOf(d, s));
            foreach (var d in catalog.Creeps)
                foreach (var s in CreepStats) yield return Pair("creep/" + d.Id + "/" + s, StatOf(d, s));
            foreach (var p in Table("ability", catalog.AbilityNumbers)) yield return p;
            foreach (var p in Table("trait", catalog.TraitNumbers)) yield return p;
            foreach (var p in Table("item", catalog.ItemNumbers)) yield return p;
        }

        private static IEnumerable<KeyValuePair<string, int[]>> Table(string group, EffectTable t)
        {
            foreach (var id in t.Ids)
                foreach (var v in t.For(id))
                {
                    var arr = new int[v.Values.Count];
                    for (int i = 0; i < arr.Length; i++) arr[i] = v.Values[i];
                    yield return new KeyValuePair<string, int[]>(group + "/" + id + "/" + v.Key, arr);
                }
        }

        private static KeyValuePair<string, int[]> Pair(string path, int value) => new KeyValuePair<string, int[]>(path, new[] { value });

        private static void Stat(Dictionary<string, Dictionary<string, int>> into, bool exists, string[] allowed, string id, string key, int[] values)
        {
            if (!exists || Array.IndexOf(allowed, key) < 0) throw new KeyNotFoundException();
            if (values.Length != 1) throw new ArgumentException(id + "/" + key + ": chỉ số gốc nhận đúng 1 số");
            if (!into.TryGetValue(id, out var d)) into[id] = d = new Dictionary<string, int>();
            d[key] = values[0];
        }

        private static int Get(Dictionary<string, int> o, string key, int fallback) => o.TryGetValue(key, out int v) ? v : fallback;

        private static int StatOf(ChampionDef d, string s)
        {
            switch (s)
            {
                case "cost": return d.Cost;
                case "max_hp": return d.MaxHp;
                case "attack": return d.Attack;
                case "ability_power": return d.AbilityPower;
                case "attack_speed": return d.AttackSpeed;
                case "armor": return d.Armor;
                case "magic_resist": return d.MagicResist;
                case "range": return d.Range;
                case "mana_start": return d.ManaStart;
                default: return d.ManaMax;
            }
        }

        private static int StatOf(ItemDef d, string s)
        {
            switch (s)
            {
                case "attack": return d.Attack;
                case "ability_power": return d.AbilityPower;
                case "attack_speed": return d.AttackSpeedPct;
                case "armor": return d.Armor;
                case "magic_resist": return d.MagicResist;
                default: return d.ManaStart;
            }
        }

        private static int StatOf(CreepDef d, string s)
        {
            switch (s)
            {
                case "max_hp": return d.MaxHp;
                case "attack": return d.Attack;
                case "attack_speed": return d.AttackSpeed;
                case "armor": return d.Armor;
                case "magic_resist": return d.MagicResist;
                default: return d.Range;
            }
        }

        private static ChampionDef WithStats(ChampionDef d, Dictionary<string, int> o) =>
            new ChampionDef(d.Id, Get(o, "cost", d.Cost), d.TraitIds[0], d.TraitIds[1],
                Get(o, "max_hp", d.MaxHp), Get(o, "attack", d.Attack), Get(o, "ability_power", d.AbilityPower),
                Get(o, "attack_speed", d.AttackSpeed), Get(o, "armor", d.Armor), Get(o, "magic_resist", d.MagicResist),
                Get(o, "range", d.Range), Get(o, "mana_start", d.ManaStart), Get(o, "mana_max", d.ManaMax), d.AbilityId, d.Role);

        private static ItemDef WithStats(ItemDef d, Dictionary<string, int> o) =>
            new ItemDef(d.Id, d.IsComponent, d.RecipeA, d.RecipeB, Get(o, "attack", d.Attack), Get(o, "ability_power", d.AbilityPower),
                Get(o, "attack_speed", d.AttackSpeedPct), Get(o, "armor", d.Armor), Get(o, "magic_resist", d.MagicResist), Get(o, "mana", d.ManaStart));

        private static CreepDef WithStats(CreepDef d, Dictionary<string, int> o) =>
            new CreepDef(d.Id, Get(o, "max_hp", d.MaxHp), Get(o, "attack", d.Attack), Get(o, "attack_speed", d.AttackSpeed),
                Get(o, "armor", d.Armor), Get(o, "magic_resist", d.MagicResist), Get(o, "range", d.Range));

        // ---------------- JSON tối giản (Logic không dùng thư viện ngoài) ----------------

        /// <summary>Đọc JSON ghi đè thành bảng đường dẫn → giá trị. Chỉ nhận object, số nguyên và mảng số nguyên.</summary>
        public static Dictionary<string, int[]> Parse(string json)
        {
            var result = new Dictionary<string, int[]>();
            int pos = 0;
            SkipWs(json, ref pos);
            ParseObject(json, ref pos, "", result);
            SkipWs(json, ref pos);
            if (pos != json.Length) throw Error(json, pos, "thừa ký tự sau JSON");
            return result;
        }

        private static void ParseObject(string s, ref int pos, string prefix, Dictionary<string, int[]> into)
        {
            Expect(s, ref pos, '{');
            SkipWs(s, ref pos);
            if (Peek(s, pos) == '}') { pos++; return; }
            while (true)
            {
                SkipWs(s, ref pos);
                string key = ParseString(s, ref pos);
                SkipWs(s, ref pos);
                Expect(s, ref pos, ':');
                SkipWs(s, ref pos);
                string path = prefix.Length == 0 ? key : prefix + "/" + key;
                char c = Peek(s, pos);
                if (c == '{') ParseObject(s, ref pos, path, into);
                else
                {
                    if (into.ContainsKey(path)) throw Error(s, pos, "trùng khoá " + path);
                    if (c == '[') into[path] = ParseArray(s, ref pos);
                    else into[path] = new[] { ParseInt(s, ref pos) };
                }
                SkipWs(s, ref pos);
                char end = Peek(s, pos);
                pos++;
                if (end == '}') return;
                if (end != ',') throw Error(s, pos - 1, "cần ',' hoặc '}'");
            }
        }

        private static int[] ParseArray(string s, ref int pos)
        {
            Expect(s, ref pos, '[');
            var list = new List<int>();
            SkipWs(s, ref pos);
            if (Peek(s, pos) == ']') { pos++; return list.ToArray(); }
            while (true)
            {
                SkipWs(s, ref pos);
                list.Add(ParseInt(s, ref pos));
                SkipWs(s, ref pos);
                char end = Peek(s, pos);
                pos++;
                if (end == ']') return list.ToArray();
                if (end != ',') throw Error(s, pos - 1, "cần ',' hoặc ']'");
            }
        }

        private static int ParseInt(string s, ref int pos)
        {
            int start = pos;
            if (Peek(s, pos) == '-') pos++;
            while (pos < s.Length && char.IsDigit(s[pos])) pos++;
            // Cho phép "12.0" (Python/numpy hay ghi số nguyên dạng thực), từ chối phần lẻ khác 0.
            int intEnd = pos;
            if (Peek(s, pos) == '.')
            {
                pos++;
                while (pos < s.Length && s[pos] == '0') pos++;
                if (pos < s.Length && char.IsDigit(s[pos])) throw Error(s, start, "chỉ nhận số nguyên");
            }
            if (intEnd == start || (intEnd == start + 1 && s[start] == '-')) throw Error(s, start, "cần số nguyên");
            if (!int.TryParse(s.Substring(start, intEnd - start), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int v))
                throw Error(s, start, "số vượt giới hạn int");
            return v;
        }

        private static string ParseString(string s, ref int pos)
        {
            Expect(s, ref pos, '"');
            var sb = new StringBuilder();
            while (pos < s.Length && s[pos] != '"')
            {
                if (s[pos] == '\\') { pos++; if (pos >= s.Length) break; }
                sb.Append(s[pos++]);
            }
            Expect(s, ref pos, '"');
            return sb.ToString();
        }

        private static void SkipWs(string s, ref int pos)
        {
            while (pos < s.Length && char.IsWhiteSpace(s[pos])) pos++;
        }

        private static char Peek(string s, int pos) => pos < s.Length ? s[pos] : '\0';

        private static void Expect(string s, ref int pos, char c)
        {
            if (Peek(s, pos) != c) throw Error(s, pos, "cần '" + c + "'");
            pos++;
        }

        private static FormatException Error(string s, int pos, string msg) =>
            new FormatException("JSON ghi đè lỗi ở vị trí " + pos + ": " + msg);
    }
}
