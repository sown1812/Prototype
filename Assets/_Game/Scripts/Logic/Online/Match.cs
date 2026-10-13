using System.Collections.Generic;

namespace Game.Logic
{
    public enum MatchPhase
    {
        Lobby,
        Prep,
        Battle,
        Finished,
    }

    public sealed class MatchPlayer
    {
        public string Id { get; }
        public string Name { get; }
        public bool IsBot { get; }
        public PlayerState State { get; }
        public ShopLogic Shop { get; }
        public BotPlayer Bot { get; }
        /// <summary>Ai chơi pha chuẩn bị thay người này (mặc định = Bot nếu IsBot). Công cụ cân bằng gắn agent khác vào đây.</summary>
        public IAgent Agent { get; set; }
        /// <summary>Hạng chung cuộc (1 = thắng). 0 = chưa xếp.</summary>
        public int Placement { get; set; }
        public bool Ready { get; set; }
        public string LastOpponentId { get; set; }
        public bool Eliminated => !State.IsAlive;

        public MatchPlayer(string id, string name, bool isBot, ShopLogic shop)
        {
            Id = id;
            Name = name;
            IsBot = isBot;
            Shop = shop;
            State = shop.State;
            if (isBot) Agent = Bot = new BotPlayer(shop);
        }
    }

    /// <summary>Một cặp đấu trong vòng. Ghost = B là bản sao đội của GhostOfId (chủ bản sao không mất máu).</summary>
    public sealed class MatchBattle
    {
        public string PlayerAId;
        public string PlayerBId;
        public bool BIsGhost;
        public int Seed;
        public UnitInstance[] BoardA;
        public UnitInstance[] BoardB;
        public BattleResult Result;
        public int HpLossA;
        public int HpLossB;
    }

    /// <summary>
    /// Luật phòng 4 người, cửa hàng chung. Server gọi: AddPlayer → Start → (người chơi thao tác Shop) →
    /// ResolveRound → NextRound … tới Finished. Người cuối cùng còn máu thắng.
    /// </summary>
    public sealed class Match
    {
        public const int MaxPlayers = 4;
        public const int MaxRounds = 25;

        private readonly IReadOnlyList<UnitDef> _defs;

        public IRandom Random { get; }
        public AbilityRegistry Abilities { get; }
        public SharedUnitPool Pool { get; }
        /// <summary>Kinh tế dùng chung cho mọi shop trong phòng. Đặt trước AddPlayer.</summary>
        public Economy Economy { get; set; } = new Economy();
        public List<MatchPlayer> Players { get; } = new List<MatchPlayer>();
        public MatchPhase Phase { get; private set; } = MatchPhase.Lobby;
        public int Round { get; private set; }
        public List<MatchBattle> LastBattles { get; private set; } = new List<MatchBattle>();

        public Match(IReadOnlyList<UnitDef> defs, IRandom random, AbilityRegistry abilities)
        {
            _defs = defs ?? new List<UnitDef>();
            Random = random;
            Abilities = abilities;
            Pool = new SharedUnitPool(_defs);
        }

        public MatchPlayer Find(string id)
        {
            foreach (var p in Players) if (p.Id == id) return p;
            return null;
        }

        public List<MatchPlayer> Alive()
        {
            var list = new List<MatchPlayer>();
            foreach (var p in Players) if (!p.Eliminated) list.Add(p);
            return list;
        }

        /// <summary>Thêm người chơi khi còn ở Lobby. Trả null nếu đầy hoặc đã bắt đầu.</summary>
        public MatchPlayer AddPlayer(string id, string name, bool isBot)
        {
            if (Phase != MatchPhase.Lobby || Players.Count >= MaxPlayers || Find(id) != null) return null;
            var shop = new ShopLogic(new PlayerState(), _defs, new SeededRandom(Random.Next(int.MaxValue)), Abilities) { SharedPool = Pool, Economy = Economy };
            var p = new MatchPlayer(id, name, isBot, shop);
            Players.Add(p);
            return p;
        }

        public bool RemovePlayer(string id)
        {
            if (Phase != MatchPhase.Lobby) return false;
            var p = Find(id);
            return p != null && Players.Remove(p);
        }

        public void Start()
        {
            if (Phase != MatchPhase.Lobby || Players.Count == 0) return;
            Round = 1;
            // Thứ tự xáo mỗi vòng: kho quân chung có hạn nên ai đổ shop / thao tác trước sẽ có lợi.
            foreach (var p in Shuffled(Players)) p.Shop.StartRound();
            Phase = MatchPhase.Prep;
        }

