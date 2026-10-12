using System.Collections.Generic;

namespace Game.Logic
{
    /// <summary>Id kỹ năng dùng trong UnitData.abilityId.</summary>
    public static class AbilityIds
    {
        public const string FaintAttackBehind = "faint_attack_behind";
        public const string FaintHealthBehind = "faint_health_behind";
        public const string FaintBuffTwoBehind = "faint_buff_two_behind";
        public const string FaintDamageAll = "faint_damage_all";
        public const string StartSnipeRandom = "start_snipe_random";
        public const string StartSnipeLast = "start_snipe_last";
        public const string StartBuffAhead = "start_buff_ahead";
        public const string BuyBuffRandom = "buy_buff_random";
        public const string SellGold = "sell_gold";
        public const string SellHealthTwo = "sell_health_two";
    }

    /// <summary>Khi bị hạ: +2 công cho con phía sau.</summary>
    public sealed class FaintAttackBehind : Ability
    {
        public override string Id => AbilityIds.FaintAttackBehind;
        public override AbilityTrigger Trigger => AbilityTrigger.OnFaint;
        public override string Description => "Bị hạ: +2 công cho con phía sau (×cấp).";

        public override void OnFaint(BattleContext ctx, BattleUnit self) =>
            ctx.Buff(self, ctx.UnitBehind(self), 2 * self.Level, 0);
    }

    /// <summary>Khi bị hạ: +3 máu cho con phía sau.</summary>
    public sealed class FaintHealthBehind : Ability
    {
        public override string Id => AbilityIds.FaintHealthBehind;
        public override AbilityTrigger Trigger => AbilityTrigger.OnFaint;
        public override string Description => "Bị hạ: +3 máu cho con phía sau (×cấp).";

        public override void OnFaint(BattleContext ctx, BattleUnit self) =>
            ctx.Buff(self, ctx.UnitBehind(self), 0, 3 * self.Level);
    }

    /// <summary>Khi bị hạ: +1/+1 cho 2 con phía sau.</summary>
    public sealed class FaintBuffTwoBehind : Ability
    {
        public override string Id => AbilityIds.FaintBuffTwoBehind;
        public override AbilityTrigger Trigger => AbilityTrigger.OnFaint;
        public override string Description => "Bị hạ: +1/+1 cho 2 con phía sau (×cấp).";

        public override void OnFaint(BattleContext ctx, BattleUnit self)
        {
            var first = ctx.UnitBehind(self);
            if (first == null) return;
            var second = ctx.UnitBehind(first);
            int n = self.Level;
            ctx.Buff(self, first, n, n);
            ctx.Buff(self, second, n, n);
        }
    }

    /// <summary>Khi bị hạ: 2 sát thương lên mọi con còn sống (cả hai bên).</summary>
    public sealed class FaintDamageAll : Ability
    {
        public override string Id => AbilityIds.FaintDamageAll;
        public override AbilityTrigger Trigger => AbilityTrigger.OnFaint;
        public override string Description => "Bị hạ: 2 sát thương lên TẤT CẢ quân (×cấp).";

        public override void OnFaint(BattleContext ctx, BattleUnit self)
        {
            var targets = new List<BattleUnit>(ctx.Alive(BattleSide.A));
            targets.AddRange(ctx.Alive(BattleSide.B));
            foreach (var t in targets) ctx.DealDamage(self, t, 2 * self.Level);
        }
    }

    /// <summary>Bắt đầu trận: 1 sát thương lên 1 địch ngẫu nhiên.</summary>
    public sealed class StartSnipeRandom : Ability
    {
        public override string Id => AbilityIds.StartSnipeRandom;
        public override AbilityTrigger Trigger => AbilityTrigger.OnBattleStart;
        public override string Description => "Bắt đầu trận: 1 sát thương lên N địch ngẫu nhiên (N = cấp).";

        public override void OnBattleStart(BattleContext ctx, BattleUnit self)
        {
            foreach (var target in ctx.PickRandom(ctx.Enemies(self), self.Level))
                ctx.DealDamage(self, target, 1);
        }
    }

    /// <summary>Bắt đầu trận: 3 sát thương lên con cuối hàng địch.</summary>
    public sealed class StartSnipeLast : Ability
    {
        public override string Id => AbilityIds.StartSnipeLast;
        public override AbilityTrigger Trigger => AbilityTrigger.OnBattleStart;
        public override string Description => "Bắt đầu trận: 3 sát thương lên con cuối hàng địch (×cấp).";

        public override void OnBattleStart(BattleContext ctx, BattleUnit self)
        {
            var enemies = ctx.Enemies(self);
            if (enemies.Count > 0) ctx.DealDamage(self, enemies[enemies.Count - 1], 3 * self.Level);
        }
    }

    /// <summary>Bắt đầu trận: cho con phía trước thêm công bằng 1/2 công bản thân (tối thiểu 1).</summary>
    public sealed class StartBuffAhead : Ability
    {
        public override string Id => AbilityIds.StartBuffAhead;
        public override AbilityTrigger Trigger => AbilityTrigger.OnBattleStart;
        public override string Description => "Bắt đầu trận: con phía trước + (1/2 công của mình ×cấp).";

        public override void OnBattleStart(BattleContext ctx, BattleUnit self)
        {
            int amount = self.Attack / 2;
            if (amount < 1) amount = 1;
            amount *= self.Level;
            ctx.Buff(self, ctx.UnitAhead(self), amount, 0);
        }
    }

    /// <summary>Khi mua: +1/+1 vĩnh viễn cho 1 đồng đội ngẫu nhiên.</summary>
    public sealed class BuyBuffRandom : Ability
    {
        public override string Id => AbilityIds.BuyBuffRandom;
        public override AbilityTrigger Trigger => AbilityTrigger.OnBuy;
        public override string Description => "Khi mua: +1/+1 cho 1 đồng đội ngẫu nhiên (×cấp).";

        public override void OnBuy(ShopContext ctx, UnitInstance self, int boardIndex)
        {
            var others = ShopAbilityUtil.OtherUnits(ctx.Player, self);
            if (others.Count == 0) return;
            others[ctx.Random.Next(others.Count)].AddBuff(self.Level, self.Level);
        }
    }

    /// <summary>Khi bán: +1 vàng.</summary>
    public sealed class SellGold : Ability
    {
        public override string Id => AbilityIds.SellGold;
        public override AbilityTrigger Trigger => AbilityTrigger.OnSell;
        public override string Description => "Khi bán: +1 vàng (×cấp).";

        public override void OnSell(ShopContext ctx, UnitInstance self, int formerIndex) =>
            ctx.Player.Gold += self.Level;
    }

    /// <summary>Khi bán: +1 máu vĩnh viễn cho 2 đồng đội ngẫu nhiên.</summary>
    public sealed class SellHealthTwo : Ability
    {
        public override string Id => AbilityIds.SellHealthTwo;
        public override AbilityTrigger Trigger => AbilityTrigger.OnSell;
        public override string Description => "Khi bán: +1 máu cho 2 đồng đội ngẫu nhiên (×cấp).";

        public override void OnSell(ShopContext ctx, UnitInstance self, int formerIndex)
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

    internal static class ShopAbilityUtil
    {
        public static List<UnitInstance> OtherUnits(PlayerState player, UnitInstance self)
        {
            var list = new List<UnitInstance>();
            foreach (var u in player.Board)
                if (u != null && u != self) list.Add(u);
            return list;
        }
    }
}
