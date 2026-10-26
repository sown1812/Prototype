using System.Collections.Generic;

namespace Game.Logic.Tft
{
    /// <summary>Kiểu nhắm của kỹ năng – AI dùng để biết khi nào và dùng lên ai.</summary>
    public enum AbilityTargeting { None, Enemy, EnemyArea, EnemyLine, EnemyLowestHp, EnemyFarthest, EnemyDensest, AllyLowest, Self }

    [System.Flags]
    public enum ItemFx
    {
        None = 0,
        Greatblade = 1 << 0,
        Windblade = 1 << 1,
        Spellblade = 1 << 2,
        ManaEdge = 1 << 3,
        GuardianSword = 1 << 4,
        Stormbow = 1 << 5,
        ArcaneCrossbow = 1 << 6,
        SwiftCharm = 1 << 7,
        ThornMail = 1 << 8,
        WizardHat = 1 << 9,
        Scepter = 1 << 10,
        FlameCloak = 1 << 11,
        Amulet = 1 << 12,
        SteelShield = 1 << 13,
    }

    public enum BuffKind { AttackSpeedPct, Armor, MagicResist, DamageReductionPct, DamageDealtPct, LifestealPct }

    /// <summary>
    /// Một tướng (hoặc quái) trong trận. AI chỉ đọc các thuộc tính public; engine sửa qua trường internal.
    /// </summary>
    public sealed class CombatUnit
    {
        private struct Buff
        {
            public BuffKind Kind;
            public int Value;
            public int Until;
        }

        private readonly List<Buff> _buffs = new List<Buff>();

        public int Uid { get; }
        /// <summary>0 = phe A, 1 = phe B.</summary>
        public int Side { get; }
        public string Id { get; }
        /// <summary>null với quái.</summary>
        public ChampionDef Def { get; }
        public int Star { get; }
        public Role Role { get; }
        public AbilityTargeting Targeting { get; }

        public Cell Cell { get; internal set; }
        public bool IsAlive { get; internal set; } = true;
        public int Hp { get; internal set; }
        public int MaxHp { get; internal set; }
        public int Shield { get; internal set; }
        public int Mana { get; internal set; }
        public int ManaMax { get; internal set; }
        public int Range { get; internal set; }
        /// <summary>Mục tiêu đánh thường gần nhất (0 = chưa có).</summary>
        public int TargetUid { get; internal set; }
        /// <summary>Bị khiêu khích: buộc đánh tướng này tới <see cref="ForcedUntil"/>.</summary>
        public int ForcedTargetUid { get; internal set; }
        public int ForcedUntil { get; internal set; }
        public int NextAttackAt { get; internal set; }

        public bool CanCast => ManaMax > 0 && Mana >= ManaMax;
        public int HpPct => MaxHp > 0 ? Hp * 100 / MaxHp : 0;

        // ---- chỉ số gốc trong trận (đã gồm sao, trang bị, tộc/hệ) ----
        internal int AttackDmg;
        internal int AbilityPower;
        internal int BaseAttackSpeed;
        internal int AttackSpeedPct;
        internal int ArmorBase;
        internal int MagicResistBase;
        internal int CritChance = 25;
        internal int CritDamagePct = 140;
        internal int DamageDealtPctBase;
        internal int DamageReductionBase;
        internal int LifestealBase;
        internal int ManaPerAttack = 10;
        internal ItemFx Items;

        // ---- trạng thái ----
        internal int BusyUntil;
        internal int StunUntil;
        internal int ShieldUntil;
        internal int CcImmuneUntil;
        internal int BurnUntil;
        internal int BurnPerSecond;
        internal int BurnSource;
        internal bool NextAttackCrit;
        internal bool GuardianSwordUsed;
        internal int RegenPctPerSecond;
        internal int ManaPerSecond;
        internal int RangerStepPct;
        internal int StartShield;
        internal bool LeapAtStart;
        internal int LastDecisionTarget = -1;
        internal int LastDecisionMode = -1;

        internal CombatUnit(int uid, int side, string id, ChampionDef def, int star, Role role, AbilityTargeting targeting)
        {
            Uid = uid;
            Side = side;
            Id = id;
            Def = def;
            Star = star;
            Role = role;
            Targeting = targeting;
        }

        public bool IsStunned(int now) => now < StunUntil;

        /// <summary>Công đánh thường hiện tại (đã gồm sao, trang bị, tộc/hệ) – AI ước lượng sát thương/giây.</summary>
        public int AttackDamage => AttackDmg;
        /// <summary>Sức mạnh phép hiện tại (100 = 100%).</summary>
        public int SpellPower => AbilityPower;

        public int Armor(int now) => System.Math.Max(0, ArmorBase + BuffSum(BuffKind.Armor, now));
        public int MagicResist(int now) => System.Math.Max(0, MagicResistBase + BuffSum(BuffKind.MagicResist, now));

        /// <summary>Tốc đánh hiệu lực (đòn/giây × 100), tối đa 5 đòn/giây.</summary>
        public int AttackSpeed(int now)
        {
            int pct = 100 + AttackSpeedPct + BuffSum(BuffKind.AttackSpeedPct, now);
            return System.Math.Min(500, System.Math.Max(20, BaseAttackSpeed * pct / 100));
        }

        internal int DamageDealtPct(int now) => DamageDealtPctBase + BuffSum(BuffKind.DamageDealtPct, now);
        internal int DamageReductionPct(int now) => System.Math.Min(80, DamageReductionBase + BuffSum(BuffKind.DamageReductionPct, now));
        internal int LifestealPct(int now) => LifestealBase + BuffSum(BuffKind.LifestealPct, now);

        internal void AddBuff(BuffKind kind, int value, int until) => _buffs.Add(new Buff { Kind = kind, Value = value, Until = until });

        private int BuffSum(BuffKind kind, int now)
        {
            int s = 0;
            for (int i = 0; i < _buffs.Count; i++)
                if (_buffs[i].Kind == kind && now < _buffs[i].Until) s += _buffs[i].Value;
            return s;
        }

        public override string ToString() => $"{Id}#{Uid} s{Side} {Cell} {Hp}/{MaxHp}";
    }
}
