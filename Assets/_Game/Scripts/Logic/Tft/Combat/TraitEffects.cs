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

            var n = c.TraitN;
            // Số của tộc/hệ ở bậc hiện tại: "_self" cho tướng thuộc tộc/hệ, "_team" cho tướng khác cùng phe.
            int Tier(string id, string key) => n.Tier(id, key, T(id));

            foreach (var u in c.Units)
            {
                if (u.Side != side)
                {
                    int shred = Tier("undead", "shred_enemy");
                    u.ArmorBase -= shred;
                    u.MagicResistBase -= shred;
                    continue;
                }
                if (u.Def == null) continue;
                bool Has(string id) => u.Def.HasTrait(id);
                int Mine(string id, string stat) => Tier(id, Has(id) ? stat + "_self" : stat + "_team");

                int hpPct = Mine("kingdom", "health");
                if (Has("brawler")) hpPct += Tier("brawler", "health_self");
                u.MaxHp = u.MaxHp * (100 + hpPct) / 100;

                u.RegenPctPerSecond += Mine("sylvan", "regen");

                if (Has("dragonkin"))
                {
                    u.MagicResistBase += Tier("dragonkin", "magic_resist_self");
                    u.AbilityPower += Tier("dragonkin", "ability_power_self");
                }

                u.AttackSpeedPct += Mine("beastfolk", "attack_speed");
                if (Has("dwarf")) u.StartShield += Tier("dwarf", "shield_self");
                u.ArmorBase += Mine("guardian", "armor");
                if (Has("ranger")) u.RangerStepPct = Tier("ranger", "attack_speed_step_self");
                if (Has("mage")) u.AbilityPower += Tier("mage", "ability_power_self");

                if (Has("assassin") && T("assassin") > 0)
                {
                    u.LeapAtStart = true;
                    u.CritChance += Tier("assassin", "crit_chance_self");
                    u.CritDamagePct += Tier("assassin", "crit_damage_self");
                }

                u.MagicResistBase += Tier("mystic", "magic_resist_team");
                u.ManaPerSecond += Tier("mystic", "mana_per_second_team");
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

        public static void ApplyStatic(Combat c, CombatUnit u)
        {
            if ((u.Items & ItemFx.Greatblade) != 0) u.DamageDealtPctBase += c.ItemN.Value("greatblade", "damage_dealt");
            if ((u.Items & ItemFx.Spellblade) != 0) u.LifestealBase += c.ItemN.Value("spellblade", "lifesteal");
            if ((u.Items & ItemFx.ManaEdge) != 0) u.ManaPerAttack += c.ItemN.Value("mana_edge", "mana_per_attack");
            if ((u.Items & ItemFx.WizardHat) != 0) u.AbilityPower += c.ItemN.Value("wizard_hat", "ability_power");
            if ((u.Items & ItemFx.SteelShield) != 0) u.DamageReductionBase += c.ItemN.Value("steel_shield", "reduction");
        }

        public static void OnBattleStart(Combat c, CombatUnit u)
        {
            if ((u.Items & ItemFx.Amulet) == 0) return;
            c.AddShield(u, c.ItemN.Value("amulet", "shield"), CombatSimulator.TimeLimitMs);
            u.CcImmuneUntil = c.ItemN.Value("amulet", "cc_immune_ms");
            c.Status(u, StatusKind.CcImmune, u.CcImmuneUntil);
        }

        public static void OnAttackHit(Combat c, CombatUnit u, CombatUnit t, int dmg)
        {
            if ((u.Items & ItemFx.ArcaneCrossbow) != 0) c.DealDamage(u, t, c.ItemN.Value("arcane_crossbow", "magic_on_hit"), DamageType.Magic, false, false);
            if ((u.Items & ItemFx.Stormbow) != 0)
            {
                var next = c.NearestEnemyTo(u.Side, t.Cell, t);
                if (next != null && Cell.Distance(t.Cell, next.Cell) <= c.ItemN.Value("stormbow", "radius"))
                    c.DealDamage(u, next, dmg * c.ItemN.Value("stormbow", "splash") / 100, DamageType.Physical, false, false);
            }
        }

        public static void OnDamaged(Combat c, CombatUnit t, CombatUnit src, bool isAttack)
        {
            if (isAttack && src != null && src.IsAlive && (t.Items & ItemFx.ThornMail) != 0)
                c.DealDamage(t, src, c.ItemN.Value("thorn_mail", "reflect"), DamageType.Magic, false, false);
            if ((t.Items & ItemFx.GuardianSword) != 0 && !t.GuardianSwordUsed && t.IsAlive && t.Hp * 100 < t.MaxHp * c.ItemN.Value("guardian_sword", "threshold"))
            {
                t.GuardianSwordUsed = true;
                c.AddShield(t, t.MaxHp * c.ItemN.Value("guardian_sword", "shield_max_hp") / 100, c.ItemN.Value("guardian_sword", "shield_ms"));
            }
        }

        public static void OnCast(Combat c, CombatUnit u)
        {
            if ((u.Items & ItemFx.Scepter) != 0) c.AddMana(u, c.ItemN.Value("scepter", "mana_on_cast"));
            if ((u.Items & ItemFx.SwiftCharm) != 0)
                c.Buff(u, BuffKind.AttackSpeedPct, c.ItemN.Value("swift_charm", "attack_speed"), c.ItemN.Value("swift_charm", "duration_ms"), StatusKind.AttackSpeed);
        }
    }
}
