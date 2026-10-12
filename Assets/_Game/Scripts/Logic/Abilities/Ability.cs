namespace Game.Logic
{
    public enum AbilityTrigger
    {
        None,
        OnBattleStart,
        OnFaint,
        OnBuy,
        OnSell,
        /// <summary>Trong trận: bị trúng đòn mà vẫn sống.</summary>
        OnHurt,
        /// <summary>Đầu pha chuẩn bị (sau khi nhận vàng).</summary>
        OnStartTurn,
        /// <summary>Cuối pha chuẩn bị (ngay trước trận) – buff vĩnh viễn.</summary>
        OnEndTurn,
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
        /// <summary>Độ lớn chính của kỹ năng (sát thương, lượng buff, vàng...) ở cấp 1. Chỉnh được để cân bằng.</summary>
        public int Value { get; set; }
        /// <summary>Số mục tiêu / số lần (với kỹ năng có), vd "2 đồng đội". Chỉnh được để cân bằng.</summary>
        public int Count { get; set; }

        protected Ability(int value = 1, int count = 1)
        {
            Value = value;
            Count = count;
        }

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
        public virtual void OnHurt(BattleContext ctx, BattleUnit self) { }
        public virtual void OnStartTurn(ShopContext ctx, UnitInstance self, int boardIndex) { }
        public virtual void OnEndTurn(ShopContext ctx, UnitInstance self, int boardIndex) { }
    }
}
