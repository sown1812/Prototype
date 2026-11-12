using System.Collections.Generic;

namespace Game.Logic.Tft
{
    /// <summary>
    /// Nguồn số liệu duy nhất của 30 tướng, 12 tộc/hệ, 20 trang bị, 3 quái (GAME_DESIGN_TFT.md mục 4–6).
    /// Client, server và BalanceSim đều đọc từ đây; ScriptableObject phía Data chỉ giữ id + sprite.
    /// Mỗi catalog giữ bảng số hiệu ứng riêng (kỹ năng, tộc/hệ, trang bị); engine giao tranh đọc số qua catalog của trận,
    /// nên nhiều bộ số (vd từ <see cref="CatalogOverrides"/>) chạy song song được mà không lẫn nhau.
    /// </summary>
    public sealed class TftCatalog
    {
        public IReadOnlyList<ChampionDef> Champions { get; }
        public IReadOnlyList<TraitDef> Traits { get; }
        public IReadOnlyList<ItemDef> Items { get; }
        public IReadOnlyList<CreepDef> Creeps { get; }
        /// <summary>Số kỹ năng 1★/2★/3★ của catalog này.</summary>
        public AbilityNumbers AbilityNumbers { get; }
        /// <summary>Số tộc/hệ theo mốc của catalog này.</summary>
        public TraitNumbers TraitNumbers { get; }
        /// <summary>Số hiệu ứng trang bị ghép của catalog này.</summary>
        public ItemNumbers ItemNumbers { get; }

        private readonly Dictionary<string, ChampionDef> _champions = new Dictionary<string, ChampionDef>();
        private readonly Dictionary<string, TraitDef> _traits = new Dictionary<string, TraitDef>();
        private readonly Dictionary<string, ItemDef> _items = new Dictionary<string, ItemDef>();
        private readonly Dictionary<string, CreepDef> _creeps = new Dictionary<string, CreepDef>();
        private readonly Dictionary<string, ItemDef> _recipes = new Dictionary<string, ItemDef>();

        public TftCatalog(IReadOnlyList<ChampionDef> champions, IReadOnlyList<TraitDef> traits,
            IReadOnlyList<ItemDef> items, IReadOnlyList<CreepDef> creeps,
            AbilityNumbers abilityNumbers = null, TraitNumbers traitNumbers = null, ItemNumbers itemNumbers = null)
        {
            AbilityNumbers = abilityNumbers ?? AbilityNumbers.Default;
            TraitNumbers = traitNumbers ?? TraitNumbers.Default;
            ItemNumbers = itemNumbers ?? ItemNumbers.Default;
            Champions = champions;
            Traits = traits;
            Items = items;
            Creeps = creeps;
            foreach (var c in champions) _champions[c.Id] = c;
            foreach (var t in traits) _traits[t.Id] = t;
            foreach (var i in items)
            {
                _items[i.Id] = i;
                if (!i.IsComponent) _recipes[RecipeKey(i.RecipeA, i.RecipeB)] = i;
            }
            foreach (var c in creeps) _creeps[c.Id] = c;
        }

        public ChampionDef FindChampion(string id) => id != null && _champions.TryGetValue(id, out var d) ? d : null;
        public TraitDef FindTrait(string id) => id != null && _traits.TryGetValue(id, out var d) ? d : null;
        public ItemDef FindItem(string id) => id != null && _items.TryGetValue(id, out var d) ? d : null;
        public CreepDef FindCreep(string id) => id != null && _creeps.TryGetValue(id, out var d) ? d : null;

        /// <summary>Đồ ghép từ hai thành phần (không phân biệt thứ tự), null nếu không ghép được.</summary>
        public ItemDef Combine(ItemDef a, ItemDef b)
        {
            if (a == null || b == null || !a.IsComponent || !b.IsComponent) return null;
            return _recipes.TryGetValue(RecipeKey(a.Id, b.Id), out var d) ? d : null;
        }

        private static string RecipeKey(string a, string b) => string.CompareOrdinal(a, b) <= 0 ? a + "+" + b : b + "+" + a;

        private static TftCatalog _default;
        public static TftCatalog Default => _default ?? (_default = CreateDefault());

        // ---------------- Số liệu mặc định ----------------

        /// <summary>Chỉ số gốc theo hệ ở giá 1: máu, công, tốc đánh, giáp, kháng phép, tầm, năng lượng đầu/tối đa.</summary>
        private static readonly Dictionary<string, int[]> ClassBase = new Dictionary<string, int[]>
        {
            { "guardian", new[] { 450, 68, 60, 45, 45, 1, 30, 80 } },
            { "brawler",  new[] { 520, 74, 65, 30, 30, 1, 30, 90 } },
            { "ranger",   new[] { 350, 74, 75, 20, 20, 4, 0, 60 } },
            { "mage",     new[] { 340, 47, 65, 20, 25, 4, 20, 70 } },
            { "assassin", new[] { 380, 81, 75, 25, 25, 1, 0, 50 } },
            { "mystic",   new[] { 360, 47, 65, 25, 30, 3, 30, 90 } },
        };

        private static Role RoleOf(string cls)
        {
            switch (cls)
            {
                case "guardian":
                case "brawler": return Role.Tank;
                case "assassin": return Role.Assassin;
                case "mystic": return Role.Support;
                default: return Role.Ranged;
            }
        }

