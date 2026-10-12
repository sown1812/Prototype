using System.Collections.Generic;

namespace Game.Logic
{
    public enum GamePhase
    {
        NotStarted,
        Prep,
        Battle,
        GameOver,
    }

    public enum RoundOutcome
    {
        None,
        Win,
        Loss,
        Draw,
    }

    /// <summary>Vòng lặp ván: Prep → EndTurn (combat, áp kết quả) → Battle (View phát lại) → NextRound → Prep/GameOver.</summary>
    public sealed class GameLoop
    {
        private readonly IReadOnlyList<UnitDef> _pool;
        private readonly OpponentGenerator _opponents;
        private BotPlayer _bot;

        public GameSettings Settings { get; }

        public IRandom Random { get; }
        public AbilityRegistry Abilities { get; }
        public PlayerState Player { get; private set; }
        public ShopLogic Shop { get; private set; }
        public GamePhase Phase { get; private set; } = GamePhase.NotStarted;
        public BattleResult LastBattle { get; private set; }
        public UnitInstance[] LastOpponent { get; private set; }
        public RoundOutcome LastOutcome { get; private set; } = RoundOutcome.None;
        /// <summary>Máu bị trừ ở trận gần nhất (0 nếu không thua).</summary>
        public int LastHpLoss { get; private set; }

        public bool IsVictory => Player != null && Player.Wins >= Settings.WinsToVictory;
        public bool IsDefeat => Player != null && !Player.IsAlive;
        public bool IsFinished => IsVictory || IsDefeat;

        public GameLoop(IReadOnlyList<UnitDef> pool, IRandom random, AbilityRegistry abilities = null, GameSettings settings = null)
        {
            Settings = settings ?? GameSettings.Standard();
            _pool = pool ?? new List<UnitDef>();
            _opponents = new OpponentGenerator(_pool);
            Random = random;
            Abilities = abilities;
        }

        /// <summary>Tạo người chơi mới và vào vòng 1.</summary>
        public void StartGame()
        {
            Player = new PlayerState { Hp = Settings.StartHp };
            Shop = new ShopLogic(Player, _pool, Random, Abilities) { Economy = Settings.Economy };
            LastBattle = null;
            LastOpponent = null;
            LastOutcome = RoundOutcome.None;
            Shop.StartRound();
            _bot = null;
            if (Settings.BotOpponent)
            {
                // Bot có RNG riêng (rút từ RNG ván) để cùng seed vẫn ra cùng đối thủ.
                _bot = new BotPlayer(_pool, new SeededRandom(Random.Next(int.MaxValue)), Abilities);
                _bot.StartGame(Settings.Economy);
            }
            Phase = GamePhase.Prep;
        }

        /// <summary>Kết thúc pha chuẩn bị: sinh đối thủ, chạy combat, áp kết quả. Trả null nếu không ở Prep.</summary>
        public BattleResult EndTurn()
        {
            if (Phase != GamePhase.Prep) return null;

            LastHpLoss = 0;
            Shop.EndTurn();
            if (_bot != null)
            {
                _bot.PlayTurn();
                LastOpponent = _bot.SnapshotBoard();
            }
            else LastOpponent = _opponents.Generate(Player.Round, Random);
            LastBattle = BattleSimulator.Run(Player.Board, LastOpponent, Random, Abilities);

            switch (LastBattle.Winner)
            {
                case BattleOutcome.SideAWins:
                    Player.Wins++;
                    LastOutcome = RoundOutcome.Win;
                    break;
                case BattleOutcome.SideBWins:
                    LastHpLoss = Settings.Economy.LossDamageForRound(Player.Round);
                    Player.Hp -= LastHpLoss;
                    if (Player.Hp < 0) Player.Hp = 0;
                    LastOutcome = RoundOutcome.Loss;
                    break;
                default:
                    LastOutcome = RoundOutcome.Draw;
                    break;
            }

            Phase = GamePhase.Battle;
            return LastBattle;
        }

        /// <summary>Gọi sau khi View phát xong trận. Trả false nếu ván đã kết thúc (Phase = GameOver).</summary>
        public bool NextRound()
        {
            if (Phase != GamePhase.Battle) return false;
            if (IsFinished)
            {
                Phase = GamePhase.GameOver;
                return false;
            }
            Shop.StartRound();
            _bot?.NextRound();
            Phase = GamePhase.Prep;
            return true;
        }
    }
}