        /// <summary>Hết pha chuẩn bị: bot mua quân, chạy OnEndTurn, ghép cặp, đánh, trừ máu, loại người chơi.</summary>
        public List<MatchBattle> ResolveRound()
        {
            if (Phase != MatchPhase.Prep) return LastBattles;
            var alive = Alive();
            foreach (var p in Shuffled(alive))
            {
                p.Agent?.Act(p.Shop);
                p.Shop.EndTurn();
                p.Ready = false;
            }

            LastBattles = new List<MatchBattle>();
            var pairs = Pair(alive);
            foreach (var (a, b, ghost) in pairs)
            {
                var battle = new MatchBattle
                {
                    PlayerAId = a.Id,
                    PlayerBId = b.Id,
                    BIsGhost = ghost,
                    Seed = Random.Next(int.MaxValue),
                    BoardA = Snapshot(a.State),
                    BoardB = Snapshot(b.State),
                };
                battle.Result = BattleSimulator.Run(battle.BoardA, battle.BoardB, new SeededRandom(battle.Seed), Abilities);
                int dmg = Economy.LossDamageForRound(Round);
                if (battle.Result.Winner == BattleOutcome.SideAWins)
                {
                    a.State.Wins++;
                    if (!ghost) battle.HpLossB = dmg;
                }
                else if (battle.Result.Winner == BattleOutcome.SideBWins)
                {
                    battle.HpLossA = dmg;
                    if (!ghost) b.State.Wins++;
                }
                a.State.Hp -= battle.HpLossA;
                b.State.Hp -= battle.HpLossB;
                a.LastOpponentId = b.Id;
                if (!ghost) b.LastOpponentId = a.Id;
                LastBattles.Add(battle);
            }

            // Xếp hạng người vừa bị loại: còn lại bao nhiêu người thì hạng = số đó + 1. Cùng vòng: máu trước khi kẹp về 0
            // cao hơn xếp trên, rồi nhiều trận thắng hơn, rồi bốc thăm – không để thứ tự ghế quyết định.
            var newlyOut = new List<(MatchPlayer p, int hp, int lot)>();
            foreach (var p in alive)
                if (p.Eliminated)
                {
                    newlyOut.Add((p, p.State.Hp, Random.Next(int.MaxValue)));
                    if (p.State.Hp < 0) p.State.Hp = 0;
                }
            newlyOut.Sort((x, y) => x.hp != y.hp ? x.hp.CompareTo(y.hp)
                : x.p.State.Wins != y.p.State.Wins ? x.p.State.Wins.CompareTo(y.p.State.Wins) : x.lot.CompareTo(y.lot));
            int remaining = Alive().Count;
            for (int i = 0; i < newlyOut.Count; i++)
            {
                newlyOut[i].p.Placement = remaining + newlyOut.Count - i;
                newlyOut[i].p.Shop.ReturnAllToPool();
            }

            Phase = MatchPhase.Battle;
            return LastBattles;
        }

        /// <summary>Sau khi client phát xong trận. Trả false nếu ván kết thúc.</summary>
        public bool NextRound()
        {
            if (Phase != MatchPhase.Battle) return Phase != MatchPhase.Finished;
            var alive = Alive();
            if (alive.Count <= 1 || Round >= MaxRounds)
            {
                var lots = new Dictionary<MatchPlayer, int>();
                foreach (var p in alive) lots[p] = Random.Next(int.MaxValue);
                alive.Sort((x, y) => y.State.Hp != x.State.Hp ? y.State.Hp.CompareTo(x.State.Hp)
                    : y.State.Wins != x.State.Wins ? y.State.Wins.CompareTo(x.State.Wins) : lots[x].CompareTo(lots[y]));
                for (int i = 0; i < alive.Count; i++) alive[i].Placement = i + 1;
                Phase = MatchPhase.Finished;
                return false;
            }
            Round++;
            foreach (var p in Shuffled(alive)) p.Shop.StartRound();
            Phase = MatchPhase.Prep;
            return true;
        }

        public bool AllHumansReady()
        {
            foreach (var p in Alive())
                if (!p.IsBot && !p.Ready) return false;
            return true;
        }

        private List<MatchPlayer> Shuffled(List<MatchPlayer> players)
        {
            var list = new List<MatchPlayer>(players);
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = Random.Next(i + 1);
                var t = list[i];
                list[i] = list[j];
                list[j] = t;
            }
            return list;
        }

        private static UnitInstance[] Snapshot(PlayerState s)
        {
            var board = new UnitInstance[GameRules.BoardSize];
            for (int i = 0; i < board.Length; i++) board[i] = s.Board[i]?.Clone();
            return board;
        }

        /// <summary>Ghép cặp ngẫu nhiên, tránh gặp lại đối thủ vòng trước khi có thể; lẻ người thì 1 người đánh bản sao (ghost).</summary>
        private List<(MatchPlayer a, MatchPlayer b, bool ghost)> Pair(List<MatchPlayer> alive)
        {
            var result = new List<(MatchPlayer, MatchPlayer, bool)>();
            var pool = new List<MatchPlayer>(alive);
            for (int i = pool.Count - 1; i > 0; i--)
            {
                int j = Random.Next(i + 1);
                var t = pool[i];
                pool[i] = pool[j];
                pool[j] = t;
            }

            while (pool.Count >= 2)
            {
                var a = pool[0];
                pool.RemoveAt(0);
                int pick = 0;
                for (int k = 0; k < pool.Count; k++)
                    if (pool[k].Id != a.LastOpponentId) { pick = k; break; }
                var b = pool[pick];
                pool.RemoveAt(pick);
                result.Add((a, b, false));
            }

            if (pool.Count == 1)
            {
                var a = pool[0];
                var others = new List<MatchPlayer>();
                foreach (var p in alive) if (p != a) others.Add(p);
                if (others.Count > 0) result.Add((a, others[Random.Next(others.Count)], true));
            }
            return result;
        }
    }
}
