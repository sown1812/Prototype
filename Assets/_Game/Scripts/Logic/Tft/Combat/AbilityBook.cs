namespace Game.Logic.Tft
{
    /// <summary>
    /// 30 kỹ năng (GAME_DESIGN_TFT.md mục 5). Sát thương phép nhân Sức mạnh phép (AP/100);
    /// sát thương vật lý tính theo % Công. Mảng 3 giá trị = 1★ / 2★ / 3★.
    /// </summary>
    internal static class AbilityBook
    {
        public static AbilityTargeting TargetingOf(string abilityId)
        {
            switch (abilityId)
            {
                case "shield_knight":
                case "treant":
                case "werewolf":
                case "dwarf_guard":
                case "elder_dragon":
                case "shaman":
                case "lion_king":
                    return AbilityTargeting.Self;
                case "high_priestess":
                case "sprite":
                case "rune_priest":
                    return AbilityTargeting.AllyLowest;
                case "court_mage":
                case "archdruid":
                case "fox_archer":
                case "death_knight":
                    return AbilityTargeting.EnemyArea;
                case "elf_ranger":
                case "runesmith":
                    return AbilityTargeting.EnemyLine;
                case "night_blade":
                    return AbilityTargeting.EnemyLowestHp;
                case "shadow_drake":
                case "saboteur":
                    return AbilityTargeting.EnemyFarthest;
                case "gunner":
                    return AbilityTargeting.EnemyDensest;
                case null:
                    return AbilityTargeting.None;
                default:
                    return AbilityTargeting.Enemy;
            }
        }

        private static int S(CombatUnit u, int one, int two, int three) => u.Star >= 3 ? three : u.Star == 2 ? two : one;
        private static int Phys(CombatUnit u, int pct) => u.AttackDmg * pct / 100;

        /// <summary>Thực hiện kỹ năng khi niệm xong. <paramref name="target"/> là địch engine/AI đã chọn (có thể null).</summary>
        public static void Resolve(Combat c, CombatUnit u, CombatUnit target)
        {
            int now = c.NowMs;
            switch (u.Def?.AbilityId)
            {
                // ---------- Vương Quốc ----------
                case "shield_knight":
                    c.AddShield(u, c.Magic(u, S(u, 250, 350, 500)), 4000);
                    foreach (var e in c.EnemiesWithin(u.Side, u.Cell, 1)) c.Taunt(u, e, 2000);
                    break;
                case "royal_archer":
                    if (target == null) break;
                    for (int i = 0; i < 3; i++) c.DealDamage(u, target, Phys(u, S(u, 70, 80, 95)), DamageType.Physical, false, false);
                    break;
                case "court_mage":
                    if (target == null) break;
                    foreach (var e in c.EnemiesWithin(u.Side, target.Cell, 1)) c.DealDamage(u, e, c.Magic(u, S(u, 210, 315, 500)), DamageType.Magic, false, false);
                    break;
                case "gladiator":
                    if (target == null) break;
                    c.DealDamage(u, target, Phys(u, 180), DamageType.Physical, false, false);
                    c.Stun(target, S(u, 1500, 1750, 2000));
                    break;
                case "high_priestess":
                    foreach (var a in c.LowestAllies(u, 3)) c.Heal(u, a, c.Magic(u, S(u, 200, 300, 500)));
                    break;

                // ---------- Rừng Thiêng ----------
                case "sprite":
                    foreach (var a in c.LowestAllies(u, 1))
                    {
                        c.Heal(u, a, c.Magic(u, S(u, 150, 225, 350)));
                        c.AddShield(a, c.Magic(u, S(u, 100, 150, 250)), 3000);
                    }
                    break;
                case "elf_ranger":
                    if (target == null) break;
                    foreach (var e in c.EnemiesInLine(u, target)) c.DealDamage(u, e, Phys(u, S(u, 160, 190, 240)), DamageType.Physical, false, false);
                    break;
                case "treant":
                    c.Heal(u, u, c.Magic(u, S(u, 200, 300, 450)));
                    c.Buff(u, BuffKind.DamageReductionPct, 30, 3000, StatusKind.DamageReduction);
                    break;
                case "night_blade":
                {
                    var t = c.LowestHpEnemy(u);
                    if (t == null) break;
                    c.LeapNextTo(u, t);
                    for (int i = 0; i < 2; i++) c.DealDamage(u, t, Phys(u, S(u, 120, 140, 170)), DamageType.Physical, false, false);
                    break;
                }
                case "archdruid":
                    if (target == null) break;
                    foreach (var e in c.EnemiesWithin(u.Side, target.Cell, 2))
                    {
                        c.DealDamage(u, e, c.Magic(u, S(u, 250, 375, 900)), DamageType.Magic, false, false);
                        c.Stun(e, 1500);
                    }
                    break;

                // ---------- Tử Linh ----------
                case "skeleton":
                    if (target == null) break;
                    int hpBefore = target.Hp;
                    c.DealDamage(u, target, Phys(u, S(u, 150, 170, 200)), DamageType.Physical, false, false);
                    c.Heal(u, u, (hpBefore - target.Hp) / 2);
                    break;
                case "bone_archer":
                    if (target == null) break;
                    c.Burn(u, target, c.Magic(u, S(u, 40, 60, 90)), 4000);
                    break;
                case "vampire":
                {
                    if (target == null) break;
                    int before = target.Hp;
                    c.DealDamage(u, target, c.Magic(u, S(u, 180, 270, 400)), DamageType.Magic, false, false);
                    c.Heal(u, u, before - target.Hp);
                    break;
                }
                case "death_knight":
                    foreach (var e in c.EnemiesWithin(u.Side, u.Cell, 1))
                    {
                        c.DealDamage(u, e, Phys(u, S(u, 130, 155, 200)), DamageType.Physical, false, false);
                        c.Buff(e, BuffKind.DamageDealtPct, -25, 3000);
                    }
                    break;
                case "lich":
                {
                    var t = target;
                    var hit = new System.Collections.Generic.List<CombatUnit>();
                    int dmg = c.Magic(u, S(u, 180, 270, 600));
                    for (int i = 0; i < 4 && t != null; i++)
                    {
                        c.DealDamage(u, t, dmg, DamageType.Magic, false, false);
                        hit.Add(t);
                        dmg = dmg * 85 / 100;
                        CombatUnit next = null;
                        foreach (var e in c.EnemiesWithin(u.Side, t.Cell, 3))
                            if (!hit.Contains(e) && (next == null || Cell.Distance(t.Cell, e.Cell) < Cell.Distance(t.Cell, next.Cell))) next = e;
                        t = next;
                    }
                    break;
                }

                // ---------- Long Tộc ----------
                case "whelp":
                    if (target == null) break;
                    c.DealDamage(u, target, c.Magic(u, S(u, 300, 450, 675)), DamageType.Magic, false, false);
                    break;
                case "drake_knight":
                    if (target == null) break;
                    c.LeapNextTo(u, target);
                    c.Stun(target, 1000);
                    c.AddShield(u, c.Magic(u, S(u, 200, 300, 450)), 3000);
                    break;
                case "dragonborn":
                    if (target == null) break;
                    for (int i = 0; i < 3; i++) c.DealDamage(u, target, c.Magic(u, S(u, 80, 120, 180)), DamageType.Magic, false, false);
                    break;
                case "shadow_drake":
                {
                    var t = c.FarthestEnemy(u);
                    if (t == null) break;
                    c.LeapNextTo(u, t);
                    c.DealDamage(u, t, Phys(u, S(u, 250, 280, 330)), DamageType.Physical, false, false);
                    break;
                }
                case "elder_dragon":
                    foreach (var a in c.Allies(u.Side))
                    {
                        c.Heal(u, a, c.Magic(u, S(u, 150, 225, 600)));
                        c.Buff(a, BuffKind.MagicResist, 40, 4000);
                    }
                    break;

                // ---------- Thú Nhân ----------
                case "panther":
                    if (target == null) break;
                    c.DealDamage(u, target, Phys(u, S(u, 130, 150, 180)), DamageType.Physical, false, false);
                    u.NextAttackCrit = true;
                    break;
                case "werewolf":
                    c.Buff(u, BuffKind.AttackSpeedPct, S(u, 60, 75, 100), 4000, StatusKind.AttackSpeed);
                    c.Buff(u, BuffKind.LifestealPct, 25, 4000);
                    break;
                case "fox_archer":
                    if (target == null) break;
                    foreach (var e in c.EnemiesWithin(u.Side, target.Cell, 1)) c.DealDamage(u, e, Phys(u, S(u, 120, 140, 170)), DamageType.Physical, false, false);
                    break;
                case "shaman":
                    foreach (var a in c.AlliesWithin(u.Side, u.Cell, 2)) c.Buff(a, BuffKind.AttackSpeedPct, S(u, 50, 65, 90), 4000, StatusKind.AttackSpeed);
                    break;
                case "lion_king":
                    foreach (var e in c.EnemiesWithin(u.Side, u.Cell, 2))
                    {
                        c.DealDamage(u, e, c.Magic(u, S(u, 100, 150, 400)), DamageType.Magic, false, false);
                        c.Stun(e, S(u, 1250, 1750, 3000));
                    }
                    foreach (var a in c.Allies(u.Side)) c.Buff(a, BuffKind.Armor, 20, 4000);
                    break;

                // ---------- Người Lùn ----------
                case "dwarf_guard":
                    c.Buff(u, BuffKind.DamageReductionPct, 50, S(u, 2000, 2500, 3000), StatusKind.DamageReduction);
                    break;
                case "saboteur":
                {
                    var t = c.FarthestEnemy(u);
                    if (t == null) break;
                    foreach (var e in c.EnemiesWithin(u.Side, t.Cell, 1)) c.DealDamage(u, e, c.Magic(u, S(u, 200, 300, 450)), DamageType.Magic, false, false);
                    break;
                }
                case "rune_priest":
                    foreach (var a in c.LowestAllies(u, 2)) c.AddShield(a, c.Magic(u, S(u, 200, 300, 450)), 4000);
                    break;
                case "runesmith":
                    if (target == null) break;
                    foreach (var e in c.EnemiesInLine(u, target)) c.DealDamage(u, e, c.Magic(u, S(u, 220, 330, 700)), DamageType.Magic, false, false);
                    break;
                case "gunner":
                {
                    var t = c.DensestEnemy(u);
                    if (t == null) break;
                    foreach (var e in c.EnemiesWithin(u.Side, t.Cell, 1)) c.DealDamage(u, e, c.Magic(u, S(u, 300, 450, 1500)), DamageType.Magic, false, false);
                    break;
                }
            }
        }
    }
}
