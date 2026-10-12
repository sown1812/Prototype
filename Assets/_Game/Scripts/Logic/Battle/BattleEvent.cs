namespace Game.Logic
{
    public enum BattleEventType
    {
        /// <summary>Hai con đứng đầu lao vào nhau. SourceId = quân bên A, TargetId = quân bên B.</summary>
        Attack,
        /// <summary>TargetId nhận Amount sát thương, còn lại Health máu.</summary>
        Damage,
        /// <summary>TargetId bị hạ.</summary>
        Die,
        /// <summary>Kỹ năng AbilityId của SourceId kích hoạt.</summary>
        AbilityTrigger,
        /// <summary>TargetId được cộng AttackDelta/HealthDelta, chỉ số mới là Attack/Health.</summary>
        Buff,
        /// <summary>Trận kết thúc với Outcome.</summary>
        BattleEnd,
    }

    public enum BattleOutcome
    {
        Draw,
        SideAWins,
        SideBWins,
    }

    /// <summary>Một dòng trong bản ghi diễn biến trận đấu.</summary>
    public sealed class BattleEvent
    {
        public BattleEventType Type { get; private set; }
        public int SourceId { get; private set; } = -1;
        public int TargetId { get; private set; } = -1;
        public int Amount { get; private set; }
        public int AttackDelta { get; private set; }
        public int HealthDelta { get; private set; }
        /// <summary>Chỉ số của TargetId sau sự kiện (Damage/Buff).</summary>
        public int Attack { get; private set; }
        public int Health { get; private set; }
        public string AbilityId { get; private set; } = "";
        public BattleOutcome Outcome { get; private set; }

        private BattleEvent() { }

        public static BattleEvent AttackEvent(int idA, int idB) =>
            new BattleEvent { Type = BattleEventType.Attack, SourceId = idA, TargetId = idB };

        public static BattleEvent DamageEvent(int sourceId, int targetId, int amount, int attack, int health) =>
            new BattleEvent { Type = BattleEventType.Damage, SourceId = sourceId, TargetId = targetId, Amount = amount, Attack = attack, Health = health };

        public static BattleEvent DieEvent(int targetId) =>
            new BattleEvent { Type = BattleEventType.Die, TargetId = targetId };

        public static BattleEvent AbilityEvent(int sourceId, string abilityId) =>
            new BattleEvent { Type = BattleEventType.AbilityTrigger, SourceId = sourceId, AbilityId = abilityId ?? "" };

        public static BattleEvent BuffEvent(int sourceId, int targetId, int attackDelta, int healthDelta, int attack, int health) =>
            new BattleEvent { Type = BattleEventType.Buff, SourceId = sourceId, TargetId = targetId, AttackDelta = attackDelta, HealthDelta = healthDelta, Attack = attack, Health = health };

        public static BattleEvent EndEvent(BattleOutcome outcome) =>
            new BattleEvent { Type = BattleEventType.BattleEnd, Outcome = outcome };

        public override string ToString()
        {
            switch (Type)
            {
                case BattleEventType.Attack: return "Attack " + SourceId + "<->" + TargetId;
                case BattleEventType.Damage: return "Damage " + SourceId + "->" + TargetId + " -" + Amount + " (" + Attack + "/" + Health + ")";
                case BattleEventType.Die: return "Die " + TargetId;
                case BattleEventType.AbilityTrigger: return "Ability " + SourceId + " " + AbilityId;
                case BattleEventType.Buff: return "Buff " + SourceId + "->" + TargetId + " +" + AttackDelta + "/+" + HealthDelta + " (" + Attack + "/" + Health + ")";
                default: return "End " + Outcome;
            }
        }
    }
}
