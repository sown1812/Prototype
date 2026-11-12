using System.Collections.Generic;

namespace Game.Logic.Tft
{
    /// <summary>Cách đọc một số hiệu ứng.</summary>
    public enum ValueKind
    {
        /// <summary>Sát thương/hồi máu/khiên phép: nhân Sức mạnh phép (AP/100) của tướng.</summary>
        Magic,
        /// <summary>% Công của tướng.</summary>
        AttackPct,
        /// <summary>Thời gian (ms).</summary>
        DurationMs,
        /// <summary>Phần trăm (tốc đánh, giảm sát thương, hồi máu theo máu tối đa…).</summary>
        Percent,
        /// <summary>Số thường: giáp, kháng phép, năng lượng, số đòn, số ô, khiên cố định…</summary>
        Flat,
    }

    /// <summary>
    /// Một số của hiệu ứng theo bậc: kỹ năng 1★/2★/3★, tộc/hệ mốc 2/mốc 4 (bậc 1/2), trang bị một bậc.
    /// <see cref="Key"/> là tên tham số cố định để View chèn vào mô tả (vd "damage" → "{damage}").
    /// </summary>
    public sealed class EffectValue
    {
        public string Key { get; }
        public ValueKind Kind { get; }
        public IReadOnlyList<int> Values { get; }

        public EffectValue(string key, ValueKind kind, params int[] values)
        {
            Key = key;
            Kind = kind;
            Values = values;
        }

        /// <summary>Giá trị ở bậc <paramref name="level"/> (1-based; ngoài khoảng thì kẹp về bậc gần nhất).</summary>
        public int At(int level) => Values[level < 1 ? 0 : level > Values.Count ? Values.Count - 1 : level - 1];

        /// <summary>Số thực tế cho một tướng: Magic nhân AP/100, AttackPct ra sát thương theo Công; loại khác giữ nguyên.</summary>
        public int Effective(int level, int abilityPower, int attack) =>
            Kind == ValueKind.Magic ? At(level) * abilityPower / 100
            : Kind == ValueKind.AttackPct ? attack * At(level) / 100
            : At(level);
    }

    /// <summary>Tra số trong một bảng theo id hiệu ứng + khoá.</summary>
    public abstract class EffectTable
    {
        private static readonly EffectValue[] None = new EffectValue[0];
        private readonly Dictionary<string, EffectValue[]> _byId = new Dictionary<string, EffectValue[]>();
        private readonly Dictionary<string, EffectValue> _byKey = new Dictionary<string, EffectValue>();

        protected void Add(string id, params EffectValue[] values)
        {
            _byId[id] = values;
            foreach (var v in values) _byKey[id + "/" + v.Key] = v;
        }

        /// <summary>Mọi số của hiệu ứng theo thứ tự khai báo (rỗng nếu không có).</summary>
        public IReadOnlyList<EffectValue> For(string id) => id != null && _byId.TryGetValue(id, out var v) ? v : None;

        public EffectValue Find(string id, string key) => _byKey.TryGetValue(id + "/" + key, out var v) ? v : null;

        /// <summary>Số ở bậc <paramref name="level"/>; khoá không có là lỗi lập trình (bảng và code luật lệch nhau).</summary>
        public int Get(string id, string key, int level) =>
            _byKey.TryGetValue(id + "/" + key, out var v) ? v.At(level) : throw new KeyNotFoundException(id + "/" + key);

        /// <summary>Mọi id hiệu ứng theo thứ tự khai báo.</summary>
        public IEnumerable<string> Ids => _byId.Keys;

        /// <summary>Chép toàn bộ bảng <paramref name="src"/> (mảng riêng, để <see cref="Set"/> trên bản chép không đụng bản gốc).</summary>
        protected void CopyFrom(EffectTable src)
        {
            foreach (var kv in src._byId) Add(kv.Key, (EffectValue[])kv.Value.Clone());
        }