        /// <summary>Máu và công tăng 15% mỗi bậc giá; tầm, giáp, năng lượng giữ theo hệ.</summary>
        private static ChampionDef Champion(string id, int cost, string origin, string cls)
        {
            var b = ClassBase[cls];
            int pct = 100 + 15 * (cost - 1);
            return new ChampionDef(id, cost, origin, cls,
                maxHp: b[0] * pct / 100, attack: b[1] * pct / 100, abilityPower: 100, attackSpeed: b[2],
                armor: b[3], magicResist: b[4], range: b[5], manaStart: b[6], manaMax: b[7],
                abilityId: id, role: RoleOf(cls));
        }

        private static ItemDef Component(string id, int ad = 0, int ap = 0, int asPct = 0, int armor = 0, int mr = 0, int mana = 0) =>
            new ItemDef(id, true, null, null, ad, ap, asPct, armor, mr, mana);

        public static TftCatalog CreateDefault()
        {
            var champions = new List<ChampionDef>
            {
                Champion("shield_knight", 1, "kingdom", "guardian"),
                Champion("royal_archer", 1, "kingdom", "ranger"),
                Champion("court_mage", 2, "kingdom", "mage"),
                Champion("gladiator", 3, "kingdom", "brawler"),
                Champion("high_priestess", 4, "kingdom", "mystic"),
                Champion("sprite", 1, "sylvan", "mystic"),
                Champion("elf_ranger", 2, "sylvan", "ranger"),
                Champion("treant", 2, "sylvan", "brawler"),
                Champion("night_blade", 3, "sylvan", "assassin"),
                Champion("archdruid", 5, "sylvan", "mage"),
                Champion("skeleton", 1, "undead", "brawler"),
                Champion("bone_archer", 2, "undead", "ranger"),
                Champion("vampire", 3, "undead", "assassin"),
                Champion("death_knight", 4, "undead", "guardian"),
                Champion("lich", 4, "undead", "mage"),
                Champion("whelp", 1, "dragonkin", "mage"),
                Champion("drake_knight", 2, "dragonkin", "guardian"),
                Champion("dragonborn", 3, "dragonkin", "brawler"),
                Champion("shadow_drake", 4, "dragonkin", "assassin"),
                Champion("elder_dragon", 5, "dragonkin", "mystic"),
                Champion("panther", 1, "beastfolk", "assassin"),
                Champion("werewolf", 2, "beastfolk", "brawler"),
                Champion("fox_archer", 3, "beastfolk", "ranger"),
                Champion("shaman", 3, "beastfolk", "mystic"),
                Champion("lion_king", 5, "beastfolk", "guardian"),
                Champion("dwarf_guard", 1, "dwarf", "guardian"),
                Champion("saboteur", 1, "dwarf", "assassin"),
                Champion("rune_priest", 2, "dwarf", "mystic"),
                Champion("runesmith", 4, "dwarf", "mage"),
                Champion("gunner", 5, "dwarf", "ranger"),
            };

            var traits = new List<TraitDef>();
            foreach (var id in new[] { "kingdom", "sylvan", "undead", "dragonkin", "beastfolk", "dwarf" })
                traits.Add(new TraitDef(id, TraitKind.Origin, 2, 4));
            foreach (var id in new[] { "guardian", "brawler", "ranger", "mage", "assassin", "mystic" })
                traits.Add(new TraitDef(id, TraitKind.Class, 2, 4));

            var components = new[]
            {
                Component("sword", ad: 10),
                Component("bow", asPct: 10),
                Component("rod", ap: 10),
                Component("flask", mana: 15),
                Component("vest", armor: 20, mr: 20),
            };
            var recipes = new[]
            {
                ("greatblade", "sword", "sword"), ("windblade", "sword", "bow"), ("spellblade", "sword", "rod"),
                ("mana_edge", "sword", "flask"), ("guardian_sword", "sword", "vest"), ("stormbow", "bow", "bow"),
                ("arcane_crossbow", "bow", "rod"), ("swift_charm", "bow", "flask"), ("thorn_mail", "bow", "vest"),
                ("wizard_hat", "rod", "rod"), ("scepter", "rod", "flask"), ("flame_cloak", "rod", "vest"),
                ("origin_gem", "flask", "flask"), ("amulet", "flask", "vest"), ("steel_shield", "vest", "vest"),
            };
            var items = new List<ItemDef>(components);
            foreach (var (id, a, b) in recipes)
            {
                ItemDef x = null, y = null;
                foreach (var c in components) { if (c.Id == a) x = c; if (c.Id == b) y = c; }
                items.Add(new ItemDef(id, false, a, b, x.Attack + y.Attack, x.AbilityPower + y.AbilityPower,
                    x.AttackSpeedPct + y.AttackSpeedPct, x.Armor + y.Armor, x.MagicResist + y.MagicResist, x.ManaStart + y.ManaStart));
            }

            var creeps = new List<CreepDef>
            {
                new CreepDef("slime", 300, 20, 60, 10, 10, 1),
                new CreepDef("dire_wolf", 500, 40, 80, 20, 20, 1),
                new CreepDef("stone_golem", 1500, 60, 50, 60, 40, 1),
            };

            return new TftCatalog(champions, traits, items, creeps);
        }
    }
}
