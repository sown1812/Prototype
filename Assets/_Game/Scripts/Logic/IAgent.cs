namespace Game.Logic
{
    /// <summary>
    /// Người chơi máy: thao tác pha chuẩn bị trên shop được giao (mua, bán, xếp...).
    /// Không gọi shop.EndTurn – bên gọi (Match/GameLoop/công cụ cân bằng) lo việc đó.
    /// </summary>
    public interface IAgent
    {
        void Act(ShopLogic shop);
    }
}
