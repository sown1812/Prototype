using System.Collections.Generic;

namespace Game.Logic
{
    /// <summary>Id kỹ năng của bộ 12 con giáp + thú văn hoá Việt.</summary>
    public static class AbilityIds2
    {
        public const string FaintSummonToad = "faint_summon_toad";
        public const string EndTurnGrowSelf = "end_turn_grow_self";
        public const string StartTurnGold = "start_turn_gold";
        public const string HurtAttackSelf = "hurt_attack_self";
        public const string StartZodiacGuard = "start_zodiac_guard";
        public const string EndTurnHealthTwo = "end_turn_health_two";
        public const string EndTurnBuffFront = "end_turn_buff_front";
        public const string EndTurnBank = "end_turn_bank";
        public const string HurtRetaliate = "hurt_retaliate";
        public const string StartRally = "start_rally";
        public const string HurtBuffBehind = "hurt_buff_behind";
        public const string BuyExpRandom = "buy_exp_random";
        public const string StartDamageFrontTwo = "start_damage_front_two";
        public const string StartFortify = "start_fortify";
        public const string FaintStrikeFront = "faint_strike_front";
        public const string StartZodiacBlessing = "start_zodiac_blessing";
        public const string FaintRebirth = "faint_rebirth";
        public const string StartShieldFront = "start_shield_front";
        public const string EndTurnBuffAll = "end_turn_buff_all";
        public const string BuyBuffAll = "buy_buff_all";
    }

    /// <summary>Đơn vị chỉ xuất hiện do triệu hồi (tier 0 – không bán trong shop).</summary>
    public static class SummonDefs
    {
        public static readonly UnitDef ToadBaby = new UnitDef("toad_baby", "Cóc con", 1, 1, 0);
        public static readonly UnitDef PhoenixChick = new UnitDef("phoenix_chick", "Phượng non", 3, 3, 0);
    }

    // ---------- Trong trận ----------

    public sealed class FaintSummonToad : Ability
    {
        public override string Id => AbilityIds2.FaintSummonToad;
        public override AbilityTrigger Trigger => AbilityTrigger.OnFaint;
        public override string Description => "Bị hạ: triệu hồi Cóc con 1/1 (×cấp).";
        public override void OnFaint(BattleContext ctx, BattleUnit self) =>
            ctx.Summon(self, SummonDefs.ToadBaby, self.Level, self.Level);
    }

    public sealed class FaintRebirth : Ability
    {
        public override string Id => AbilityIds2.FaintRebirth;
        public override AbilityTrigger Trigger => AbilityTrigger.OnFaint;
        public override string Description => "Bị hạ: tái sinh thành Phượng non 3/3 (×cấp).";
        public override void OnFaint(BattleContext ctx, BattleUnit self) =>
            ctx.Summon(self, SummonDefs.PhoenixChick, 3 * self.Level, 3 * self.Level);
    }

    public sealed class FaintStrikeFront : Ability
    {
        public override string Id => AbilityIds2.FaintStrikeFront;
        public override AbilityTrigger Trigger => AbilityTrigger.OnFaint;
        public override string Description => "Bị hạ: gây sát thương bằng công của mình lên địch đầu hàng.";
        public override void OnFaint(BattleContext ctx, BattleUnit self)
        {
            var enemies = ctx.Enemies(self);
            if (enemies.Count > 0) ctx.DealDamage(self, enemies[0], self.Attack);
        }
    }

    public sealed class HurtAttackSelf : Ability
    {
        public override string Id => AbilityIds2.HurtAttackSelf;
        public override AbilityTrigger Trigger => AbilityTrigger.OnHurt;
        public override string Description => "Bị thương: +2 công cho bản thân (×cấp).";
        public override void OnHurt(BattleContext ctx, BattleUnit self) => ctx.Buff(self, self, 2 * self.Level, 0);
    }

    public sealed class HurtRetaliate : Ability
    {
        public override string Id => AbilityIds2.HurtRetaliate;
        public override AbilityTrigger Trigger => AbilityTrigger.OnHurt;
        public override string Description => "Bị thương: 3 sát thương lên 1 địch ngẫu nhiên (×cấp).";
        public override void OnHurt(BattleContext ctx, BattleUnit self)
        {
            var picked = ctx.PickRandom(ctx.Enemies(self), 1);
            if (picked.Count > 0) ctx.DealDamage(self, picked[0], 3 * self.Level);
        }
    }

