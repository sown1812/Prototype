using System.Collections.Generic;

namespace Game.Logic.Tft
{
    /// <summary>Vai trò dùng cho AI tướng: Hộ Vệ/Đấu Sĩ = Tank, Xạ Thủ/Pháp Sư = Ranged.</summary>
    public enum Role { Tank, Ranged, Assassin, Support }

    public enum TraitKind { Origin, Class }

    /// <summary>Tướng (bất biến). Chỉ số ở mức 1★; tốc đánh tính bằng đòn/giây × 100.</summary>
    public sealed class ChampionDef
    {
        public string Id { get; }
        public int Cost { get; }
        /// <summary>[0] = tộc, [1] = hệ.</summary>
        public IReadOnlyList<string> TraitIds { get; }
        public int MaxHp { get; }
        public int Attack { get; }
        public int AbilityPower { get; }
        public int AttackSpeed { get; }
        public int Armor { get; }
        public int MagicResist { get; }
        public int Range { get; }
        public int ManaStart { get; }
        public int ManaMax { get; }
        public string AbilityId { get; }
        public Role Role { get; }

        public ChampionDef(string id, int cost, string origin, string cls, int maxHp, int attack, int abilityPower,
            int attackSpeed, int armor, int magicResist, int range, int manaStart, int manaMax, string abilityId, Role role)
        {
            Id = id;
            Cost = cost;
            TraitIds = new[] { origin, cls };
            MaxHp = maxHp;
            Attack = attack;
            AbilityPower = abilityPower;
            AttackSpeed = attackSpeed;
            Armor = armor;
            MagicResist = magicResist;
            Range = range;
            ManaStart = manaStart;
            ManaMax = manaMax;
            AbilityId = abilityId;
            Role = role;
        }

        public bool HasTrait(string traitId) => TraitIds[0] == traitId || TraitIds[1] == traitId;
        public override string ToString() => Id;
    }

    public sealed class TraitDef
    {
        public string Id { get; }
        public TraitKind Kind { get; }
        /// <summary>Các mốc kích hoạt tăng dần, vd [2, 4].</summary>
        public IReadOnlyList<int> Thresholds { get; }

        public TraitDef(string id, TraitKind kind, params int[] thresholds)
        {
            Id = id;
            Kind = kind;
            Thresholds = thresholds;
        }

        /// <summary>Mốc cao nhất đạt được với <paramref name="count"/> tướng khác nhau, 0 nếu chưa kích hoạt.</summary>
        public int ActiveThreshold(int count)
        {
            int best = 0;
            foreach (int t in Thresholds) if (count >= t) best = t;
            return best;
        }

        public override string ToString() => Id;
    }

    /// <summary>Trang bị. Đồ ghép có RecipeA/RecipeB là id hai thành phần và chỉ số = tổng hai thành phần.</summary>
    public sealed class ItemDef
    {
        public string Id { get; }
        public bool IsComponent { get; }
        public string RecipeA { get; }
        public string RecipeB { get; }
        public int Attack { get; }
        public int AbilityPower { get; }
        public int AttackSpeedPct { get; }
        public int Armor { get; }
        public int MagicResist { get; }
        public int ManaStart { get; }

        public ItemDef(string id, bool isComponent, string recipeA, string recipeB, int attack, int abilityPower,
            int attackSpeedPct, int armor, int magicResist, int manaStart)
        {
            Id = id;
            IsComponent = isComponent;
            RecipeA = recipeA ?? "";
            RecipeB = recipeB ?? "";
            Attack = attack;
            AbilityPower = abilityPower;
            AttackSpeedPct = attackSpeedPct;
            Armor = armor;
            MagicResist = magicResist;
            ManaStart = manaStart;
        }

        public override string ToString() => Id;
    }

    /// <summary>Quái vòng PvE.</summary>
    public sealed class CreepDef
    {
        public string Id { get; }
        public int MaxHp { get; }
        public int Attack { get; }
        public int AttackSpeed { get; }
        public int Armor { get; }
        public int MagicResist { get; }
        public int Range { get; }

        public CreepDef(string id, int maxHp, int attack, int attackSpeed, int armor, int magicResist, int range)
        {
            Id = id;
            MaxHp = maxHp;
            Attack = attack;
            AttackSpeed = attackSpeed;
            Armor = armor;
            MagicResist = magicResist;
            Range = range;
        }

        public override string ToString() => Id;
    }
}
