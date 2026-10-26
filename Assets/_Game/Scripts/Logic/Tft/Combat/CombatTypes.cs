using System.Collections.Generic;

namespace Game.Logic.Tft
{
    /// <summary>Decision (thêm cuối để giữ giá trị cũ) chỉ có khi brain là <see cref="IExplainableBrain"/>.</summary>
    public enum CombatEventType { Spawn, Move, Attack, Projectile, Damage, Heal, Shield, Mana, Cast, StatusOn, StatusOff, Death, End, Decision }

    public enum DamageType { Physical, Magic, True }

    /// <summary>Trạng thái để View vẽ biểu tượng; <see cref="CombatEvent.DurationMs"/> cho biết kéo dài bao lâu.</summary>
    public enum StatusKind { None, Stun, Slow, Burn, Taunt, DamageReduction, AttackSpeed, CcImmune }

    public enum ProjectileKind { None, Arrow, Bolt, Fireball, Bomb }

    /// <summary>
    /// Một dòng nhật ký giao tranh. Toạ độ là toạ độ giao tranh (phe B đã lật). Trường không dùng để mặc định.
    /// Spawn: Source, To, Amount = máu tối đa, Hp. Move: From → To trong DurationMs. Attack/Projectile: Source → Target
    /// (Projectile bay trong DurationMs). Damage: Target, Amount (trước khiên), Hp còn lại, DamageType, IsCrit.
    /// Heal: Target, Amount, Hp. Shield: Target, Amount = tổng khiên hiện có. Mana: Source, Amount = năng lượng mới.
    /// Cast: Source, Target, AbilityId. StatusOn: Target, Status, DurationMs. Death: Target. End: Amount = phe thắng (−1 hoà).
    /// Decision (lớp phủ debug): Source, Target = mục tiêu brain đang nhắm (0 = chưa có), Amount = (int)<see cref="BrainMode"/>;
    /// chỉ ghi khi mục tiêu hoặc chế độ đổi.
    /// </summary>
    public struct CombatEvent
    {
        public int TimeMs;
        public CombatEventType Type;
        public int Source;
        public int Target;
        public Cell From;
        public Cell To;
        public int Amount;
        public int Hp;
        public DamageType DamageType;
        public bool IsCrit;
        public StatusKind Status;
        public int DurationMs;
        public string AbilityId;
        public ProjectileKind Projectile;

        public override string ToString() => $"{TimeMs} {Type} {Source}->{Target} {Amount} hp={Hp}";
    }

    public sealed class CombatResult
    {
        public IReadOnlyList<CombatEvent> Events { get; }
        /// <summary>0 = phe A, 1 = phe B, −1 = hoà (hết giờ, cả hai thua).</summary>
        public int Winner { get; }
        public int DurationMs { get; }
        public int SurvivorsA { get; }
        public int SurvivorsB { get; }
        /// <summary>Tổng số sao tướng còn sống – dùng tính sát thương lên người thua.</summary>
        public int SurvivorStarsA { get; }
        public int SurvivorStarsB { get; }

        public CombatResult(IReadOnlyList<CombatEvent> events, int winner, int durationMs, int survivorsA, int survivorsB,
            int survivorStarsA, int survivorStarsB)
        {
            Events = events;
            Winner = winner;
            DurationMs = durationMs;
            SurvivorsA = survivorsA;
            SurvivorsB = survivorsB;
            SurvivorStarsA = survivorStarsA;
            SurvivorStarsB = survivorStarsB;
        }
    }

    public enum UnitActionKind { Hold, Attack, Step, Cast }

    /// <summary>Quyết định của AI cho một tướng đang rảnh. Hành động không hợp lệ bị bỏ qua (coi như Hold).</summary>
    public readonly struct UnitAction
    {
        public UnitActionKind Kind { get; }
        public int TargetUid { get; }
        public Cell StepTo { get; }

        private UnitAction(UnitActionKind kind, int target, Cell step)
        {
            Kind = kind;
            TargetUid = target;
            StepTo = step;
        }

        public static readonly UnitAction Hold = new UnitAction(UnitActionKind.Hold, 0, default);
        public static UnitAction Attack(int targetUid) => new UnitAction(UnitActionKind.Attack, targetUid, default);
        /// <summary>Đi sang một ô kề bên còn trống.</summary>
        public static UnitAction Step(Cell to) => new UnitAction(UnitActionKind.Step, 0, to);
        /// <summary>Dùng kỹ năng. targetUid = 0 để engine tự chọn theo kiểu nhắm của kỹ năng.</summary>
        public static UnitAction Cast(int targetUid = 0) => new UnitAction(UnitActionKind.Cast, targetUid, default);

        public override string ToString() => Kind == UnitActionKind.Step ? $"Step {StepTo}" : $"{Kind} {TargetUid}";
    }

    /// <summary>Phần trạng thái trận AI được đọc. Không sửa được gì qua đây.</summary>
    public interface ICombatState
    {
        int NowMs { get; }
        /// <summary>Mọi tướng (kể cả đã chết) theo thứ tự Uid cố định.</summary>
        IReadOnlyList<CombatUnit> Units { get; }
        CombatUnit Find(int uid);
        bool IsFree(Cell cell);
    }

    /// <summary>AI điều khiển tướng. Engine gọi khi tướng rảnh (không đang đi, vung đòn, niệm phép hay bị choáng).</summary>
    public interface IUnitBrain
    {
        UnitAction Decide(CombatUnit self, ICombatState state);
    }

    /// <summary>Brain giải thích được lần quyết định gần nhất của một tướng – engine ghi thành sự kiện Decision.</summary>
    public interface IExplainableBrain
    {
        bool Explain(int uid, out int targetUid, out int mode);
    }
}
