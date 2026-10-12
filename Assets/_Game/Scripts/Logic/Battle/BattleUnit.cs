namespace Game.Logic
{
    public enum BattleSide
    {
        A = 0,
        B = 1,
    }

    /// <summary>Bản sao một đơn vị trong trận. Mọi thay đổi chỉ tồn tại trong trận.</summary>
    public sealed class BattleUnit
    {
        public int Id { get; }
        public BattleSide Side { get; }
        public UnitDef Def { get; }
        public int Attack { get; set; }
        public int Health { get; set; }
        public bool IsDead { get; set; }

        public string AbilityId => Def.AbilityId;

        public BattleUnit(int id, BattleSide side, UnitDef def, int attack, int health)
        {
            Id = id;
            Side = side;
            Def = def;
            Attack = attack;
            Health = health;
        }
    }

    /// <summary>Ảnh chụp đội hình lúc bắt đầu trận để View dựng hình. Thứ tự: con đứng đầu trước.</summary>
    public readonly struct BattleUnitSnapshot
    {
        public int Id { get; }
        public BattleSide Side { get; }
        public UnitDef Def { get; }
        public int Attack { get; }
        public int Health { get; }

        public BattleUnitSnapshot(BattleUnit u)
        {
            Id = u.Id;
            Side = u.Side;
            Def = u.Def;
            Attack = u.Attack;
            Health = u.Health;
        }
    }
}
