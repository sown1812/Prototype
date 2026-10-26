using System.Collections.Generic;

namespace Game.Logic.Tft
{
    /// <summary>Thưởng tộc/hệ (GAME_DESIGN_TFT.md mục 4). Mốc 2 = bậc 1, mốc 4 = bậc 2.</summary>
    internal static class TraitEffects
    {
        /// <summary>Áp chỉ số trước trận cho phe <paramref name="side"/> (gồm cả trừ giáp phe địch của Tử Linh).</summary>
        public static void Apply(Combat c, int side, CombatSetup setup)
        {
            var defs = new List<ChampionDef>();
            foreach (var e in setup.Entries) if (e.Champion != null) defs.Add(e.Champion.Def);
            if (defs.Count == 0) return;
            var tiers = new Dictionary<string, int>();
            foreach (var s in TraitCounter.Count(defs))
                tiers[s.Trait.Id] = s.ActiveThreshold >= 4 ? 2 : s.ActiveThreshold >= 2 ? 1 : 0;
            int T(string id) => tiers.TryGetValue(id, out int t) ? t : 0;

            foreach (var u in c.Units)
            {
                if (u.Side != side)
                {
                    int shred = new[] { 0, 10, 20 }[T("undead")];
                    u.ArmorBase -= shred;
                    u.MagicResistBase -= shred;
                    continue;
                }
                if (u.Def == null) continue;
                bool Has(string id) => u.Def.HasTrait(id);

                int hpPct = 0;
                if (T("kingdom") == 2 || (T("kingdom") == 1 && Has("kingdom"))) hpPct += 20;
                if (Has("brawler")) hpPct += new[] { 0, 30, 70 }[T("brawler")];
                u.MaxHp = u.MaxHp * (100 + hpPct) / 100;

                if (Has("sylvan")) u.RegenPctPerSecond += new[] { 0, 2, 3 }[T("sylvan")];
                else if (T("sylvan") == 2) u.RegenPctPerSecond += 1;

                if (Has("dragonkin"))
                {
                    u.MagicResistBase += new[] { 0, 25, 60 }[T("dragonkin")];
                    u.AbilityPower += new[] { 0, 15, 40 }[T("dragonkin")];
                }

                if (T("beastfolk") == 2) u.AttackSpeedPct += Has("beastfolk") ? 40 : 30;
                else if (T("beastfolk") == 1 && Has("beastfolk")) u.AttackSpeedPct += 20;

                if (Has("dwarf")) u.StartShield += new[] { 0, 200, 350 }[T("dwarf")];

                if (Has("guardian")) u.ArmorBase += new[] { 0, 25, 45 }[T("guardian")];
                else if (T("guardian") == 2) u.ArmorBase += 10;

                if (Has("ranger")) u.RangerStepPct = new[] { 0, 10, 25 }[T("ranger")];
                if (Has("mage")) u.AbilityPower += new[] { 0, 25, 60 }[T("mage")];

                if (Has("assassin") && T("assassin") > 0)
                {
                    u.LeapAtStart = true;
                    u.CritChance += T("assassin") == 2 ? 25 : 15;
                    if (T("assassin") == 2) u.CritDamagePct += 10;
                }

                u.MagicResistBase += new[] { 0, 20, 45 }[T("mystic")];
                if (T("mystic") == 2) u.ManaPerSecond += 5;
            }
        }

        /// <summary>Khiên Người Lùn và cú nhảy của Sát Thủ ngay khi trận bắt đầu.</summary>
        public static void OnBattleStart(Combat c)
        {
            foreach (var u in c.Units)
                if (u.IsAlive && u.StartShield > 0) c.AddShield(u, u.StartShield, CombatSimulator.TimeLimitMs);
            foreach (var u in c.Units)
            {
                if (!u.IsAlive || !u.LeapAtStart) continue;
                var target = c.FarthestEnemy(u);
                if (target != null) c.LeapNextTo(u, target, 300);
            }
        }
    }

    /// <summary>15 hiệu ứng trang bị ghép (GAME_DESIGN_TFT.md mục 6). Chỉ số cộng dồn đã nằm ở ChampionInstance.</summary>
    internal static class ItemEffects
    {
        public static ItemFx FlagOf(string id)
        {
            switch (id)
            {
                case "greatblade": return ItemFx.Greatblade;
                case "windblade": return ItemFx.Windblade;
                case "spellblade": return ItemFx.Spellblade;
                case "mana_edge": return ItemFx.ManaEdge;
                case "guardian_sword": return ItemFx.GuardianSword;
                case "stormbow": return ItemFx.Stormbow;
                case "arcane_crossbow": return ItemFx.ArcaneCrossbow;
                case "swift_charm": return ItemFx.SwiftCharm;
                case "thorn_mail": return ItemFx.ThornMail;
                case "wizard_hat": return ItemFx.WizardHat;
                case "scepter": return ItemFx.Scepter;
                case "flame_cloak": return ItemFx.FlameCloak;
                case "amulet": return ItemFx.Amulet;
                case "steel_shield": return ItemFx.SteelShield;
                default: return ItemFx.None; // thành phần và origin_gem chỉ có chỉ số
            }
        }

        public static void ApplyStatic(CombatUnit u)
        {
            if ((u.Items & ItemFx.Greatblade) != 0) u.DamageDealtPctBase += 20;
            if ((u.Items & ItemFx.Spellblade) != 0) u.LifestealBase += 20;
            if ((u.Items & ItemFx.ManaEdge) != 0) u.ManaPerAttack += 5;
            if ((u.Items & ItemFx.WizardHat) != 0) u.AbilityPower += 20;
            if ((u.Items & ItemFx.SteelShield) != 0) u.DamageReductionBase += 10;
        }

        public static void OnBattleStart(Combat c, CombatUnit u)
        {
            if ((u.Items & ItemFx.Amulet) == 0) return;
            c.AddShield(u, 300, CombatSimulator.TimeLimitMs);
            u.CcImmuneUntil = 4000;
            c.Status(u, StatusKind.CcImmune, 4000);
        }

        public static void OnAttackHit(Combat c, CombatUnit u, CombatUnit t, int dmg)
        {
            if ((u.Items & ItemFx.ArcaneCrossbow) != 0) c.DealDamage(u, t, 30, DamageType.Magic, false, false);
            if ((u.Items & ItemFx.Stormbow) != 0)
            {
                var next = c.NearestEnemyTo(u.Side, t.Cell, t);
                if (next != null && Cell.Distance(t.Cell, next.Cell) <= 2) c.DealDamage(u, next, dmg / 2, DamageType.Physical, false, false);
            }
        }

        public static void OnDamaged(Combat c, CombatUnit t, CombatUnit src, bool isAttack)
        {
            if (isAttack && src != null && src.IsAlive && (t.Items & ItemFx.ThornMail) != 0)
                c.DealDamage(t, src, 20, DamageType.Magic, false, false);
            if ((t.Items & ItemFx.GuardianSword) != 0 && !t.GuardianSwordUsed && t.IsAlive && t.Hp * 100 < t.MaxHp * 40)
            {
                t.GuardianSwordUsed = true;
                c.AddShield(t, t.MaxHp / 4, 5000);
            }
        }

        public static void OnCast(Combat c, CombatUnit u)
        {
            if ((u.Items & ItemFx.Scepter) != 0) c.AddMana(u, 15);
            if ((u.Items & ItemFx.SwiftCharm) != 0) c.Buff(u, BuffKind.AttackSpeedPct, 30, 3000, StatusKind.AttackSpeed);
        }
    }
}
