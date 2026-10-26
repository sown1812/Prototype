using System.Collections.Generic;

namespace Game.Logic.Tft
{
    /// <summary>
    /// Mã hoá quan sát / mask / hành động cho AI học tăng cường L2 (GAME_DESIGN_TFT.md mục 7). Dùng chung cho môi trường
    /// huấn luyện (BalanceSim combat-serve) và <see cref="RlBrain"/> để hai bên luôn khớp. Mọi toạ độ quay theo phe của tướng
    /// (<see cref="Cell.ForSide"/>) nên phe A và B nhìn thế trận giống hệt nhau.
    /// </summary>
    public static class CombatObs
    {
        public const int Slots = 4;
        private const int SelfDim = 29;
        private const int OtherDim = 23;
        private const int GlobalDim = 5;
        public const int ObsDim = SelfDim + 2 * Slots * OtherDim + GlobalDim;

        // Hành động (ActionCount = 20): 0 giữ · 1–4 đánh địch i · 5–10 bước hướng d · 11–14 tiến tới địch i · 15–18 kỹ năng lên địch i · 19 kỹ năng tự chọn.
        public const int Hold = 0;
        public const int AttackBase = 1;
        public const int StepBase = AttackBase + Slots;
        public const int ApproachBase = StepBase + 6;
        public const int CastBase = ApproachBase + Slots;
        public const int CastAuto = CastBase + Slots;
        public const int ActionCount = CastAuto + 1;
        /// <summary>Giữ = đứng yên tới khi đòn đánh hồi xong, tối đa bấy lâu (engine không hỏi lại mỗi tick).</summary>
        public const int HoldMs = 200;

        /// <summary>Hết giữ lúc nào: tới khi đánh được lại (không trễ nhịp đánh), trong khoảng 1 tick … <see cref="HoldMs"/>.</summary>
        public static int HoldUntil(CombatUnit self, int now) =>
            System.Math.Max(now + CombatSimulator.TickMs, now < self.NextAttackAt ? System.Math.Min(now + HoldMs, self.NextAttackAt) : now + HoldMs);

        /// <summary>4 đồng minh và 4 địch còn sống gần nhất (khoảng cách rồi Uid) – thứ tự slot dùng cho cả quan sát lẫn hành động.</summary>
        public static void Neighbours(CombatUnit self, ICombatState state, List<CombatUnit> allies, List<CombatUnit> enemies)
        {
            allies.Clear();
            enemies.Clear();
            foreach (var u in state.Units)
            {
                if (!u.IsAlive || u == self) continue;
                (u.Side == self.Side ? allies : enemies).Add(u);
            }
            System.Comparison<CombatUnit> byDist = (a, b) =>
            {
                int da = Cell.Distance(self.Cell, a.Cell), db = Cell.Distance(self.Cell, b.Cell);
                return da != db ? da.CompareTo(db) : a.Uid.CompareTo(b.Uid);
            };
            allies.Sort(byDist);
            enemies.Sort(byDist);
            if (allies.Count > Slots) allies.RemoveRange(Slots, allies.Count - Slots);
            if (enemies.Count > Slots) enemies.RemoveRange(Slots, enemies.Count - Slots);
        }

        public static void Observe(CombatUnit self, ICombatState state, List<CombatUnit> allies, List<CombatUnit> enemies, float[] obs)
        {
            System.Array.Clear(obs, 0, obs.Length);
            int now = state.NowMs;
            var me = self.Cell.ForSide(self.Side);
            int k = 0;
            obs[k++] = self.HpPct / 100f;
            obs[k++] = self.MaxHp > 0 ? (float)self.Shield / self.MaxHp : 0;
            obs[k++] = self.ManaMax > 0 ? (float)self.Mana / self.ManaMax : 0;
            obs[k++] = self.CanCast ? 1 : 0;
            obs[k++] = now >= self.NextAttackAt ? 1 : 0;
            obs[k++] = self.Range / 4f;
            obs[k++] = self.Star / 3f;
            obs[k + (int)self.Role] = 1;
            k += 4;
            obs[k + (int)self.Targeting] = 1;
            k += 9;
            obs[k++] = me.Row / 7f;
            obs[k++] = me.Col / 6f;
            obs[k++] = System.Math.Max(0, self.NextAttackAt - now) / 1000f;
            obs[k++] = now < self.ForcedUntil ? 1 : 0;
            Stats(self, now, obs, ref k);

            k = SelfDim;
            for (int i = 0; i < Slots; i++, k += OtherDim) if (i < allies.Count) Other(self, me, allies[i], state, obs, k);
            for (int i = 0; i < Slots; i++, k += OtherDim) if (i < enemies.Count) Other(self, me, enemies[i], state, obs, k);

            int alliesAlive = 0, enemiesAlive = 0;
            long allyHp = 0, allyMax = 0, enemyHp = 0, enemyMax = 0;
            foreach (var u in state.Units)
            {
                bool mine = u.Side == self.Side;
                if (mine) allyMax += u.MaxHp; else enemyMax += u.MaxHp;
                if (!u.IsAlive) continue;
                if (mine) { alliesAlive++; allyHp += u.Hp; }
                else { enemiesAlive++; enemyHp += u.Hp; }
            }
            obs[k++] = alliesAlive / 8f;
            obs[k++] = enemiesAlive / 8f;
            obs[k++] = allyMax > 0 ? (float)allyHp / allyMax : 0;
            obs[k++] = enemyMax > 0 ? (float)enemyHp / enemyMax : 0;
            obs[k] = now / (float)CombatSimulator.TimeLimitMs;
        }

