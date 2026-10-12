using System.Collections.Generic;

namespace Game.Logic
{
    /// <summary>
    /// Mô phỏng trận kiểu Super Auto Pets, tất định theo IRandom.
    /// 1) Kỹ năng OnBattleStart chạy theo thứ tự công giảm dần (hòa: bên A trước, rồi theo vị trí).
    /// 2) Mỗi lượt: hai con đứng đầu đánh nhau cùng lúc; con chết kích hoạt OnFaint; hàng sau tiến lên.
    /// 3) Bên còn quân thắng; cùng hết hoặc quá MaxBattleTurns lượt = hòa.
    /// </summary>
    public static class BattleSimulator
    {
        public const int SideBIdOffset = 100;

        public static BattleResult Run(UnitInstance[] boardA, UnitInstance[] boardB, IRandom random, AbilityRegistry abilities = null)
        {
            var sideA = BuildSide(boardA, BattleSide.A);
            var sideB = BuildSide(boardB, BattleSide.B);
            var startA = Snapshot(sideA);
            var startB = Snapshot(sideB);
            var ctx = new BattleContext(sideA, sideB, random);

            RunStartOfBattle(ctx, abilities);
            Resolve(ctx, abilities);

            int turns = 0;
            while (sideA.Count > 0 && sideB.Count > 0 && turns < GameRules.MaxBattleTurns)
            {
                turns++;
                var a = sideA[0];
                var b = sideB[0];
                ctx.Events.Add(BattleEvent.AttackEvent(a.Id, b.Id));
                int dmgToB = a.Attack;
                int dmgToA = b.Attack;
                ctx.DealDamage(a, b, dmgToB);
                ctx.DealDamage(b, a, dmgToA);
                Resolve(ctx, abilities);
            }

            BattleOutcome outcome;
            if (sideA.Count > 0 && sideB.Count == 0) outcome = BattleOutcome.SideAWins;
            else if (sideB.Count > 0 && sideA.Count == 0) outcome = BattleOutcome.SideBWins;
            else outcome = BattleOutcome.Draw;

            ctx.Events.Add(BattleEvent.EndEvent(outcome));
            return new BattleResult(ctx.Events, outcome, turns, startA, startB);
        }

        private static List<BattleUnit> BuildSide(UnitInstance[] board, BattleSide side)
        {
            var list = new List<BattleUnit>();
            if (board == null) return list;
            int offset = side == BattleSide.A ? 0 : SideBIdOffset;
            for (int i = 0; i < board.Length; i++)
            {
                var u = board[i];
                if (u == null) continue;
                list.Add(new BattleUnit(offset + i, side, u.Def, u.Attack, u.Health, u.Level));
            }
            return list;
        }

        private static List<BattleUnitSnapshot> Snapshot(List<BattleUnit> side)
        {
            var list = new List<BattleUnitSnapshot>(side.Count);
            foreach (var u in side) list.Add(new BattleUnitSnapshot(u));
            return list;
        }

        private static void RunStartOfBattle(BattleContext ctx, AbilityRegistry abilities)
        {
            if (abilities == null) return;
            var order = new List<BattleUnit>();
            order.AddRange(ctx.RawSide(BattleSide.A));
            order.AddRange(ctx.RawSide(BattleSide.B));
            // Sắp xếp ổn định: công giảm dần, giữ nguyên thứ tự A trước B, đầu hàng trước.
            var indexed = new List<KeyValuePair<int, BattleUnit>>();
            for (int i = 0; i < order.Count; i++) indexed.Add(new KeyValuePair<int, BattleUnit>(i, order[i]));
            indexed.Sort((x, y) =>
            {
                int c = y.Value.Attack.CompareTo(x.Value.Attack);
                return c != 0 ? c : x.Key.CompareTo(y.Key);
            });

            foreach (var pair in indexed)
            {
                var unit = pair.Value;
                if (unit.IsDead || unit.Health <= 0) continue;
                var ability = abilities.Get(unit.AbilityId);
                if (ability == null || ability.Trigger != AbilityTrigger.OnBattleStart) continue;
                ctx.Events.Add(BattleEvent.AbilityEvent(unit.Id, ability.Id));
                ability.OnBattleStart(ctx, unit);
            }
        }

        /// <summary>
        /// Lặp tới khi ổn định: con hết máu bị hạ (OnFaint, có thể triệu hồi / gây chết dây chuyền),
        /// con trúng đòn còn sống kích hoạt OnHurt. Sau đó dọn hàng.
        /// </summary>
        private static void Resolve(BattleContext ctx, AbilityRegistry abilities)
        {
            for (int guard = 0; guard < 500; guard++)
            {
                var newlyDead = new List<BattleUnit>();
                foreach (var side in new[] { BattleSide.A, BattleSide.B })
                    foreach (var u in ctx.RawSide(side))
                        if (!u.IsDead && u.Health <= 0) newlyDead.Add(u);

                foreach (var u in newlyDead)
                {
                    u.IsDead = true;
                    ctx.Events.Add(BattleEvent.DieEvent(u.Id));
                }

                foreach (var u in newlyDead)
                {
                    var ability = abilities != null ? abilities.Get(u.AbilityId) : null;
                    if (ability == null || ability.Trigger != AbilityTrigger.OnFaint) continue;
                    ctx.Events.Add(BattleEvent.AbilityEvent(u.Id, ability.Id));
                    ability.OnFaint(ctx, u);
                }

                bool hurtFired = false;
                foreach (var u in ctx.TakeHurt())
                {
                    if (u.IsDead || u.Health <= 0) continue;
                    var ability = abilities != null ? abilities.Get(u.AbilityId) : null;
                    if (ability == null || ability.Trigger != AbilityTrigger.OnHurt) continue;
                    ctx.Events.Add(BattleEvent.AbilityEvent(u.Id, ability.Id));
                    ability.OnHurt(ctx, u);
                    hurtFired = true;
                }

                if (newlyDead.Count == 0 && !hurtFired) break;
            }

            ctx.RawSide(BattleSide.A).RemoveAll(u => u.IsDead);
            ctx.RawSide(BattleSide.B).RemoveAll(u => u.IsDead);
        }
    }
}