    public sealed class HurtBuffBehind : Ability
    {
        public override string Id => AbilityIds2.HurtBuffBehind;
        public override AbilityTrigger Trigger => AbilityTrigger.OnHurt;
        public override string Description => "Bị thương: +1/+1 cho con phía sau (×cấp).";
        public override void OnHurt(BattleContext ctx, BattleUnit self) =>
            ctx.Buff(self, ctx.UnitBehind(self), self.Level, self.Level);
    }

    public sealed class StartZodiacGuard : Ability
    {
        public override string Id => AbilityIds2.StartZodiacGuard;
        public override AbilityTrigger Trigger => AbilityTrigger.OnBattleStart;
        public override string Description => "Bắt đầu trận: +2 máu cho mọi con giáp đồng đội (×cấp).";
        public override void OnBattleStart(BattleContext ctx, BattleUnit self)
        {
            foreach (var u in ctx.Allies(self, true))
                if (u.Def.IsZodiac) ctx.Buff(self, u, 0, 2 * self.Level);
        }
    }

    public sealed class StartZodiacBlessing : Ability
    {
        public override string Id => AbilityIds2.StartZodiacBlessing;
        public override AbilityTrigger Trigger => AbilityTrigger.OnBattleStart;
        public override string Description => "Bắt đầu trận: +2/+2 cho mọi con giáp đồng đội khác (×cấp).";
        public override void OnBattleStart(BattleContext ctx, BattleUnit self)
        {
            foreach (var u in ctx.Allies(self))
                if (u.Def.IsZodiac) ctx.Buff(self, u, 2 * self.Level, 2 * self.Level);
        }
    }

    public sealed class StartRally : Ability
    {
        public override string Id => AbilityIds2.StartRally;
        public override AbilityTrigger Trigger => AbilityTrigger.OnBattleStart;
        public override string Description => "Bắt đầu trận: +1 công cho mọi đồng đội (×cấp).";
        public override void OnBattleStart(BattleContext ctx, BattleUnit self)
        {
            foreach (var u in ctx.Allies(self)) ctx.Buff(self, u, self.Level, 0);
        }
    }

    public sealed class StartDamageFrontTwo : Ability
    {
        public override string Id => AbilityIds2.StartDamageFrontTwo;
        public override AbilityTrigger Trigger => AbilityTrigger.OnBattleStart;
        public override string Description => "Bắt đầu trận: 2 sát thương lên 2 địch đầu hàng (×cấp).";
        public override void OnBattleStart(BattleContext ctx, BattleUnit self)
        {
            var enemies = ctx.Enemies(self);
            for (int i = 0; i < 2 && i < enemies.Count; i++) ctx.DealDamage(self, enemies[i], 2 * self.Level);
        }
    }

    public sealed class StartFortify : Ability
    {
        public override string Id => AbilityIds2.StartFortify;
        public override AbilityTrigger Trigger => AbilityTrigger.OnBattleStart;
        public override string Description => "Bắt đầu trận: +3 máu cho bản thân và con phía sau (×cấp).";
        public override void OnBattleStart(BattleContext ctx, BattleUnit self)
        {
            var behind = ctx.UnitBehind(self);
            ctx.Buff(self, self, 0, 3 * self.Level);
            ctx.Buff(self, behind, 0, 3 * self.Level);
        }
    }

    public sealed class StartShieldFront : Ability
    {
        public override string Id => AbilityIds2.StartShieldFront;
        public override AbilityTrigger Trigger => AbilityTrigger.OnBattleStart;
        public override string Description => "Bắt đầu trận: +4 máu cho 2 đồng đội đầu hàng (×cấp).";
        public override void OnBattleStart(BattleContext ctx, BattleUnit self)
        {
            var allies = ctx.Allies(self, true);
            for (int i = 0; i < 2 && i < allies.Count; i++) ctx.Buff(self, allies[i], 0, 4 * self.Level);
        }
    }

    // ---------- Pha chuẩn bị ----------

    public sealed class StartTurnGold : Ability
    {
        public override string Id => AbilityIds2.StartTurnGold;
        public override AbilityTrigger Trigger => AbilityTrigger.OnStartTurn;
        public override string Description => "Đầu lượt: +1 vàng (×cấp).";
        public override void OnStartTurn(ShopContext ctx, UnitInstance self, int boardIndex) => ctx.Player.Gold += self.Level;
    }

    public sealed class EndTurnGrowSelf : Ability
    {
        public override string Id => AbilityIds2.EndTurnGrowSelf;
        public override AbilityTrigger Trigger => AbilityTrigger.OnEndTurn;
        public override string Description => "Cuối lượt: tự +1/+1 (×cấp).";
        public override void OnEndTurn(ShopContext ctx, UnitInstance self, int boardIndex) => self.AddBuff(self.Level, self.Level);
    }