        /// <summary>
        /// Thay số của một khoá (giữ nguyên loại). <paramref name="values"/> có 1 phần tử (áp cho mọi bậc) hoặc đúng số bậc của khoá.
        /// Chỉ gọi trên bản chép (<c>CatalogOverrides</c>), không gọi trên bảng <c>Default</c>.
        /// </summary>
        internal void Set(string id, string key, IReadOnlyList<int> values)
        {
            if (!_byKey.TryGetValue(id + "/" + key, out var old)) throw new KeyNotFoundException(id + "/" + key);
            int n = old.Values.Count;
            if (values == null || (values.Count != 1 && values.Count != n))
                throw new System.ArgumentException(id + "/" + key + ": cần 1 hoặc " + n + " số");
            var arr = new int[n];
            for (int i = 0; i < n; i++) arr[i] = values.Count == 1 ? values[0] : values[i];
            var v = new EffectValue(key, old.Kind, arr);
            var list = _byId[id];
            for (int i = 0; i < list.Length; i++) if (list[i].Key == key) list[i] = v;
            _byKey[id + "/" + key] = v;
        }
    }

    /// <summary>
    /// Số của 30 kỹ năng (1★/2★/3★) – nguồn duy nhất cho <c>AbilityBook</c> và cho mô tả kỹ năng ở View.
    /// Khoá dùng chung: damage, heal, shield (Magic hoặc AttackPct), stun_ms, duration_ms, hits, radius, …
    /// </summary>
    public sealed class AbilityNumbers : EffectTable
    {
        public static readonly AbilityNumbers Default = new AbilityNumbers();

        private AbilityNumbers(AbilityNumbers src) { CopyFrom(src); }

        /// <summary>Bản chép độc lập để ghi đè số (xem <c>CatalogOverrides</c>).</summary>
        public AbilityNumbers Clone() => new AbilityNumbers(this);

        private static EffectValue V(string key, ValueKind kind, params int[] v) => new EffectValue(key, kind, v.Length == 1 ? new[] { v[0], v[0], v[0] } : v);

