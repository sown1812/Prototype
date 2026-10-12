using System.Collections.Generic;

namespace Game.Logic
{
    /// <summary>
    /// Thao tác pha chuẩn bị mà View gọi. Offline: ShopLogic. Online: OnlineShop (gửi lên server, server có quyền quyết định).
    /// </summary>
    public interface IShopActions
    {
        PlayerState State { get; }
        IReadOnlyList<AbilityActivation> LastActivations { get; }
        int LastLevelUpIndex { get; }

        ShopResult CheckBuy(int shopIndex, int boardIndex);
        ShopResult Buy(int shopIndex, int boardIndex);
        ShopResult BuyFood(int foodIndex, int boardIndex);
        ShopResult Sell(int boardIndex);
        ShopResult Reroll();
        ShopResult Swap(int a, int b);
        ShopResult Merge(int from, int to);
        ShopResult MoveOrMerge(int from, int to);
        ShopResult ToggleFreeze(int shopIndex);
        ShopResult ToggleFoodFreeze(int foodIndex);
    }
}
