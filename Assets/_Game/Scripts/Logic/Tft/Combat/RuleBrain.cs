using System;

namespace Game.Logic.Tft
{
    /// <summary>
    /// AI mức L0 – luật cố định kiểu Pokemon Auto Chess: bị khiêu khích thì đánh kẻ khiêu khích; bám mục tiêu cũ khi còn
    /// trong tầm; không thì đánh địch gần nhất trong tầm; không ai trong tầm thì đi một bước tới ô gần nhất đánh được
    /// một địch bất kỳ; đầy năng lượng thì dùng kỹ năng. Là mốc so sánh cho UtilityBrain (L1) và RlBrain (L2).
    /// </summary>
    public sealed class RuleBrain : IUnitBrain
    {
        public UnitAction Decide(CombatUnit self, ICombatState state)
        {
            if (state.NowMs < self.ForcedUntil)
            {
                var forced = state.Find(self.ForcedTargetUid);
                if (forced != null && forced.IsAlive)
                {
                    if (Cell.Distance(self.Cell, forced.Cell) <= self.Range) return AttackOrCast(self, forced);
                    return StepToward(self, state, c => Cell.Distance(c, forced.Cell) <= self.Range);
                }
            }

            var target = state.Find(self.TargetUid);
            if (target == null || !target.IsAlive || Cell.Distance(self.Cell, target.Cell) > self.Range)
                target = NearestEnemyInRange(self, state);
            if (target != null) return AttackOrCast(self, target);

            if (self.CanCast && !NeedsRange(self.Targeting)) return UnitAction.Cast();
            return StepToward(self, state, c => AnyEnemyWithin(self, state, c));
        }

        /// <summary>Kỹ năng nhắm vào mục tiêu hiện tại thì phải đứng trong tầm; các kiểu khác engine tự chọn mục tiêu.</summary>
        public static bool NeedsRange(AbilityTargeting t) =>
            t == AbilityTargeting.Enemy || t == AbilityTargeting.EnemyArea || t == AbilityTargeting.EnemyLine;

        private static UnitAction AttackOrCast(CombatUnit self, CombatUnit target) =>
            self.CanCast ? UnitAction.Cast(target.Uid) : UnitAction.Attack(target.Uid);

        public static CombatUnit NearestEnemyInRange(CombatUnit self, ICombatState state)
        {
            CombatUnit best = null;
            int bestD = int.MaxValue;
            foreach (var e in state.Units)
            {
                if (!e.IsAlive || e.Side == self.Side) continue;
                int d = Cell.Distance(self.Cell, e.Cell);
                if (d <= self.Range && d < bestD) { best = e; bestD = d; }
            }
            return best;
        }

        public static bool AnyEnemyWithin(CombatUnit self, ICombatState state, Cell from)
        {
            foreach (var e in state.Units)
                if (e.IsAlive && e.Side != self.Side && Cell.Distance(from, e.Cell) <= self.Range) return true;
            return false;
        }

        /// <summary>Một bước theo đường ngắn nhất tới ô trống gần nhất thoả <paramref name="goal"/>; không có đường thì đứng.</summary>
        public static UnitAction StepToward(CombatUnit self, ICombatState state, Func<Cell, bool> goal)
        {
            if (HexPathfinder.TryNextStep(self.Cell, goal, c => !state.IsFree(c), out var step, self.Side * 3) && step != self.Cell)
                return UnitAction.Step(step);
            return UnitAction.Hold;
        }
    }
}