        private AbilityNumbers()
        {
            // Vương Quốc
            Add("shield_knight", V("shield", ValueKind.Magic, 250, 350, 500), V("shield_ms", ValueKind.DurationMs, 4000), V("taunt_ms", ValueKind.DurationMs, 2000));
            Add("royal_archer", V("damage", ValueKind.AttackPct, 70, 80, 95), V("hits", ValueKind.Flat, 3));
            Add("court_mage", V("damage", ValueKind.Magic, 210, 315, 500), V("radius", ValueKind.Flat, 1));
            Add("gladiator", V("damage", ValueKind.AttackPct, 180), V("stun_ms", ValueKind.DurationMs, 1500, 1750, 2000));
            Add("high_priestess", V("heal", ValueKind.Magic, 200, 300, 500), V("targets", ValueKind.Flat, 3));
            // Rừng Thiêng
            Add("sprite", V("heal", ValueKind.Magic, 150, 225, 350), V("shield", ValueKind.Magic, 100, 150, 250), V("shield_ms", ValueKind.DurationMs, 3000));
            Add("elf_ranger", V("damage", ValueKind.AttackPct, 160, 190, 240));
            Add("treant", V("heal", ValueKind.Magic, 200, 300, 450), V("reduction", ValueKind.Percent, 30), V("duration_ms", ValueKind.DurationMs, 3000));
            Add("night_blade", V("damage", ValueKind.AttackPct, 120, 140, 170), V("hits", ValueKind.Flat, 2));
            Add("archdruid", V("damage", ValueKind.Magic, 250, 375, 800), V("stun_ms", ValueKind.DurationMs, 1250), V("radius", ValueKind.Flat, 2));
            // Tử Linh
            Add("skeleton", V("damage", ValueKind.AttackPct, 150, 170, 200), V("lifesteal", ValueKind.Percent, 50));
            Add("bone_archer", V("burn", ValueKind.Magic, 40, 60, 90), V("duration_ms", ValueKind.DurationMs, 4000));
            Add("vampire", V("damage", ValueKind.Magic, 180, 270, 400));
            Add("death_knight", V("damage", ValueKind.AttackPct, 130, 155, 200), V("weaken", ValueKind.Percent, 25), V("duration_ms", ValueKind.DurationMs, 3000), V("radius", ValueKind.Flat, 1));
            Add("lich", V("damage", ValueKind.Magic, 180, 270, 600), V("bounces", ValueKind.Flat, 4), V("falloff", ValueKind.Percent, 15), V("radius", ValueKind.Flat, 3));
            // Long Tộc
            Add("whelp", V("damage", ValueKind.Magic, 300, 450, 675));
            Add("drake_knight", V("shield", ValueKind.Magic, 200, 300, 450), V("stun_ms", ValueKind.DurationMs, 1000), V("shield_ms", ValueKind.DurationMs, 3000));
            Add("dragonborn", V("damage", ValueKind.Magic, 80, 120, 180), V("hits", ValueKind.Flat, 3));
            Add("shadow_drake", V("damage", ValueKind.AttackPct, 250, 280, 330));
            Add("elder_dragon", V("heal", ValueKind.Magic, 150, 225, 600), V("magic_resist", ValueKind.Flat, 40), V("duration_ms", ValueKind.DurationMs, 4000));
            // Thú Nhân
            Add("panther", V("damage", ValueKind.AttackPct, 150, 175, 210));
            Add("werewolf", V("attack_speed", ValueKind.Percent, 60, 75, 100), V("lifesteal", ValueKind.Percent, 25), V("duration_ms", ValueKind.DurationMs, 4000));
            Add("fox_archer", V("damage", ValueKind.AttackPct, 120, 140, 170), V("radius", ValueKind.Flat, 1));
            Add("shaman", V("attack_speed", ValueKind.Percent, 60, 80, 110), V("duration_ms", ValueKind.DurationMs, 4000), V("radius", ValueKind.Flat, 2));
            Add("lion_king", V("damage", ValueKind.Magic, 100, 150, 400), V("stun_ms", ValueKind.DurationMs, 1250, 1750, 3000), V("armor", ValueKind.Flat, 20),
                V("duration_ms", ValueKind.DurationMs, 4000), V("radius", ValueKind.Flat, 2));
            // Người Lùn
            Add("dwarf_guard", V("reduction", ValueKind.Percent, 50), V("duration_ms", ValueKind.DurationMs, 2000, 2500, 3000));
            Add("saboteur", V("damage", ValueKind.Magic, 200, 300, 450), V("radius", ValueKind.Flat, 1));
            Add("rune_priest", V("shield", ValueKind.Magic, 200, 300, 450), V("targets", ValueKind.Flat, 2), V("shield_ms", ValueKind.DurationMs, 4000));
            Add("runesmith", V("damage", ValueKind.Magic, 220, 330, 700));
            Add("gunner", V("damage", ValueKind.Magic, 300, 450, 1500), V("radius", ValueKind.Flat, 1));
        }
    }

    /// <summary>
    /// Số của 12 tộc/hệ: bậc 1 = mốc 2, bậc 2 = mốc 4 (bậc 0 = chưa kích hoạt, mọi số = 0). Nguồn duy nhất cho <c>TraitEffects</c>
    /// và bảng tộc/hệ ở View. Hậu tố khoá: "_self" = chỉ tướng thuộc tộc/hệ, "_team" = cả đội, "_enemy" = đội địch.
    /// </summary>
    public sealed class TraitNumbers : EffectTable
    {
        public static readonly TraitNumbers Default = new TraitNumbers();

        private TraitNumbers(TraitNumbers src) { CopyFrom(src); }

        /// <summary>Bản chép độc lập để ghi đè số (xem <c>CatalogOverrides</c>).</summary>
        public TraitNumbers Clone() => new TraitNumbers(this);

        private static EffectValue V(string key, ValueKind kind, int tier1, int tier2) => new EffectValue(key, kind, tier1, tier2);