        private static void Other(CombatUnit self, Cell me, CombatUnit u, ICombatState state, float[] obs, int k)
        {
            var c = u.Cell.ForSide(self.Side);
            int d = Cell.Distance(self.Cell, u.Cell);
            obs[k++] = 1;
            obs[k++] = (c.Q - me.Q) / 7f;
            obs[k++] = (c.Row - me.Row) / 7f;
            obs[k++] = d / 7f;
            obs[k++] = u.HpPct / 100f;
            obs[k++] = u.MaxHp > 0 ? (float)u.Shield / u.MaxHp : 0;
            obs[k++] = u.ManaMax > 0 ? (float)u.Mana / u.ManaMax : 0;
            obs[k + (int)u.Role] = 1;
            k += 4;
            obs[k++] = u.Star / 3f;
            obs[k++] = u.Range / 4f;
            obs[k++] = d <= self.Range ? 1 : 0;
            obs[k++] = d <= u.Range ? 1 : 0;
            obs[k++] = u.TargetUid == self.Uid ? 1 : 0;
            obs[k++] = self.TargetUid == u.Uid ? 1 : 0;
            int by = 0;
            foreach (var a in state.Units) if (a.IsAlive && a.Side == self.Side && a.TargetUid == u.Uid) by++;
            obs[k++] = by / 4f;
            Stats(u, state.NowMs, obs, ref k);
        }

        /// <summary>Chỉ số tuyệt đối (để ước lượng sát thương/giây và máu hiệu dụng): máu, công, tốc đánh, giáp, AP.</summary>
        private static void Stats(CombatUnit u, int now, float[] obs, ref int k)
        {
            obs[k++] = u.Hp / 2000f;
            obs[k++] = u.AttackDamage / 300f;
            obs[k++] = u.AttackSpeed(now) / 200f;
            obs[k++] = u.Armor(now) / 100f;
            obs[k++] = u.SpellPower / 200f;
        }

        /// <summary>Hướng d trong khung của phe → hướng thật trên bàn (phe B quay 180° nên đảo 3).</summary>
        public static int RealDir(int side, int d) => side == 0 ? d : (d + 3) % 6;

        public static void Mask(CombatUnit self, ICombatState state, List<CombatUnit> enemies, bool[] mask)
        {
            System.Array.Clear(mask, 0, mask.Length);
            int now = state.NowMs;
            mask[Hold] = true;
            bool ready = now >= self.NextAttackAt;
            bool forced = now < self.ForcedUntil;
            bool anyInRange = false;
            for (int i = 0; i < enemies.Count; i++)
            {
                var e = enemies[i];
                bool inRange = Cell.Distance(self.Cell, e.Cell) <= self.Range;
                anyInRange |= inRange;
                // Bị khiêu khích: chỉ được nhắm kẻ khiêu khích (đánh / tiến tới / kỹ năng).
                if (forced && e.Uid != self.ForcedTargetUid) continue;
                mask[AttackBase + i] = inRange && ready;
                mask[ApproachBase + i] = !inRange;
                mask[CastBase + i] = inRange && self.CanCast && RuleBrain.NeedsRange(self.Targeting);
            }
            for (int d = 0; d < 6; d++) mask[StepBase + d] = state.IsFree(self.Cell.Neighbor(RealDir(self.Side, d)));
            mask[CastAuto] = self.CanCast && (!RuleBrain.NeedsRange(self.Targeting) || anyInRange);
        }

        /// <summary>
        /// Mã hoá ngược một <see cref="UnitAction"/> của brain khác (vd UtilityBrain làm thầy cho học bắt chước) thành chỉ số
        /// hành động; −1 nếu không biểu diễn được (mục tiêu ngoài 4 địch gần nhất) hoặc bị mask.
        /// </summary>
        public static int Encode(CombatUnit self, List<CombatUnit> enemies, bool[] mask, UnitAction a)
        {
            int idx = -1;
            switch (a.Kind)
            {
                case UnitActionKind.Hold:
                    idx = Hold;
                    break;
                case UnitActionKind.Attack:
                    for (int i = 0; i < enemies.Count; i++) if (enemies[i].Uid == a.TargetUid) idx = AttackBase + i;
                    break;
                case UnitActionKind.Step:
                    for (int d = 0; d < 6; d++) if (self.Cell.Neighbor(RealDir(self.Side, d)) == a.StepTo) idx = StepBase + d;
                    break;
                case UnitActionKind.Cast:
                    idx = CastAuto;
                    for (int i = 0; i < enemies.Count; i++)
                        if (enemies[i].Uid == a.TargetUid && mask[CastBase + i]) idx = CastBase + i;
                    break;
            }
            return idx >= 0 && mask[idx] ? idx : -1;
        }

        public static UnitAction ToAction(CombatUnit self, ICombatState state, List<CombatUnit> enemies, int a)
        {
            if (a >= AttackBase && a < AttackBase + Slots && a - AttackBase < enemies.Count)
                return UnitAction.Attack(enemies[a - AttackBase].Uid);
            if (a >= StepBase && a < StepBase + 6)
                return UnitAction.Step(self.Cell.Neighbor(RealDir(self.Side, a - StepBase)));
            if (a >= ApproachBase && a < ApproachBase + Slots && a - ApproachBase < enemies.Count)
            {
                var e = enemies[a - ApproachBase];
                return RuleBrain.StepToward(self, state, c => Cell.Distance(c, e.Cell) <= self.Range);
            }
            if (a >= CastBase && a < CastBase + Slots && a - CastBase < enemies.Count)
                return UnitAction.Cast(enemies[a - CastBase].Uid);
            if (a == CastAuto) return UnitAction.Cast();
            return UnitAction.Hold;
        }
    }
}
