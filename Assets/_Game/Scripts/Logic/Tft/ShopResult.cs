using System.Collections.Generic;

namespace Game.Logic.Tft
{
    public enum ShopError
    {
        None,
        NotEnoughGold,
        BenchFull,
        BoardFull,
        InvalidSlot,
        Empty,
        ItemSlotsFull,
        Locked,
        NotPrepPhase,
        MaxLevel,
    }

    /// <summary>Một lần gộp sao: tướng <see cref="Uid"/> (con được giữ lại) lên <see cref="NewStar"/> tại <see cref="Location"/>.</summary>
    public readonly struct StarUp
    {
        public int Uid { get; }
        public int NewStar { get; }
        public Location Location { get; }

        public StarUp(int uid, int newStar, Location location)
        {
            Uid = uid;
            NewStar = newStar;
            Location = location;
        }
    }

    /// <summary>Kết quả mọi thao tác cửa hàng. Không throw; lỗi nằm ở <see cref="Error"/>.</summary>
    public sealed class ShopResult
    {
        private static readonly StarUp[] NoStarUps = new StarUp[0];

        public ShopError Error { get; }
        public bool Ok => Error == ShopError.None;
        public IReadOnlyList<StarUp> StarUps { get; }
        /// <summary>Đồ vừa ghép khi lắp thành phần thứ hai, hoặc null.</summary>
        public ItemDef CombinedItem { get; }
        /// <summary>Vàng nhận được khi bán.</summary>
        public int GoldGained { get; }

        private ShopResult(ShopError error, IReadOnlyList<StarUp> starUps, ItemDef combined, int goldGained)
        {
            Error = error;
            StarUps = starUps ?? NoStarUps;
            CombinedItem = combined;
            GoldGained = goldGained;
        }

        public static ShopResult Fail(ShopError error) => new ShopResult(error, null, null, 0);
        public static ShopResult Success(IReadOnlyList<StarUp> starUps = null, ItemDef combined = null, int goldGained = 0) =>
            new ShopResult(ShopError.None, starUps, combined, goldGained);

        public override string ToString() => Ok ? "Ok" : Error.ToString();
    }
}
