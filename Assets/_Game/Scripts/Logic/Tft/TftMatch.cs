using System;
using System.Collections.Generic;

namespace Game.Logic.Tft
{
    public enum TftPhase { Prep, Combat, Ended }

    /// <summary>AI điều khiển tướng trong giao tranh: L0 RuleBrain, L1 UtilityBrain, L2 RlBrain (cần <see cref="TftMatchSettings.RlPolicy"/>).</summary>
    public enum BrainKind { Rule, Utility, Rl }

    /// <summary>Người chơi do máy điều khiển trong pha chuẩn bị (bot). Chỉ được thao tác qua <see cref="TftShop"/>.</summary>
    public interface ITftAgent
    {
        void Prep(TftMatch match, TftShop shop);
    }

    /// <summary>Thiết lập ván chơi với máy: (8 − BotCount) người thật id 0.., bot lấp phần còn lại.</summary>
    public sealed class TftMatchSettings
    {
        public int BotCount = TftRules.MaxPlayers - 1;
        public BotDifficulty BotDifficulty = BotDifficulty.Normal;
        public BrainKind BrainForPlayer = BrainKind.Rule;
        public BrainKind BrainForBots = BrainKind.Rule;
        public TftCatalog Catalog;
        /// <summary>Chính sách L2 (<c>RlPolicy.FromJson(textAsset.text)</c>); null thì Rl lùi về UtilityBrain.</summary>
        public RlPolicy RlPolicy;
        /// <summary>Tên và avatar của người chơi id 0 (người thật khác: "Player N").</summary>
        public string PlayerName = "Player";
        public string PlayerAvatar = "knight";

        public IUnitBrain CreateBrain(BrainKind kind) =>
            kind == BrainKind.Rule ? new RuleBrain()
            : kind == BrainKind.Rl && RlPolicy != null ? new RlBrain(RlPolicy)
            : (IUnitBrain)new UtilityBrain();
    }

    /// <summary>
    /// Một trận trong vòng. Phe A là <see cref="PlayerA"/>; phe B là người chơi <see cref="PlayerB"/>, hoặc quái
    /// (PlayerB = −1, IsPve), hoặc bóng đội hình của <see cref="GhostOf"/> (PlayerB = −1, IsGhost; người đó không mất máu).
    /// </summary>
    public sealed class CombatRecord
    {
        public int PlayerA { get; }
        public int PlayerB { get; }
        public bool IsGhost { get; }
        public bool IsPve => PlayerB < 0 && !IsGhost;
        /// <summary>Chủ đội hình bóng, −1 nếu không phải bóng.</summary>
        public int GhostOf { get; }
        /// <summary>Tên người chơi phe B (cả khi là bóng); rỗng khi là quái.</summary>
        public string OpponentName { get; }
        /// <summary>Đội hình hai phe để View tra Uid trong nhật ký ra tướng/quái.</summary>
        public CombatSetup SetupA { get; }
        public CombatSetup SetupB { get; }
        public CombatResult Result { get; internal set; }
        /// <summary>Máu phe A/B sẽ mất khi <see cref="TftMatch.FinishRound"/>. Hoà: cả hai cùng mất.</summary>
        public int DamageToA { get; internal set; }
        public int DamageToB { get; internal set; }
        /// <summary>Sát thương người thua (hoà: phần lớn hơn) – để hiện trên băng-rôn kết quả.</summary>
        public int DamageToLoser => Result.Winner == 0 ? DamageToB : Result.Winner == 1 ? DamageToA : Math.Max(DamageToA, DamageToB);

        internal CombatRecord(int a, int b, int ghostOf, string opponentName, CombatSetup setupA, CombatSetup setupB)
        {
            PlayerA = a;
            PlayerB = b;
            GhostOf = ghostOf;
            IsGhost = ghostOf >= 0;
            OpponentName = opponentName ?? "";
            SetupA = setupA;
            SetupB = setupB;
        }

        /// <summary>Phe của người chơi trong trận: 0 = A, 1 = B, −1 = không trực tiếp đánh (kể cả chủ của bóng).</summary>
        public int SideOf(int playerId) => PlayerA == playerId ? 0 : PlayerB == playerId && PlayerB >= 0 ? 1 : -1;
    }

