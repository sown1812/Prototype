namespace Game.Logic
{
    /// <summary>Một con đơn vị cụ thể người chơi sở hữu. Attack/Health đã gồm buff vĩnh viễn.</summary>
    public sealed class UnitInstance
    {
        public UnitDef Def { get; }
        public int Attack { get; set; }
        public int Health { get; set; }

        /// <summary>Tổng buff vĩnh viễn đã nhận (để hiển thị).</summary>
        public int BuffAttack => Attack - Def.Attack;
        public int BuffHealth => Health - Def.Health;

        public UnitInstance(UnitDef def)
        {
            Def = def;
            Attack = def.Attack;
            Health = def.Health;
        }

        public UnitInstance(UnitDef def, int attack, int health)
        {
            Def = def;
            Attack = attack;
            Health = health;
        }

        public void AddBuff(int attack, int health)
        {
            Attack += attack;
            Health += health;
        }

        public UnitInstance Clone() => new UnitInstance(Def, Attack, Health);

        public override string ToString() => $"{Def.Name} {Attack}/{Health}";
    }
}
