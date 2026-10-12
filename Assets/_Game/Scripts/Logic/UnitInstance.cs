namespace Game.Logic
{
    /// <summary>Một con đơn vị cụ thể người chơi sở hữu. Attack/Health đã gồm buff vĩnh viễn.</summary>
    public sealed class UnitInstance
    {
        public UnitDef Def { get; }
        public int Attack { get; set; }
        public int Health { get; set; }
        /// <summary>Kinh nghiệm từ việc gộp quân trùng. Cấp 2 ở 2 exp, cấp 3 ở 5 exp.</summary>
        public int Exp { get; private set; }
        /// <summary>Số bản quân đã gộp vào con này (dùng để trả kho chung khi bán).</summary>
        public int Copies { get; set; } = 1;

        public int Level => LevelForExp(Exp);
        public bool IsMaxLevel => Level >= GameRules.MaxLevel;

        /// <summary>Tổng buff vĩnh viễn đã nhận (để hiển thị).</summary>
        public int BuffAttack => Attack - Def.Attack;
        public int BuffHealth => Health - Def.Health;

        public UnitInstance(UnitDef def)
        {
            Def = def;
            Attack = def.Attack;
            Health = def.Health;
        }

        public UnitInstance(UnitDef def, int attack, int health, int exp = 0)
        {
            Def = def;
            Attack = attack;
            Health = health;
            Exp = ClampExp(exp);
        }

        public void AddBuff(int attack, int health)
        {
            Attack += attack;
            Health += health;
        }

        /// <summary>Cộng exp (không vượt mức tối đa). Trả true nếu lên cấp.</summary>
        public bool AddExp(int amount)
        {
            int before = Level;
            Exp = ClampExp(Exp + amount);
            return Level > before;
        }

        public UnitInstance Clone() => new UnitInstance(Def, Attack, Health, Exp) { Copies = Copies };

        public static int LevelForExp(int exp)
        {
            if (exp >= GameRules.ExpForLevel3) return 3;
            if (exp >= GameRules.ExpForLevel2) return 2;
            return 1;
        }

        private static int ClampExp(int exp) => exp < 0 ? 0 : exp > GameRules.ExpForLevel3 ? GameRules.ExpForLevel3 : exp;

        public override string ToString() => $"{Def.Name} {Attack}/{Health} L{Level}";
    }
}
