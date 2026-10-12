namespace Game.Logic
{
    /// <summary>Toàn bộ trạng thái của một người chơi. Board[0] là con đứng đầu (đánh trước).</summary>
    public sealed class PlayerState
    {
        public int Gold { get; set; }
        public int Hp { get; set; }
        public int Round { get; set; }
        public int Wins { get; set; }
        public UnitInstance[] Board { get; } = new UnitInstance[GameRules.BoardSize];
        public UnitDef[] Shop { get; } = new UnitDef[GameRules.ShopSize];
        /// <summary>Ô shop bị đóng băng được giữ nguyên khi reroll / sang vòng mới.</summary>
        public bool[] ShopFrozen { get; } = new bool[GameRules.ShopSize];
        public FoodDef[] FoodShop { get; } = new FoodDef[GameRules.FoodShopSize];
        public bool[] FoodFrozen { get; } = new bool[GameRules.FoodShopSize];

        public PlayerState()
        {
            Gold = 0;
            Hp = GameRules.StartHp;
            Round = 0;
            Wins = 0;
        }

        public bool IsAlive => Hp > 0;

        public int UnitCount
        {
            get
            {
                int n = 0;
                foreach (var u in Board) if (u != null) n++;
                return n;
            }
        }

        public static bool IsValidBoardIndex(int i) => i >= 0 && i < GameRules.BoardSize;
        public static bool IsValidShopIndex(int i) => i >= 0 && i < GameRules.ShopSize;
        public static bool IsValidFoodIndex(int i) => i >= 0 && i < GameRules.FoodShopSize;
    }
}
