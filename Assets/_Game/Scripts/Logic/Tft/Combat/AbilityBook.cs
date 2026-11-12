namespace Game.Logic.Tft
{
    /// <summary>
    /// 30 kỹ năng (GAME_DESIGN_TFT.md mục 5). Mọi số nằm ở <see cref="AbilityNumbers"/> (1★ / 2★ / 3★): sát thương phép nhân Sức mạnh phép (AP/100),
    /// sát thương vật lý tính theo % Công.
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

        /// <summary>Số của kỹ năng theo sao của tướng (bảng <see cref="AbilityNumbers"/> của catalog trận).</summary>
        private static int N(Combat c, CombatUnit u, string key) => c.AbilityN.Get(u.Def.AbilityId, key, u.Star);
        /// <summary>Sát thương/hồi/khiên phép: số trong bảng × AP/100.</summary>
        private static int Mag(Combat c, CombatUnit u, string key) => c.Magic(u, N(c, u, key));
        /// <summary>Sát thương vật lý: % Công trong bảng.</summary>
        private static int Phys(Combat c, CombatUnit u, string key) => u.AttackDmg * N(c, u, key) / 100;

        /// <summary>Thực hiện kỹ năng khi niệm xong. <paramref name="target"/> là địch engine/AI đã chọn (có thể null).</summary>
        public static void Resolve(Combat c, CombatUnit u, CombatUnit target)
        {
            switch (u.Def?.AbilityId)
            {
                // ---------- Vương Quốc ----------
                case "shield_knight":
                    c.AddShield(u, Mag(c, u, "shield"), N(c, u, "shield_ms"));
                    foreach (var e in c.EnemiesWithin(u.Side, u.Cell, 1)) c.Taunt(u, e, N(c, u, "taunt_ms"));
                    break;
                case "royal_archer":
                    if (target == null) break;
                    for (int i = 0; i < N(c, u, "hits"); i++) c.DealDamage(u, target, Phys(c, u, "damage"), DamageType.Physical, false, false);
                    break;
                case "court_mage":
                    if (target == null) break;
                    foreach (var e in c.EnemiesWithin(u.Side, target.Cell, N(c, u, "radius"))) c.DealDamage(u, e, Mag(c, u, "damage"), DamageType.Magic, false, false);
                    break;
                case "gladiator":
                    if (target == null) break;
                    c.DealDamage(u, target, Phys(c, u, "damage"), DamageType.Physical, false, false);
                    c.Stun(target, N(c, u, "stun_ms"));
                    break;
                case "high_priestess":
                    foreach (var a in c.LowestAllies(u, N(c, u, "targets"))) c.Heal(u, a, Mag(c, u, "heal"));
                    break;

                // ---------- Rừng Thiêng ----------
                case "sprite":
                    foreach (var a in c.LowestAllies(u, 1))
                    {
                        c.Heal(u, a, Mag(c, u, "heal"));
                        c.AddShield(a, Mag(c, u, "shield"), N(c, u, "shield_ms"));
                    }
                    break;
                case "elf_ranger":
                    if (target == null) break;
                    foreach (var e in c.EnemiesInLine(u, target)) c.DealDamage(u, e, Phys(c, u, "damage"), DamageType.Physical, false, false);
                    break;
                case "treant":
                    c.Heal(u, u, Mag(c, u, "heal"));
                    c.Buff(u, BuffKind.DamageReductionPct, N(c, u, "reduction"), N(c, u, "duration_ms"), StatusKind.DamageReduction);
                    break;
                case "night_blade":
                {
                    var t = c.LowestHpEnemy(u);
                    if (t == null) break;
                    c.LeapNextTo(u, t);
                    for (int i = 0; i < N(c, u, "hits"); i++) c.DealDamage(u, t, Phys(c, u, "damage"), DamageType.Physical, false, false);
                    break;
                }
                case "archdruid":
                    if (target == null) break;
                    foreach (var e in c.EnemiesWithin(u.Side, target.Cell, N(c, u, "radius")))
                    {
                        c.DealDamage(u, e, Mag(c, u, "damage"), DamageType.Magic, false, false);
                        c.Stun(e, N(c, u, "stun_ms"));
                    }
                    break;

                // ---------- Tử Linh ----------
                case "skeleton":
                    if (target == null) break;
                    int hpBefore = target.Hp;
                    c.DealDamage(u, target, Phys(c, u, "damage"), DamageType.Physical, false, false);
                    c.Heal(u, u, (hpBefore - target.Hp) * N(c, u, "lifesteal") / 100);
                    break;
                case "bone_archer":
                    if (target == null) break;
                    c.Burn(u, target, Mag(c, u, "burn"), N(c, u, "duration_ms"));
                    break;
                case "vampire":
                {
                    if (target == null) break;
                    int before = target.Hp;
                    c.DealDamage(u, target, Mag(c, u, "damage"), DamageType.Magic, false, false);
                    c.Heal(u, u, before - target.Hp);
                    break;
                }
                case "death_knight":
                    foreach (var e in c.EnemiesWithin(u.Side, u.Cell, N(c, u, "radius")))
                    {
                        c.DealDamage(u, e, Phys(c, u, "damage"), DamageType.Physical, false, false);
                        c.Buff(e, BuffKind.DamageDealtPct, -N(c, u, "weaken"), N(c, u, "duration_ms"));
                    }
                    break;
                case "lich":
                {
                    var t = target;
                    var hit = new System.Collections.Generic.List<CombatUnit>();
                    int dmg = Mag(c, u, "damage");
                    for (int i = 0; i < N(c, u, "bounces") && t != null; i++)
                    {
                        c.DealDamage(u, t, dmg, DamageType.Magic, false, false);
                        hit.Add(t);
                        dmg = dmg * (100 - N(c, u, "falloff")) / 100;
                        CombatUnit next = null;
                        foreach (var e in c.EnemiesWithin(u.Side, t.Cell, N(c, u, "radius")))
                            if (!hit.Contains(e) && (next == null || Cell.Distance(t.Cell, e.Cell) < Cell.Distance(t.Cell, next.Cell))) next = e;
                        t = next;
                    }
                    break;
                }

                // ---------- Long Tộc ----------
                case "whelp":
                    if (target == null) break;
                    c.DealDamage(u, target, Mag(c, u, "damage"), DamageType.Magic, false, false);
                    break;
                case "drake_knight":
                    if (target == null) break;
                    c.LeapNextTo(u, target);
                    c.Stun(target, N(c, u, "stun_ms"));
                    c.AddShield(u, Mag(c, u, "shield"), N(c, u, "shield_ms"));
                    break;
                case "dragonborn":
                    if (target == null) break;
                    for (int i = 0; i < N(c, u, "hits"); i++) c.DealDamage(u, target, Mag(c, u, "damage"), DamageType.Magic, false, false);
                    break;
                case "shadow_drake":
                {
                    var t = c.FarthestEnemy(u);
                    if (t == null) break;
                    c.LeapNextTo(u, t);
                    c.DealDamage(u, t, Phys(c, u, "damage"), DamageType.Physical, false, false);
                    break;
                }
                case "elder_dragon":
                    foreach (var a in c.Allies(u.Side))
                    {
                        c.Heal(u, a, Mag(c, u, "heal"));
                        c.Buff(a, BuffKind.MagicResist, N(c, u, "magic_resist"), N(c, u, "duration_ms"));
                    }
                    break;

                // ---------- Thú Nhân ----------
                case "panther":
                    if (target == null) break;
                    c.DealDamage(u, target, Phys(c, u, "damage"), DamageType.Physical, false, false);
                    u.NextAttackCrit = true;
                    break;
                case "werewolf":
                    c.Buff(u, BuffKind.AttackSpeedPct, N(c, u, "attack_speed"), N(c, u, "duration_ms"), StatusKind.AttackSpeed);
                    c.Buff(u, BuffKind.LifestealPct, N(c, u, "lifesteal"), N(c, u, "duration_ms"));
                    break;
                case "fox_archer":
                    if (target == null) break;
                    foreach (var e in c.EnemiesWithin(u.Side, target.Cell, N(c, u, "radius"))) c.DealDamage(u, e, Phys(c, u, "damage"), DamageType.Physical, false, false);
                    break;
                case "shaman":
                    foreach (var a in c.AlliesWithin(u.Side, u.Cell, N(c, u, "radius"))) c.Buff(a, BuffKind.AttackSpeedPct, N(c, u, "attack_speed"), N(c, u, "duration_ms"), StatusKind.AttackSpeed);
                    break;
                case "lion_king":
                    foreach (var e in c.EnemiesWithin(u.Side, u.Cell, N(c, u, "radius")))
                    {
                        c.DealDamage(u, e, Mag(c, u, "damage"), DamageType.Magic, false, false);
                        c.Stun(e, N(c, u, "stun_ms"));
                    }
                    foreach (var a in c.Allies(u.Side)) c.Buff(a, BuffKind.Armor, N(c, u, "armor"), N(c, u, "duration_ms"));
                    break;

                // ---------- Người Lùn ----------
                case "dwarf_guard":
                    c.Buff(u, BuffKind.DamageReductionPct, N(c, u, "reduction"), N(c, u, "duration_ms"), StatusKind.DamageReduction);
                    break;
                case "saboteur":
                {
                    var t = c.FarthestEnemy(u);
                    if (t == null) break;
                    foreach (var e in c.EnemiesWithin(u.Side, t.Cell, N(c, u, "radius"))) c.DealDamage(u, e, Mag(c, u, "damage"), DamageType.Magic, false, false);
                    break;
                }
                case "rune_priest":
                    foreach (var a in c.LowestAllies(u, N(c, u, "targets"))) c.AddShield(a, Mag(c, u, "shield"), N(c, u, "shield_ms"));
                    break;
                case "runesmith":
                    if (target == null) break;
                    foreach (var e in c.EnemiesInLine(u, target)) c.DealDamage(u, e, Mag(c, u, "damage"), DamageType.Magic, false, false);
                    break;
                case "gunner":
                {
                    var t = c.DensestEnemy(u);
                    if (t == null) break;
                    foreach (var e in c.EnemiesWithin(u.Side, t.Cell, N(c, u, "radius"))) c.DealDamage(u, e, Mag(c, u, "damage"), DamageType.Magic, false, false);
                    break;
                }
            }
        }
    }
}
