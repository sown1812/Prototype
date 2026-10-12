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
        public FaintSummonToad() : base(1) { }
        public override string Id => AbilityIds2.FaintSummonToad;
        public override AbilityTrigger Trigger => AbilityTrigger.OnFaint;
        public override string Description => $"Bị hạ: triệu hồi Cóc con {Value}/{Value} (×cấp).";
        public override void OnFaint(BattleContext ctx, BattleUnit self) =>
            ctx.Summon(self, SummonDefs.ToadBaby, Value * self.Level, Value * self.Level);
    }

    public sealed class FaintRebirth : Ability
    {
        public FaintRebirth() : base(3) { }
        public override string Id => AbilityIds2.FaintRebirth;
        public override AbilityTrigger Trigger => AbilityTrigger.OnFaint;
        public override string Description => $"Bị hạ: tái sinh thành Phượng non {Value}/{Value} (×cấp).";
        public override void OnFaint(BattleContext ctx, BattleUnit self) =>
            ctx.Summon(self, SummonDefs.PhoenixChick, Value * self.Level, Value * self.Level);
    }

    public sealed class FaintStrikeFront : Ability
    {
        public FaintStrikeFront() : base(100) { }
        public override string Id => AbilityIds2.FaintStrikeFront;
        public override AbilityTrigger Trigger => AbilityTrigger.OnFaint;
        public override string Description => "Bị hạ: gây sát thương bằng công của mình lên địch đầu hàng.";
        public override void OnFaint(BattleContext ctx, BattleUnit self)
        {
            var enemies = ctx.Enemies(self);
            if (enemies.Count > 0) ctx.DealDamage(self, enemies[0], self.Attack * Value / 100);
        }
    }

    public sealed class HurtAttackSelf : Ability
    {
        public HurtAttackSelf() : base(2) { }
        public override string Id => AbilityIds2.HurtAttackSelf;
        public override AbilityTrigger Trigger => AbilityTrigger.OnHurt;
        public override string Description => $"Bị thương: +{Value} công cho bản thân (×cấp).";
        public override void OnHurt(BattleContext ctx, BattleUnit self) => ctx.Buff(self, self, Value * self.Level, 0);
    }

    public sealed class HurtRetaliate : Ability
    {
        public HurtRetaliate() : base(3) { }
        public override string Id => AbilityIds2.HurtRetaliate;
        public override AbilityTrigger Trigger => AbilityTrigger.OnHurt;
        public override string Description => $"Bị thương: {Value} sát thương lên 1 địch ngẫu nhiên (×cấp).";
        public override void OnHurt(BattleContext ctx, BattleUnit self)
        {
            var picked = ctx.PickRandom(ctx.Enemies(self), 1);
            if (picked.Count > 0) ctx.DealDamage(self, picked[0], Value * self.Level);
        }
    }

    public sealed class HurtBuffBehind : Ability
    {
        public HurtBuffBehind() : base(1) { }
        public override string Id => AbilityIds2.HurtBuffBehind;
        public override AbilityTrigger Trigger => AbilityTrigger.OnHurt;
        public override string Description => $"Bị thương: +{Value}/+{Value} cho con phía sau (×cấp).";
        public override void OnHurt(BattleContext ctx, BattleUnit self) =>
            ctx.Buff(self, ctx.UnitBehind(self), Value * self.Level, Value * self.Level);
    }

    public sealed class StartZodiacGuard : Ability
    {
        public StartZodiacGuard() : base(2) { }
        public override string Id => AbilityIds2.StartZodiacGuard;
        public override AbilityTrigger Trigger => AbilityTrigger.OnBattleStart;
        public override string Description => $"Bắt đầu trận: +{Value} máu cho mọi con giáp đồng đội (×cấp).";
        public override void OnBattleStart(BattleContext ctx, BattleUnit self)
        {
            foreach (var u in ctx.Allies(self, true))
                if (u.Def.IsZodiac) ctx.Buff(self, u, 0, Value * self.Level);
        }
    }

    public sealed class StartZodiacBlessing : Ability
    {
        public StartZodiacBlessing() : base(2) { }
        public override string Id => AbilityIds2.StartZodiacBlessing;
        public override AbilityTrigger Trigger => AbilityTrigger.OnBattleStart;
        public override string Description => $"Bắt đầu trận: +{Value}/+{Value} cho mọi con giáp đồng đội khác (×cấp).";
        public override void OnBattleStart(BattleContext ctx, BattleUnit self)
        {
            foreach (var u in ctx.Allies(self))
                if (u.Def.IsZodiac) ctx.Buff(self, u, Value * self.Level, Value * self.Level);
        }
    }

    public sealed class StartRally : Ability
    {
        public StartRally() : base(1) { }
        public override string Id => AbilityIds2.StartRally;
        public override AbilityTrigger Trigger => AbilityTrigger.OnBattleStart;
        public override string Description => $"Bắt đầu trận: +{Value} công cho mọi đồng đội (×cấp).";
        public override void OnBattleStart(BattleContext ctx, BattleUnit self)
        {
            foreach (var u in ctx.Allies(self)) ctx.Buff(self, u, Value * self.Level, 0);
        }
    }

    public sealed class StartDamageFrontTwo : Ability
    {
        public StartDamageFrontTwo() : base(2, 2) { }
        public override string Id => AbilityIds2.StartDamageFrontTwo;
        public override AbilityTrigger Trigger => AbilityTrigger.OnBattleStart;
        public override string Description => $"Bắt đầu trận: {Value} sát thương lên {Count} địch đầu hàng (×cấp).";
        public override void OnBattleStart(BattleContext ctx, BattleUnit self)
        {
            var enemies = ctx.Enemies(self);
            for (int i = 0; i < Count && i < enemies.Count; i++) ctx.DealDamage(self, enemies[i], Value * self.Level);
        }
    }

    public sealed class StartFortify : Ability
    {
        public StartFortify() : base(3) { }
        public override string Id => AbilityIds2.StartFortify;
        public override AbilityTrigger Trigger => AbilityTrigger.OnBattleStart;
        public override string Description => $"Bắt đầu trận: +{Value} máu cho bản thân và con phía sau (×cấp).";
        public override void OnBattleStart(BattleContext ctx, BattleUnit self)
        {
            var behind = ctx.UnitBehind(self);
            ctx.Buff(self, self, 0, Value * self.Level);
            ctx.Buff(self, behind, 0, Value * self.Level);
        }
    }

    public sealed class StartShieldFront : Ability
    {
        public StartShieldFront() : base(4, 2) { }
        public override string Id => AbilityIds2.StartShieldFront;
        public override AbilityTrigger Trigger => AbilityTrigger.OnBattleStart;
        public override string Description => $"Bắt đầu trận: +{Value} máu cho {Count} đồng đội đầu hàng (×cấp).";
        public override void OnBattleStart(BattleContext ctx, BattleUnit self)
        {
            var allies = ctx.Allies(self, true);
            for (int i = 0; i < Count && i < allies.Count; i++) ctx.Buff(self, allies[i], 0, Value * self.Level);
        }
    }

    // ---------- Pha chuẩn bị ----------

    public sealed class StartTurnGold : Ability
    {
        public StartTurnGold() : base(1) { }
        public override string Id => AbilityIds2.StartTurnGold;
        public override AbilityTrigger Trigger => AbilityTrigger.OnStartTurn;
        public override string Description => $"Đầu lượt: +{Value} vàng (×cấp).";
        public override void OnStartTurn(ShopContext ctx, UnitInstance self, int boardIndex) => ctx.Player.Gold += Value * self.Level;
    }

    public sealed class EndTurnGrowSelf : Ability
    {
        public EndTurnGrowSelf() : base(1) { }
        public override string Id => AbilityIds2.EndTurnGrowSelf;
        public override AbilityTrigger Trigger => AbilityTrigger.OnEndTurn;
        public override string Description => $"Cuối lượt: tự +{Value} máu (×cấp).";
        public override void OnEndTurn(ShopContext ctx, UnitInstance self, int boardIndex) => self.AddBuff(0, Value * self.Level);
    }

    public sealed class EndTurnHealthTwo : Ability
    {
        public EndTurnHealthTwo() : base(1, 2) { }
        public override string Id => AbilityIds2.EndTurnHealthTwo;
        public override AbilityTrigger Trigger => AbilityTrigger.OnEndTurn;
        public override string Description => $"Cuối lượt: +{Value} máu cho {Count} đồng đội ngẫu nhiên (×cấp).";
        public override void OnEndTurn(ShopContext ctx, UnitInstance self, int boardIndex)
        {
            var pool = ShopAbilityUtil.OtherUnits(ctx.Player, self);
            for (int n = 0; n < Count && pool.Count > 0; n++)
            {
                int i = ctx.Random.Next(pool.Count);
                pool[i].AddBuff(0, Value * self.Level);
                pool.RemoveAt(i);
            }
        }
    }

    public sealed class EndTurnBuffFront : Ability
    {
        public EndTurnBuffFront() : base(1) { }
        public override string Id => AbilityIds2.EndTurnBuffFront;
        public override AbilityTrigger Trigger => AbilityTrigger.OnEndTurn;
        public override string Description => $"Cuối lượt: +{Value}/+{Value} cho đồng đội đứng đầu (×cấp).";
        public override void OnEndTurn(ShopContext ctx, UnitInstance self, int boardIndex)
        {
            foreach (var u in ctx.Player.Board)
            {
                if (u == null || u == self) continue;
                u.AddBuff(Value * self.Level, Value * self.Level);
                return;
            }
        }
    }

    public sealed class EndTurnBank : Ability
    {
        public EndTurnBank() : base(1, 3) { }
        public override string Id => AbilityIds2.EndTurnBank;
        public override AbilityTrigger Trigger => AbilityTrigger.OnEndTurn;
        public override string Description => $"Cuối lượt: +{Value}/+{Value} cho bản thân mỗi 2 vàng chưa tiêu, tối đa {Count} lần (×cấp).";
        public override void OnEndTurn(ShopContext ctx, UnitInstance self, int boardIndex)
        {
            int times = ctx.Player.Gold / 2;
            if (times > Count) times = Count;
            self.AddBuff(times * Value * self.Level, times * Value * self.Level);
        }
    }

    public sealed class EndTurnBuffAll : Ability
    {
        public EndTurnBuffAll() : base(1) { }
        public override string Id => AbilityIds2.EndTurnBuffAll;
        public override AbilityTrigger Trigger => AbilityTrigger.OnEndTurn;
        public override string Description => $"Cuối lượt: +{Value}/+{Value} cho mọi đồng đội khác (×cấp).";
        public override void OnEndTurn(ShopContext ctx, UnitInstance self, int boardIndex)
        {
            foreach (var u in ShopAbilityUtil.OtherUnits(ctx.Player, self)) u.AddBuff(Value * self.Level, Value * self.Level);
        }
    }

    public sealed class BuyExpRandom : Ability
    {
        public BuyExpRandom() : base(1) { }
        public override string Id => AbilityIds2.BuyExpRandom;
        public override AbilityTrigger Trigger => AbilityTrigger.OnBuy;
        public override string Description => $"Khi mua: +{Value} kinh nghiệm cho 1 đồng đội ngẫu nhiên (×cấp).";
        public override void OnBuy(ShopContext ctx, UnitInstance self, int boardIndex)
        {
            var others = ShopAbilityUtil.OtherUnits(ctx.Player, self);
            if (others.Count > 0) others[ctx.Random.Next(others.Count)].AddExp(Value * self.Level);
        }
    }

    public sealed class BuyBuffAll : Ability
    {
        public BuyBuffAll() : base(1) { }
        public override string Id => AbilityIds2.BuyBuffAll;
        public override AbilityTrigger Trigger => AbilityTrigger.OnBuy;
        public override string Description => $"Khi mua: +{Value}/+{Value} cho mọi đồng đội (×cấp).";
        public override void OnBuy(ShopContext ctx, UnitInstance self, int boardIndex)
        {
            foreach (var u in ShopAbilityUtil.OtherUnits(ctx.Player, self)) u.AddBuff(Value * self.Level, Value * self.Level);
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
