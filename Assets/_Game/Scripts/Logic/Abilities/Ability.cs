namespace Game.Logic
{
    public enum AbilityTrigger
    {
        None,
        OnBattleStart,
        OnFaint,
        OnBuy,
        OnSell,
    }

    /// <summary>Ngữ cảnh cho kỹ năng pha chuẩn bị (OnBuy/OnSell).</summary>
    public sealed class ShopContext
    {
        public PlayerState Player { get; }
        public IRandom Random { get; }

        public ShopContext(PlayerState player, IRandom random)
        {
            Player = player;
            Random = random;
        }
    }

    /// <summary>Kỹ năng gắn với UnitDef qua abilityId. Chỉ override hàm ứng với Trigger.</summary>
    public abstract class Ability
    {
        public abstract string Id { get; }
        public abstract AbilityTrigger Trigger { get; }
        /// <summary>Mô tả ngắn để hiển thị.</summary>
        public abstract string Description { get; }

        public virtual void OnBattleStart(BattleContext ctx, BattleUnit self) { }
        public virtual void OnFaint(BattleContext ctx, BattleUnit self) { }
        /// <summary>self đã nằm trên bàn ở boardIndex.</summary>
        public virtual void OnBuy(ShopContext ctx, UnitInstance self, int boardIndex) { }
        /// <summary>self đã bị gỡ khỏi bàn (ô formerIndex đã trống).</summary>
        public virtual void OnSell(ShopContext ctx, UnitInstance self, int formerIndex) { }
    }
}