    /// <summary>Phần thưởng PvE của một người chơi, biết từ <see cref="TftMatch.EndPrep"/>, nhận khi <see cref="TftMatch.FinishRound"/>.</summary>
    public sealed class TftLoot
    {
        public int PlayerId { get; }
        /// <summary>null khi là vàng.</summary>
        public ItemDef Item { get; }
        public int Gold { get; }
        /// <summary>false khi hàng trang bị đầy, món đồ bị mất (biết sau FinishRound).</summary>
        public bool Stashed { get; internal set; }

        internal TftLoot(int playerId, ItemDef item, int gold)
        {
            PlayerId = playerId;
            Item = item;
            Gold = gold;
        }
    }

    public sealed class TftRoundReport
    {
        public int Round { get; }
        public bool IsPve { get; }
        public List<CombatRecord> Combats { get; } = new List<CombatRecord>();
        public List<TftLoot> Loot { get; } = new List<TftLoot>();
        /// <summary>Người bị loại vòng này (sau FinishRound), hạng thấp trước.</summary>
        public List<int> Eliminated { get; } = new List<int>();

        public TftRoundReport(int round, bool isPve)
        {
            Round = round;
            IsPve = isPve;
        }

        /// <summary>Trận người chơi trực tiếp đánh, hoặc null (đã bị loại).</summary>
        public CombatRecord CombatOf(int playerId)
        {
            foreach (var c in Combats) if (c.SideOf(playerId) >= 0) return c;
            return null;
        }
    }

    /// <summary>
    /// Một ván 8 người (GAME_DESIGN_TFT.md mục 1). Vòng lặp: Prep (người chơi thao tác <see cref="ShopFor"/>) →
    /// <see cref="EndPrep"/> (bot thao tác, ghép cặp, mô phỏng mọi trận; Phase = Combat, View phát lại nhật ký) →
    /// <see cref="FinishRound"/> (trừ máu, nhận đồ PvE, loại người, sang vòng mới hoặc Ended).
    /// Mọi ngẫu nhiên đi từ một seed nên cả ván tất định với cùng thao tác người chơi.
    /// </summary>
    public sealed class TftMatch
    {
        private readonly List<TftPlayer> _players = new List<TftPlayer>();
        private readonly Dictionary<int, TftShop> _shops = new Dictionary<int, TftShop>();
        private readonly Dictionary<int, ITftAgent> _agents = new Dictionary<int, ITftAgent>();
        private readonly Dictionary<int, IUnitBrain> _brains = new Dictionary<int, IUnitBrain>();
        private readonly Dictionary<int, List<int>> _recent = new Dictionary<int, List<int>>();
        private readonly HashSet<int> _wonLastPvp = new HashSet<int>();
        private readonly IRandom _random;
        private readonly List<ItemDef> _components = new List<ItemDef>();
        private TftRoundReport _pending;

        public TftCatalog Catalog { get; }
        public ChampionPool Pool { get; }
        public UidSource Uids { get; } = new UidSource();
        public IReadOnlyList<TftPlayer> Players => _players;
        /// <summary>Bắt đầu từ 1.</summary>
        public int Round { get; private set; }
        public TftPhase Phase { get; private set; }
        public bool IsPveRound => TftRules.IsPveRound(Round);
        public int Stage => TftRules.StageOf(Round);
        public int StageRound => TftRules.StageRoundOf(Round);
        /// <summary>Hạn pha chuẩn bị theo đồng hồ của phiên (online đặt = bây giờ + <see cref="TftRules.PrepMs"/>); 0 = không giới hạn.</summary>
        public long PrepEndsAtMs { get; set; }
        /// <summary>Kết quả vòng gần nhất (đang phát lại hoặc vừa xong).</summary>
        public TftRoundReport LastReport { get; private set; }

        public IUnitBrain CreepBrain { get; set; } = new RuleBrain();
        /// <summary>false: chỉ ghi nhật ký cho trận có người thật – mô phỏng toàn bot nhanh hơn.</summary>
        public bool RecordAllEvents { get; set; }
        /// <summary>Tự đưa tướng hàng chờ lên ô trống khi sân chưa đủ giới hạn lúc kết thúc chuẩn bị.</summary>
        public bool AutoFillBoard { get; set; } = true;

