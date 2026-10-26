namespace Game.Logic.Tft
{
    /// <summary>Hằng số luật bản TFT. Số liệu và lý do: GAME_DESIGN_TFT.md.</summary>
    public static class TftRules
    {
        public const int BoardCols = 7;
        public const int HalfRows = 4;
        public const int CombatRows = HalfRows * 2;
        public const int CombatCells = BoardCols * CombatRows;
        public const int BenchSize = 9;
        public const int ItemBenchSize = 10;
        public const int ShopSize = 5;
        public const int MaxItemsPerChampion = 3;
        public const int MaxStar = 3;

        /// <summary>
        /// Phiên bản luật tất định: tăng mỗi khi đổi bất kỳ thứ gì làm cùng seed + cùng thao tác ra ván khác (số cân bằng, bot,
        /// engine giao tranh). Save phát lại thao tác so giá trị này để bỏ save cũ thay vì phát lại sai. Model RL là dữ liệu riêng – băm kèm.
        /// </summary>
        public const string RulesVersion = "2026-10-26.2";

        public const int MaxPlayers = 8;
        /// <summary>8 avatar người chơi (ART nhóm K) – mỗi người trong ván một cái khác nhau.</summary>
        public static readonly string[] Avatars = { "knight", "elf", "necro", "dragon", "beast", "dwarf", "witch", "captain" };
        private static readonly string[] AvatarNames = { "Knight", "Elf", "Necromancer", "Dragon", "Beast", "Dwarf", "Witch", "Captain" };

        /// <summary>Tên mặc định (tiếng Anh) của avatar – tên bot; View dịch bằng khoá riêng theo id.</summary>
        public static string AvatarName(string avatarId)
        {
            int i = System.Array.IndexOf(Avatars, avatarId);
            return i >= 0 ? AvatarNames[i] : avatarId;
        }
        public const int StartHp = 100;
        public const int MaxLevel = 9;

        public const int BaseIncome = 5;
        public const int InterestPer = 10;
        public const int MaxInterest = 5;
        public const int RerollCost = 2;
        public const int XpBuyCost = 4;
        public const int XpBuyAmount = 4;
        public const int XpPerRound = 2;

        /// <summary>EXP cần để lên cấp kế tiếp, chỉ số = cấp hiện tại − 1 (cấp 1→2 cần 2).</summary>
        private static readonly int[] XpTable = { 2, 2, 6, 10, 20, 36, 56, 80 };

        /// <summary>Số bản mỗi tướng trong kho chung, chỉ số = giá.</summary>
        private static readonly int[] PoolByCost = { 0, 29, 22, 18, 12, 10 };

        /// <summary>Tỉ lệ ra tướng giá 1..5 (%) theo cấp, chỉ số = cấp − 1.</summary>
        private static readonly int[][] ShopOddsTable =
        {
            new[] { 100, 0, 0, 0, 0 },
            new[] { 100, 0, 0, 0, 0 },
            new[] { 75, 25, 0, 0, 0 },
            new[] { 55, 30, 15, 0, 0 },
            new[] { 45, 33, 20, 2, 0 },
            new[] { 30, 40, 25, 5, 0 },
            new[] { 19, 30, 35, 15, 1 },
            new[] { 18, 25, 32, 22, 3 },
            new[] { 10, 20, 25, 35, 10 },
        };

        /// <summary>Máu và Công nhân theo sao (%): 1★ 100, 2★ 180, 3★ 324.</summary>
        private static readonly int[] StarStatPctTable = { 100, 180, 324 };

        /// <summary>0 khi đã ở cấp tối đa.</summary>
        public static int XpToNext(int level) => level >= 1 && level < MaxLevel ? XpTable[level - 1] : 0;

        public static int PoolSize(int cost) => cost >= 1 && cost <= 5 ? PoolByCost[cost] : 0;

        /// <summary>Tỉ lệ (%) ra tướng giá <paramref name="cost"/> ở <paramref name="level"/>.</summary>
        public static int ShopOdds(int level, int cost)
        {
            if (cost < 1 || cost > 5) return 0;
            int l = level < 1 ? 1 : level > MaxLevel ? MaxLevel : level;
            return ShopOddsTable[l - 1][cost - 1];
        }

        public static int StarStatPct(int star) => StarStatPctTable[(star < 1 ? 1 : star > MaxStar ? MaxStar : star) - 1];

        /// <summary>Vòng PvE: 1–3, rồi cứ 6 vòng một lần từ vòng 9 (9, 15, 21, 27…).</summary>
        public static bool IsPveRound(int round) => round >= 1 && (round <= 3 || round >= 9 && (round - 9) % 6 == 0);

        /// <summary>Phần sát thương cố định khi thua theo vòng; cộng thêm tổng sao tướng địch còn sống.</summary>
        public static int StageDamage(int round) => round >= 21 ? 12 : round >= 15 ? 8 : round >= 9 ? 5 : round >= 4 ? 2 : 0;

        /// <summary>Giai đoạn để hiện "2-3": giai đoạn 1 = vòng 1–3, sau đó mỗi giai đoạn 6 vòng, vòng cuối là PvE (2-6 = vòng 9).</summary>
        public static int StageOf(int round) => round <= 3 ? 1 : 2 + (round - 4) / 6;
        public static int StageRoundOf(int round) => round <= 3 ? round : (round - 4) % 6 + 1;

        /// <summary>Thời gian pha chuẩn bị khi chơi online (ms); chơi với máy không giới hạn.</summary>
        public const int PrepMs = 30000;

        /// <summary>Số vòng gần nhất không gặp lại cùng đối thủ khi ghép cặp.</summary>
        public const int AvoidRecentOpponents = 2;

        public static bool InHalf(Cell c) => c.Col >= 0 && c.Col < BoardCols && c.Row >= 0 && c.Row < HalfRows;
        public static bool InCombatBoard(Cell c) => c.Col >= 0 && c.Col < BoardCols && c.Row >= 0 && c.Row < CombatRows;

        /// <summary>Chỉ số phẳng 0..55 của ô giao tranh (dùng cho mảng thay vì Dictionary).</summary>
        public static int CombatIndex(Cell c) => c.Row * BoardCols + c.Col;
        public static Cell CombatCell(int index) => new Cell(index % BoardCols, index / BoardCols);
    }
}
