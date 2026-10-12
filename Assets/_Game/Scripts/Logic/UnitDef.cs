namespace Game.Logic
{
    /// <summary>Định nghĩa bất biến của một loại đơn vị.</summary>
    public sealed class UnitDef
    {
        public string Id { get; }
        public string Name { get; }
        public int Attack { get; }
        public int Health { get; }
        public int Tier { get; }
        public string AbilityId { get; }
        /// <summary>Thuộc 12 con giáp – dùng cho kỹ năng cộng hưởng con giáp.</summary>
        public bool IsZodiac { get; }

        public UnitDef(string id, string name, int attack, int health, int tier, string abilityId = "", bool isZodiac = false)
        {
            IsZodiac = isZodiac;
            Id = id;
            Name = name;
            Attack = attack;
            Health = health;
            Tier = tier;
            AbilityId = abilityId ?? "";
        }

        public override string ToString() => $"{Name} {Attack}/{Health} T{Tier}";
    }
}