        public TftMatch(IReadOnlyList<TftPlayer> players, int seed, TftCatalog catalog = null)
        {
            Catalog = catalog ?? TftCatalog.Default;
            Pool = new ChampionPool(Catalog);
            _random = new SeededRandom(seed);
            foreach (var item in Catalog.Items) if (item.IsComponent) _components.Add(item);

            foreach (var p in players)
            {
                _players.Add(p);
                _shops[p.Id] = new TftShop(p, Pool, new SeededRandom(_random.Next(int.MaxValue)), Catalog, Uids);
                _recent[p.Id] = new List<int>();
            }

            // Vòng 1: vàng cơ bản, chưa cộng EXP (bắt đầu ở cấp 1).
            Round = 1;
            Phase = TftPhase.Prep;
            foreach (var p in _players)
            {
                p.Gold += TftRules.BaseIncome;
                _shops[p.Id].RollShop();
            }
        }

        /// <summary>Ván chơi với máy: người thật id 0.., bot (<see cref="TftBot"/>) lấp đủ 8 chỗ, brain theo thiết lập.</summary>
        public TftMatch(TftMatchSettings settings, int seed) : this(MakePlayers(settings), seed, settings.Catalog)
        {
            foreach (var p in _players)
            {
                _brains[p.Id] = settings.CreateBrain(p.IsBot ? settings.BrainForBots : settings.BrainForPlayer);
                if (p.IsBot) SetAgent(p.Id, new TftBot(settings.BotDifficulty, new SeededRandom(seed * 31 + p.Id)));
            }
        }

        /// <summary>
        /// Người chơi id 0 lấy <see cref="TftMatchSettings.PlayerAvatar"/>; mỗi bot một avatar còn lại theo thứ tự
        /// <see cref="TftRules.Avatars"/>, tên = tên tiếng Anh của avatar (View dịch theo <see cref="TftPlayer.AvatarId"/>).
        /// </summary>
        private static List<TftPlayer> MakePlayers(TftMatchSettings settings)
        {
            var list = new List<TftPlayer>();
            int humans = TftRules.MaxPlayers - Math.Max(0, Math.Min(TftRules.MaxPlayers, settings.BotCount));
            string mine = Array.IndexOf(TftRules.Avatars, settings.PlayerAvatar) >= 0 ? settings.PlayerAvatar : TftRules.Avatars[0];
            var free = new List<string>();
            foreach (var a in TftRules.Avatars) if (a != mine) free.Add(a);
            for (int i = 0, next = 0; i < TftRules.MaxPlayers; i++)
            {
                if (i == 0 && humans > 0)
                {
                    string name = string.IsNullOrWhiteSpace(settings.PlayerName) ? "Player 1" : settings.PlayerName;
                    list.Add(new TftPlayer(0, name) { AvatarId = mine });
                    continue;
                }
                string avatar = free[next++ % free.Count];
                list.Add(i < humans
                    ? new TftPlayer(i, "Player " + (i + 1)) { AvatarId = avatar }
                    : new TftPlayer(i, TftRules.AvatarName(avatar), isBot: true) { AvatarId = avatar });
            }
            return list;
        }

        public TftShop ShopFor(int playerId) => _shops.TryGetValue(playerId, out var s) ? s : null;
        public TftPlayer PlayerById(int id) => _shops.TryGetValue(id, out var s) ? s.Player : null;
        public void SetAgent(int playerId, ITftAgent agent) => _agents[playerId] = agent;
        public void SetBrain(int playerId, IUnitBrain brain) => _brains[playerId] = brain;
        public IUnitBrain BrainOf(int playerId) => _brains.TryGetValue(playerId, out var b) ? b : CreepBrain;

        public int AliveCount
        {
            get
            {
                int n = 0;
                foreach (var p in _players) if (p.IsAlive) n++;
                return n;
            }
        }

        /// <summary>Người thắng khi ván kết thúc, hoặc null.</summary>
        public TftPlayer Winner
        {
            get
            {
                foreach (var p in _players) if (p.Placement == 1) return p;
                return null;
            }
        }

        /// <summary>Đối thủ PvP gần nhất (mới nhất cuối; với bóng là chủ đội hình).</summary>
        public IReadOnlyList<int> RecentOpponents(int playerId) =>
            _recent.TryGetValue(playerId, out var l) ? l : (IReadOnlyList<int>)Array.Empty<int>();