        private TraitNumbers()
        {
            Add("kingdom", V("health_self", ValueKind.Percent, 20, 20), V("health_team", ValueKind.Percent, 0, 20));
            Add("sylvan", V("regen_self", ValueKind.Percent, 2, 3), V("regen_team", ValueKind.Percent, 0, 1));
            Add("undead", V("shred_enemy", ValueKind.Flat, 10, 20));
            Add("dragonkin", V("magic_resist_self", ValueKind.Flat, 25, 60), V("ability_power_self", ValueKind.Flat, 15, 40));
            Add("beastfolk", V("attack_speed_self", ValueKind.Percent, 20, 45), V("attack_speed_team", ValueKind.Percent, 0, 35));
            Add("dwarf", V("shield_self", ValueKind.Flat, 250, 350));
            Add("guardian", V("armor_self", ValueKind.Flat, 25, 40), V("armor_team", ValueKind.Flat, 0, 10));
            Add("brawler", V("health_self", ValueKind.Percent, 30, 70));
            Add("ranger", V("attack_speed_step_self", ValueKind.Percent, 10, 25), V("step_ms", ValueKind.DurationMs, 3000, 3000));
            Add("mage", V("ability_power_self", ValueKind.Flat, 25, 60));
            Add("assassin", V("crit_chance_self", ValueKind.Percent, 20, 25), V("crit_damage_self", ValueKind.Percent, 0, 10));
            Add("mystic", V("magic_resist_team", ValueKind.Flat, 20, 45), V("mana_per_second_team", ValueKind.Flat, 0, 4));
        }

        /// <summary>Số ở bậc 0..2 (0 = chưa kích hoạt → 0).</summary>
        public int Tier(string traitId, string key, int tier) => tier <= 0 ? 0 : Get(traitId, key, tier);
    }

    /// <summary>Số của hiệu ứng trang bị ghép (chỉ số cộng thẳng nằm ở <see cref="ItemDef"/>). Một bậc.</summary>
    public sealed class ItemNumbers : EffectTable
    {
        public static readonly ItemNumbers Default = new ItemNumbers();

        private ItemNumbers(ItemNumbers src) { CopyFrom(src); }

        /// <summary>Bản chép độc lập để ghi đè số (xem <c>CatalogOverrides</c>).</summary>
        public ItemNumbers Clone() => new ItemNumbers(this);

        private static EffectValue V(string key, ValueKind kind, int value) => new EffectValue(key, kind, value);

        private ItemNumbers()
        {
            Add("greatblade", V("damage_dealt", ValueKind.Percent, 20));
            Add("windblade", V("attack_speed_per_hit", ValueKind.Percent, 5));
            Add("spellblade", V("lifesteal", ValueKind.Percent, 20));
            Add("mana_edge", V("mana_per_attack", ValueKind.Flat, 5));
            Add("guardian_sword", V("threshold", ValueKind.Percent, 40), V("shield_max_hp", ValueKind.Percent, 25), V("shield_ms", ValueKind.DurationMs, 5000));
            Add("stormbow", V("splash", ValueKind.Percent, 50), V("radius", ValueKind.Flat, 2));
            Add("arcane_crossbow", V("magic_on_hit", ValueKind.Flat, 30));
            Add("swift_charm", V("attack_speed", ValueKind.Percent, 30), V("duration_ms", ValueKind.DurationMs, 3000));
            Add("thorn_mail", V("reflect", ValueKind.Flat, 20));
            Add("wizard_hat", V("ability_power", ValueKind.Flat, 20));
            Add("scepter", V("mana_on_cast", ValueKind.Flat, 15));
            Add("flame_cloak", V("burn_per_second", ValueKind.Flat, 25), V("radius", ValueKind.Flat, 1));
            Add("amulet", V("shield", ValueKind.Flat, 300), V("cc_immune_ms", ValueKind.DurationMs, 4000));
            Add("steel_shield", V("reduction", ValueKind.Percent, 10));
        }

        public int Value(string itemId, string key) => Get(itemId, key, 1);
    }
}