    public sealed class EndTurnHealthTwo : Ability
    {
        public override string Id => AbilityIds2.EndTurnHealthTwo;
        public override AbilityTrigger Trigger => AbilityTrigger.OnEndTurn;
        public override string Description => "Cuối lượt: +1 máu cho 2 đồng đội ngẫu nhiên (×cấp).";
        public override void OnEndTurn(ShopContext ctx, UnitInstance self, int boardIndex)
        {
            var pool = ShopAbilityUtil.OtherUnits(ctx.Player, self);
            for (int n = 0; n < 2 && pool.Count > 0; n++)
            {
                int i = ctx.Random.Next(pool.Count);
                pool[i].AddBuff(0, self.Level);
                pool.RemoveAt(i);
            }
        }
    }

    public sealed class EndTurnBuffFront : Ability
    {
        public override string Id => AbilityIds2.EndTurnBuffFront;
        public override AbilityTrigger Trigger => AbilityTrigger.OnEndTurn;
        public override string Description => "Cuối lượt: +2/+2 cho đồng đội đứng đầu (×cấp).";
        public override void OnEndTurn(ShopContext ctx, UnitInstance self, int boardIndex)
        {
            foreach (var u in ctx.Player.Board)
            {
                if (u == null || u == self) continue;
                u.AddBuff(2 * self.Level, 2 * self.Level);
                return;
            }
        }
    }

    public sealed class EndTurnBank : Ability
    {
        public override string Id => AbilityIds2.EndTurnBank;
        public override AbilityTrigger Trigger => AbilityTrigger.OnEndTurn;
        public override string Description => "Cuối lượt: +1/+1 cho bản thân mỗi 2 vàng chưa tiêu, tối đa 3 lần (×cấp).";
        public override void OnEndTurn(ShopContext ctx, UnitInstance self, int boardIndex)
        {
            int times = ctx.Player.Gold / 2;
            if (times > 3) times = 3;
            self.AddBuff(times * self.Level, times * self.Level);
        }
    }

    public sealed class EndTurnBuffAll : Ability
    {
        public override string Id => AbilityIds2.EndTurnBuffAll;
        public override AbilityTrigger Trigger => AbilityTrigger.OnEndTurn;
        public override string Description => "Cuối lượt: +1/+1 cho mọi đồng đội khác (×cấp).";
        public override void OnEndTurn(ShopContext ctx, UnitInstance self, int boardIndex)
        {
            foreach (var u in ShopAbilityUtil.OtherUnits(ctx.Player, self)) u.AddBuff(self.Level, self.Level);
        }
    }

    public sealed class BuyExpRandom : Ability
    {
        public override string Id => AbilityIds2.BuyExpRandom;
        public override AbilityTrigger Trigger => AbilityTrigger.OnBuy;
        public override string Description => "Khi mua: +1 kinh nghiệm cho 1 đồng đội ngẫu nhiên (×cấp).";
        public override void OnBuy(ShopContext ctx, UnitInstance self, int boardIndex)
        {
            var others = ShopAbilityUtil.OtherUnits(ctx.Player, self);
            if (others.Count > 0) others[ctx.Random.Next(others.Count)].AddExp(self.Level);
        }
    }

    public sealed class BuyBuffAll : Ability
    {
        public override string Id => AbilityIds2.BuyBuffAll;
        public override AbilityTrigger Trigger => AbilityTrigger.OnBuy;
        public override string Description => "Khi mua: +1/+1 cho mọi đồng đội (×cấp).";
        public override void OnBuy(ShopContext ctx, UnitInstance self, int boardIndex)
        {
            foreach (var u in ShopAbilityUtil.OtherUnits(ctx.Player, self)) u.AddBuff(self.Level, self.Level);
        }
    }

    public static class ZodiacAbilities
    {
        public static IEnumerable<Ability> All()
        {
            yield return new FaintSummonToad();
            yield return new FaintRebirth();
            yield return new FaintStrikeFront();
            yield return new HurtAttackSelf();
            yield return new HurtRetaliate();
            yield return new HurtBuffBehind();
            yield return new StartZodiacGuard();
            yield return new StartZodiacBlessing();
            yield return new StartRally();
            yield return new StartDamageFrontTwo();
            yield return new StartFortify();
            yield return new StartShieldFront();
            yield return new StartTurnGold();
            yield return new EndTurnGrowSelf();
            yield return new EndTurnHealthTwo();
            yield return new EndTurnBuffFront();
            yield return new EndTurnBank();
            yield return new EndTurnBuffAll();
            yield return new BuyExpRandom();
            yield return new BuyBuffAll();
        }
    }
}