        // ---------------- Vòng đấu ----------------

        /// <summary>
        /// Kết thúc pha chuẩn bị: bot thao tác, tự điền sân, ghép cặp và mô phỏng mọi trận. Chưa trừ máu – để View phát lại
        /// xong rồi gọi <see cref="FinishRound"/>. Gọi sai pha thì trả null.
        /// </summary>
        public IReadOnlyList<CombatRecord> EndPrep()
        {
            if (Phase != TftPhase.Prep) return null;

            foreach (var p in _players)
                if (p.IsAlive && _agents.TryGetValue(p.Id, out var agent)) agent.Prep(this, _shops[p.Id]);

            Phase = TftPhase.Combat;
            foreach (var s in _shops.Values) s.AllowActions = false;
            if (AutoFillBoard)
                foreach (var p in _players) if (p.IsAlive) FillBoard(p);

            _pending = new TftRoundReport(Round, IsPveRound);
            if (IsPveRound) PlayPve(_pending);
            else PlayPvp(_pending);
            LastReport = _pending;
            return _pending.Combats;
        }

        /// <summary>
        /// Áp kết quả vòng: trừ máu, chuỗi thắng/thua, nhận đồ PvE, loại người hết máu (trả tướng về kho, xếp hạng).
        /// Còn ≥ 2 người thì sang vòng sau (thu nhập, +2 EXP, cửa hàng mới) và về Prep; không thì Ended. Sai pha trả null.
        /// </summary>
        public TftRoundReport FinishRound()
        {
            if (Phase != TftPhase.Combat || _pending == null) return null;
            var report = _pending;
            _pending = null;
            int aliveBefore = AliveCount;

            _wonLastPvp.Clear();
            foreach (var c in report.Combats)
            {
                var a = PlayerById(c.PlayerA);
                a.Hp -= c.DamageToA;
                if (c.IsPve) continue;
                Settle(a, c.Result.Winner == 0, c.IsGhost ? c.GhostOf : c.PlayerB);
                if (c.IsGhost) continue;
                var b = PlayerById(c.PlayerB);
                b.Hp -= c.DamageToB;
                Settle(b, c.Result.Winner == 1, c.PlayerA);
            }
            foreach (var loot in report.Loot)
            {
                var p = PlayerById(loot.PlayerId);
                if (loot.Item != null) loot.Stashed = _shops[p.Id].StashItem(loot.Item);
                else
                {
                    p.Gold += loot.Gold;
                    loot.Stashed = true;
                }
            }

            Eliminate(report, aliveBefore);
            if (AliveCount <= 1)
            {
                foreach (var p in _players) if (p.Placement == 0) p.Placement = 1;
                Phase = TftPhase.Ended;
                return report;
            }

            Round++;
            Phase = TftPhase.Prep;
            foreach (var p in _players)
            {
                var shop = _shops[p.Id];
                shop.AllowActions = p.IsAlive;
                if (p.IsAlive) shop.StartRound(TftEconomy.RoundIncome(p, _wonLastPvp.Contains(p.Id)));
            }
            return report;
        }

        private void Settle(TftPlayer p, bool won, int opponent)
        {
            TftEconomy.RecordPvp(p, won);
            if (won) _wonLastPvp.Add(p.Id);
            Remember(p.Id, opponent);
        }

        /// <summary>Đội quái của vòng PvE (toạ độ sân phe quái, hàng 3 là hàng trước).</summary>
        public static IReadOnlyList<(string CreepId, Cell Cell)> CreepWave(int round)
        {
            var w = new List<(string, Cell)>();
            void Add(string id, int col, int row) => w.Add((id, new Cell(col, row)));
            switch (round)
            {
                case 1: Add("slime", 2, 3); Add("slime", 4, 3); break;
                case 2: Add("slime", 2, 3); Add("slime", 3, 3); Add("slime", 4, 3); break;
                case 3: Add("dire_wolf", 2, 3); Add("dire_wolf", 4, 3); Add("slime", 3, 2); break;
                case 9: Add("dire_wolf", 1, 3); Add("dire_wolf", 3, 3); Add("dire_wolf", 5, 3); Add("slime", 2, 2); Add("slime", 4, 2); break;
                case 15: Add("stone_golem", 3, 3); Add("dire_wolf", 1, 3); Add("dire_wolf", 5, 3); Add("dire_wolf", 3, 2); break;
                default:
                    int golems = round >= 27 ? 3 : 2;
                    for (int i = 0; i < golems; i++) Add("stone_golem", 1 + i * 2, 3);
                    Add("dire_wolf", 0, 2); Add("dire_wolf", 3, 2); Add("dire_wolf", 6, 2);
                    break;
            }
            return w;
        }

