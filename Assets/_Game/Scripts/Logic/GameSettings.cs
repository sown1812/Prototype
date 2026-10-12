namespace Game.Logic
{
    public enum GameMode
    {
        Standard,
        /// <summary>Ván ngắn 5–7 phút: ít mạng, ít cúp cần thắng, lượt ngắn.</summary>
        Blitz,
        /// <summary>Thử thách ngày: mọi người cùng seed (cùng shop, cùng đối thủ).</summary>
        Daily,
    }

    /// <summary>Thông số một ván. View đọc PrepSeconds; Logic dùng phần còn lại.</summary>
    public sealed class GameSettings
    {
        public GameMode Mode { get; set; } = GameMode.Standard;
        public int StartHp { get; set; } = GameRules.StartHp;
        public int WinsToVictory { get; set; } = GameRules.WinsToVictory;
        public float PrepSeconds { get; set; } = 30f;
        /// <summary>Đối thủ là bot mua quân theo luật (true) hay đội hình sinh ngẫu nhiên (false).</summary>
        public bool BotOpponent { get; set; } = true;

        public static GameSettings Standard() => new GameSettings();

        public static GameSettings Blitz() => new GameSettings
        {
            Mode = GameMode.Blitz,
            StartHp = 5,
            WinsToVictory = 5,
            PrepSeconds = 20f,
        };

        public static GameSettings Daily() => new GameSettings { Mode = GameMode.Daily };

        /// <summary>Seed cố định theo ngày (UTC) – mọi máy cùng ngày ra cùng seed.</summary>
        public static int DailySeed(int year, int month, int day)
        {
            unchecked
            {
                int h = (int)2166136261;
                foreach (int v in new[] { year, month, day })
                {
                    h = (h ^ v) * 16777619;
                    h = (h ^ (v >> 8)) * 16777619;
                }
                return h == 0 ? 1 : h;
            }
        }
    }
}
