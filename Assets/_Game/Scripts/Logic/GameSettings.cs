namespace Game.Logic
{
    /// <summary>Thông số một ván. View đọc PrepSeconds; Logic dùng phần còn lại.</summary>
    public sealed class GameSettings
    {
        public int StartHp { get; set; } = GameRules.StartHp;
        public int WinsToVictory { get; set; } = GameRules.WinsToVictory;
        public float PrepSeconds { get; set; } = 30f;
        /// <summary>Đối thủ là bot mua quân theo luật (true) hay đội hình sinh ngẫu nhiên (false).</summary>
        public bool BotOpponent { get; set; } = true;
        public Economy Economy { get; set; } = new Economy();

        public static GameSettings Standard() => new GameSettings();
    }
}