        private void PlayPve(TftRoundReport report)
        {
            foreach (var p in _players)
            {
                if (!p.IsAlive) continue;
                var creeps = new CombatSetup();
                foreach (var (id, cell) in CreepWave(Round)) creeps.Add(Catalog.FindCreep(id), cell);
                var c = new CombatRecord(p.Id, -1, -1, "", CombatSetup.FromBoard(p), creeps);
                c.Result = CombatSimulator.Run(c.SetupA, creeps, BrainOf(p.Id), CreepBrain,
                    new SeededRandom(_random.Next(int.MaxValue)), RecordAllEvents || !p.IsBot, Catalog);
                if (c.Result.Winner != 0) c.DamageToA = TftRules.StageDamage(Round) + c.Result.SurvivorStarsB;
                report.Combats.Add(c);
                RollLoot(p, report);
            }
        }

        /// <summary>Vòng 1–3 chắc chắn 1 thành phần; vòng PvE sau: 1 hoặc 2 thành phần, hoặc 3–6 vàng.</summary>
        private void RollLoot(TftPlayer p, TftRoundReport report)
        {
            int roll = Round <= 3 ? 0 : _random.Next(10);
            int items = roll < 4 ? 1 : roll < 7 ? 2 : 0;
            for (int i = 0; i < items; i++)
                report.Loot.Add(new TftLoot(p.Id, _components[_random.Next(_components.Count)], 0));
            if (items == 0) report.Loot.Add(new TftLoot(p.Id, null, _random.Range(3, 7)));
        }

        private void PlayPvp(TftRoundReport report)
        {
            var alive = new List<int>();
            foreach (var p in _players) if (p.IsAlive) alive.Add(p.Id);
            Shuffle(alive);

            int ghostFighter = -1, ghostOwner = -1;
            if (alive.Count % 2 == 1)
            {
                ghostFighter = alive[alive.Count - 1];
                alive.RemoveAt(alive.Count - 1);
                ghostOwner = PickGhostOwner(ghostFighter, alive);
            }

            foreach (var (a, b) in Pair(alive)) Fight(report, PlayerById(a), PlayerById(b), ghost: false);
            if (ghostFighter >= 0) Fight(report, PlayerById(ghostFighter), PlayerById(ghostOwner), ghost: true);
        }

        private void Fight(TftRoundReport report, TftPlayer a, TftPlayer b, bool ghost)
        {
            var c = new CombatRecord(a.Id, ghost ? -1 : b.Id, ghost ? b.Id : -1, b.Name,
                CombatSetup.FromBoard(a), CombatSetup.FromBoard(b));
            bool record = RecordAllEvents || !a.IsBot || !ghost && !b.IsBot;
            c.Result = CombatSimulator.Run(c.SetupA, c.SetupB, BrainOf(a.Id), BrainOf(b.Id),
                new SeededRandom(_random.Next(int.MaxValue)), record, Catalog);

            // Hoà (hết giờ): cả hai thua, mỗi bên mất máu theo số sao còn sống của bên kia.
            int stage = TftRules.StageDamage(Round);
            if (c.Result.Winner != 0) c.DamageToA = stage + c.Result.SurvivorStarsB;
            if (c.Result.Winner != 1 && !ghost) c.DamageToB = stage + c.Result.SurvivorStarsA;
            report.Combats.Add(c);
        }

        // ---------------- Ghép cặp ----------------

        /// <summary>Ghép cặp tránh đối thủ của 2 vòng PvP gần nhất; không được thì nới dần (1 vòng, rồi bỏ qua).</summary>
        private List<(int, int)> Pair(List<int> ids)
        {
            for (int window = TftRules.AvoidRecentOpponents; window >= 0; window--)
            {
                var result = new List<(int, int)>();
                if (Solve(ids, new bool[ids.Count], window, result)) return result;
            }
            return new List<(int, int)>(); // không xảy ra: window 0 luôn ghép được
        }

        private bool Solve(List<int> ids, bool[] used, int window, List<(int, int)> result)
        {
            int first = Array.IndexOf(used, false);
            if (first < 0) return true;
            used[first] = true;
            for (int j = first + 1; j < ids.Count; j++)
            {
                if (used[j] || MetRecently(ids[first], ids[j], window)) continue;
                used[j] = true;
                result.Add((ids[first], ids[j]));
                if (Solve(ids, used, window, result)) return true;
                result.RemoveAt(result.Count - 1);
                used[j] = false;
            }
            used[first] = false;
            return false;
        }

        private int PickGhostOwner(int fighter, List<int> others)
        {
            var fresh = new List<int>();
            foreach (int id in others) if (!MetRecently(fighter, id, TftRules.AvoidRecentOpponents)) fresh.Add(id);
            var from = fresh.Count > 0 ? fresh : others;
            return from[_random.Next(from.Count)];
        }

        private bool MetRecently(int a, int b, int window)
        {
            var l = _recent[a];
            for (int i = l.Count - 1, n = 0; i >= 0 && n < window; i--, n++)
                if (l[i] == b) return true;
            return false;
        }

        private void Remember(int id, int opponent)
        {
            var l = _recent[id];
            l.Add(opponent);
            if (l.Count > TftRules.AvoidRecentOpponents) l.RemoveAt(0);
        }

        private void Shuffle(List<int> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = _random.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }

        // ---------------- Loại và xếp hạng ----------------

        /// <summary>Người hết máu cùng vòng: ai còn nhiều máu hơn (ít âm hơn) xếp trên; bằng nhau thì id nhỏ xếp trên.</summary>
        private void Eliminate(TftRoundReport report, int aliveBefore)
        {
            var dead = new List<TftPlayer>();
            foreach (var p in _players) if (p.Placement == 0 && !p.IsAlive) dead.Add(p);
            dead.Sort((x, y) => x.Hp != y.Hp ? x.Hp.CompareTo(y.Hp) : y.Id.CompareTo(x.Id));

            // Cả bàn cùng chết: người tốt nhất trong số đó vẫn về nhất.
            int place = aliveBefore;
            foreach (var p in dead)
            {
                p.Placement = place--;
                _shops[p.Id].ReturnAllToPool();
                _shops[p.Id].AllowActions = false;
                report.Eliminated.Add(p.Id);
            }
        }

        // ---------------- Tiện ích dùng chung (bot, View) ----------------

        /// <summary>
        /// Đưa tướng hàng chờ lên các ô trống cho đủ giới hạn: cận chiến điền từ hàng trước (hàng 3), đánh xa từ hàng sau.
        /// Chọn tướng đắt và nhiều sao trước.
        /// </summary>
        public static void FillBoard(TftPlayer p)
        {
            while (p.BoardCount < p.BoardLimit)
            {
                int best = -1;
                for (int i = 0; i < p.Bench.Length; i++)
                {
                    var c = p.Bench[i];
                    if (c == null) continue;
                    if (best < 0 || Value(c) > Value(p.Bench[best])) best = i;
                }
                if (best < 0) return;
                var champ = p.Bench[best];
                var cell = FreeCell(p, champ.Def.Range <= 1);
                if (cell == null) return;
                p.Put(Location.Bench(best), null);
                p.Put(Location.Board(cell.Value), champ);
            }
        }

        private static int Value(ChampionInstance c) => ChampionPool.CopiesFor(c.Star) * c.Def.Cost;

        /// <summary>Ô trống đầu tiên, quét từ giữa ra hai bên; <paramref name="front"/> = bắt đầu từ hàng 3.</summary>
        public static Cell? FreeCell(TftPlayer p, bool front)
        {
            int[] cols = { 3, 2, 4, 1, 5, 0, 6 };
            for (int k = 0; k < TftRules.HalfRows; k++)
            {
                int row = front ? TftRules.HalfRows - 1 - k : k;
                foreach (int col in cols)
                {
                    var cell = new Cell(col, row);
                    if (!p.Board.ContainsKey(cell)) return cell;
                }
            }
            return null;
        }
    }
}
