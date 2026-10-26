using System;
using System.Collections.Generic;
using System.Text;
using Game.Logic;

namespace Game.Net
{
    /// <summary>Tên loại tin nhắn. Client→Server và Server→Client dùng chung class NetMessage.</summary>
    public static class MsgType
    {
        // Client → Server
        public const string Hello = "hello";            // name, token (nếu có → server thử cho vào lại trận cũ)
        public const string QuickMatch = "quick_match";
        public const string CreateRoom = "create_room";  // tạo phòng riêng, nhận mã trong lobby.roomId
        public const string JoinRoom = "join_room";      // roomCode
        public const string StartRoom = "start_room";    // chủ phòng bắt đầu sớm (bot lấp chỗ trống)
        public const string Spectate = "spectate";       // targetId – người đã bị loại chọn xem trận của ai
        public const string Buy = "buy";                // a = shop, b = board
        public const string BuyFood = "buy_food";       // a = food, b = board
        public const string Sell = "sell";              // a = board
        public const string Move = "move";              // a = from, b = to (gộp nếu được, không thì đổi chỗ)
        public const string Reroll = "reroll";
        public const string Freeze = "freeze";          // a = shop
        public const string FreezeFood = "freeze_food"; // a = food
        public const string Ready = "ready";            // kết thúc lượt sớm
        public const string BattleDone = "battle_done"; // client phát xong trận
        public const string Leave = "leave";
        public const string GetProfile = "get_profile";        // không cần ở trong phòng
        public const string GetLeaderboard = "get_leaderboard"; // không cần ở trong phòng

        // Server → Client
        public const string Welcome = "welcome";        // playerId, defsHash, token (lưu lại để kết nối lại)
        public const string Rejoined = "rejoined";      // đã vào lại trận cũ (sau đó là lobby/state/battle như thường)
        public const string Lobby = "lobby";            // lobby
        public const string State = "state";            // state
        public const string Battle = "battle";          // battle
        public const string GameOver = "game_over";     // result
        public const string Error = "error";            // message
        public const string Profile = "profile";        // profile
        public const string Leaderboard = "leaderboard"; // leaderboard
        public const string Balance = "balance";        // balance + defsHash (của quân sau khi áp) – gửi khi vào/vào lại phòng
    }

    /// <summary>Phong bì chung. Chỉ các trường ứng với type có ý nghĩa.</summary>
    [Serializable]
    public class NetMessage
    {
        public string type = "";
        public string name = "";
        public int a = -1;
        public int b = -1;

        public string playerId = "";
        public string defsHash = "";
        /// <summary>Mã bí mật để kết nối lại (welcome → client lưu; hello → client gửi lại).</summary>
        public string token = "";
        /// <summary>Khoá hồ sơ cố định của thiết bị (hello) – server giữ điểm rank theo khoá này. Không phải tài khoản.</summary>
        public string profile = "";
        public string roomCode = "";
        public string targetId = "";
        public string message = "";
        public LobbyDto lobby;
        public StateDto state;
        public BattleDto battle;
        public ResultDto result;
        public ProfileDto profileInfo;
        public LeaderboardEntryDto[] leaderboard;
        /// <summary>Bản cân bằng của phòng (tin "balance"). Client áp vào Defs/Abilities/Economy trước khi dự đoán và mô phỏng lại.</summary>
        public BalanceDto balance;

        public static NetMessage Of(string type) => new NetMessage { type = type };
        public static NetMessage Action(string type, int a = -1, int b = -1) => new NetMessage { type = type, a = a, b = b };
    }

    [Serializable]
    public class UnitDto
    {
        public string id = "";
        public int attack;
        public int health;
        public int exp;
        public int copies = 1;

        public bool IsEmpty => string.IsNullOrEmpty(id);

        public static UnitDto From(UnitInstance u) =>
            u == null ? new UnitDto() : new UnitDto { id = u.Def.Id, attack = u.Attack, health = u.Health, exp = u.Exp, copies = u.Copies };

        public UnitInstance ToInstance(IDictionary<string, UnitDef> defs)
        {
            if (IsEmpty || !defs.TryGetValue(id, out var def)) return null;
            return new UnitInstance(def, attack, health, exp) { Copies = copies };
        }

        public static UnitDto[] Board(UnitInstance[] board)
        {
            var arr = new UnitDto[GameRules.BoardSize];
            for (int i = 0; i < arr.Length; i++) arr[i] = From(board != null && i < board.Length ? board[i] : null);
            return arr;
        }

        public static UnitInstance[] ToBoard(UnitDto[] dtos, IDictionary<string, UnitDef> defs)
        {
            var board = new UnitInstance[GameRules.BoardSize];
            if (dtos == null) return board;
            for (int i = 0; i < board.Length && i < dtos.Length; i++) board[i] = dtos[i]?.ToInstance(defs);
            return board;
        }
    }

    [Serializable]
    public class ActivationDto
    {
        public string abilityId = "";
        public int boardIndex;
    }

    [Serializable]
    public class PlayerSummaryDto
    {
        public string id = "";
        public string name = "";
        public bool isBot;
        public bool connected = true;
        public int hp;
        public int wins;
        public bool eliminated;
        public int placement;
        public bool ready;
        /// <summary>Điểm rank (0 nếu bot / chưa biết).</summary>
        public int rating;
        public UnitDto[] board = new UnitDto[0];
    }

    [Serializable]
    public class LobbyDto
    {
        public string roomId = "";
        public float startsIn;
        public int maxPlayers = Match.MaxPlayers;
        /// <summary>Phòng riêng (vào bằng mã). startsIn &lt; 0 = chờ chủ phòng bấm bắt đầu.</summary>
        public bool isPrivate;
        public string hostId = "";
        public PlayerSummaryDto[] players = new PlayerSummaryDto[0];
    }

    /// <summary>Toàn bộ trạng thái mà một người chơi được thấy.</summary>
    [Serializable]
    public class StateDto
    {
        public string roomId = "";
        public int round;
        public string phase = "";
        public float timeLeft;
        public int gold;
        public int hp;
        public int wins;
        public bool ready;
        public UnitDto[] board = new UnitDto[0];
        public string[] shop = new string[0];
        public bool[] shopFrozen = new bool[0];
        public string[] food = new string[0];
        public bool[] foodFrozen = new bool[0];
        /// <summary>Kết quả thao tác vừa gửi (tên ShopResult), rỗng nếu là cập nhật định kỳ.</summary>
        public string lastResult = "";
        public ActivationDto[] activations = new ActivationDto[0];
        public int levelUpIndex = -1;
        public PlayerSummaryDto[] players = new PlayerSummaryDto[0];
    }

    /// <summary>Trận của một người chơi. Client mô phỏng lại bằng BattleSimulator(boardA, boardB, SeededRandom(seed)).</summary>
    [Serializable]
    public class BattleDto
    {
        public int round;
        public int seed;
        /// <summary>true nếu người nhận là bên A (bên trái theo mô phỏng). Nếu false, View đảo hai phía khi hiển thị.</summary>
        public bool selfIsA;
        public string opponentId = "";
        public string opponentName = "";
        public bool ghost;
        public UnitDto[] boardA = new UnitDto[0];
        public UnitDto[] boardB = new UnitDto[0];
        /// <summary>Kết quả từ góc nhìn người nhận: win / loss / draw (server quyết định).</summary>
        public string outcome = "";
        public int hpLoss;
        /// <summary>true nếu đây là trận người khác đang được xem (người nhận đã bị loại). subject = người được xem.</summary>
        public bool spectating;
        public string subjectId = "";
        public string subjectName = "";
    }

    [Serializable]
    public class ResultDto
    {
        public int placement;
        public PlayerSummaryDto[] standings = new PlayerSummaryDto[0];
        /// <summary>Điểm rank của người nhận trước/sau ván (bằng nhau nếu server không tính rank).</summary>
        public int ratingBefore;
        public int ratingAfter;
        /// <summary>Id bậc rank sau ván (Rating.Tiers), View tra "rank_" + id.</summary>
        public string tier = "";
    }

    [Serializable]
    public class MatchHistoryDto
    {
        public string finishedUtc = "";
        public int rounds;
        public int placement;
        public int ratingBefore;
        public int ratingAfter;
        /// <summary>Tên các người chơi theo hạng 1→4.</summary>
        public string[] standings = new string[0];
        public UnitDto[] board = new UnitDto[0];
        /// <summary>Ván TFT: tướng trên sân cuối ván, dạng "id*sao" (board để trống).</summary>
        public string[] champions = new string[0];
    }

    [Serializable]
    public class ProfileDto
    {
        public string id = "";
        public string name = "";
        public int rating;
        public string tier = "";
        /// <summary>Hạng trên bảng xếp hạng (1 = cao nhất), 0 nếu chưa chơi ván nào.</summary>
        public int rank;
        public int games;
        public int firsts;
        public int topTwo;
        public MatchHistoryDto[] recent = new MatchHistoryDto[0];
    }

    [Serializable]
    public class LeaderboardEntryDto
    {
        public int rank;
        public string id = "";
        public string name = "";
        public int rating;
        public string tier = "";
        public int games;
        public int firsts;
    }

    public static class NetUtil
    {
        public const int ProtocolVersion = 1;

        public static Dictionary<string, UnitDef> DefsById(IEnumerable<UnitDef> defs)
        {
            var map = new Dictionary<string, UnitDef>();
            foreach (var d in defs) if (d != null) map[d.Id] = d;
            if (!map.ContainsKey(SummonDefs.ToadBaby.Id)) map[SummonDefs.ToadBaby.Id] = SummonDefs.ToadBaby;
            if (!map.ContainsKey(SummonDefs.PhoenixChick.Id)) map[SummonDefs.PhoenixChick.Id] = SummonDefs.PhoenixChick;
            return map;
        }

        /// <summary>Băm dữ liệu quân để client/server phát hiện lệch dữ liệu (lệch → trận mô phỏng lại sẽ sai).</summary>
        public static string DefsHash(IEnumerable<UnitDef> defs)
        {
            var list = new List<string>();
            foreach (var d in defs)
                if (d != null && d.Tier >= 1)
                    list.Add(d.Id + ":" + d.Attack + ":" + d.Health + ":" + d.Tier + ":" + d.AbilityId + ":" + (d.IsZodiac ? 1 : 0));
            list.Sort(string.CompareOrdinal);
            ulong h = 14695981039346656037UL;
            foreach (byte c in Encoding.UTF8.GetBytes(ProtocolVersion + "|" + string.Join("|", list)))
            {
                h ^= c;
                h *= 1099511628211UL;
            }
            return h.ToString("x16");
        }

        /// <summary>Mô phỏng lại trận server gửi – cho cùng kết quả vì combat tất định theo seed.</summary>
        public static BattleResult Resimulate(BattleDto dto, IDictionary<string, UnitDef> defs, AbilityRegistry abilities) =>
            BattleSimulator.Run(UnitDto.ToBoard(dto.boardA, defs), UnitDto.ToBoard(dto.boardB, defs), new SeededRandom(dto.seed), abilities);

        public static PlayerSummaryDto Summary(MatchPlayer p, bool connected, bool includeBoard) => new PlayerSummaryDto
        {
            id = p.Id,
            name = p.Name,
            isBot = p.IsBot,
            connected = connected,
            hp = p.State.Hp,
            wins = p.State.Wins,
            eliminated = p.Eliminated,
            placement = p.Placement,
            ready = p.Ready,
            board = includeBoard ? UnitDto.Board(p.State.Board) : new UnitDto[0],
        };

        public static StateDto State(Match match, MatchPlayer p, string roomId, float timeLeft, string lastResult, Func<string, bool> isConnected)
        {
            var s = p.State;
            var dto = new StateDto
            {
                roomId = roomId,
                round = match.Round,
                phase = match.Phase.ToString(),
                timeLeft = timeLeft,
                gold = s.Gold,
                hp = s.Hp,
                wins = s.Wins,
                ready = p.Ready,
                board = UnitDto.Board(s.Board),
                shop = new string[GameRules.ShopSize],
                shopFrozen = (bool[])s.ShopFrozen.Clone(),
                food = new string[GameRules.FoodShopSize],
                foodFrozen = (bool[])s.FoodFrozen.Clone(),
                lastResult = lastResult ?? "",
                levelUpIndex = p.Shop.LastLevelUpIndex,
            };
            for (int i = 0; i < dto.shop.Length; i++) dto.shop[i] = s.Shop[i] != null ? s.Shop[i].Id : "";
            for (int i = 0; i < dto.food.Length; i++) dto.food[i] = s.FoodShop[i] != null ? s.FoodShop[i].Id : "";
            var acts = new List<ActivationDto>();
            foreach (var a in p.Shop.LastActivations) acts.Add(new ActivationDto { abilityId = a.AbilityId, boardIndex = a.BoardIndex });
            dto.activations = acts.ToArray();
            var players = new List<PlayerSummaryDto>();
            // Đội hình đối thủ chỉ lộ ở pha Battle/Finished (giống SAP: không soi đội khi đang mua).
            bool reveal = match.Phase != MatchPhase.Prep;
            foreach (var other in match.Players) players.Add(Summary(other, isConnected(other.Id), reveal || other == p));
            dto.players = players.ToArray();
            return dto;
        }

        public static BattleDto Battle(Match match, MatchBattle mb, string selfId)
        {
            bool selfIsA = mb.PlayerAId == selfId;
            var opp = match.Find(selfIsA ? mb.PlayerBId : mb.PlayerAId);
            var winner = mb.Result.Winner;
            string outcome = winner == BattleOutcome.Draw ? "draw"
                : (winner == BattleOutcome.SideAWins) == selfIsA ? "win" : "loss";
            return new BattleDto
            {
                round = match.Round,
                seed = mb.Seed,
                selfIsA = selfIsA,
                opponentId = opp != null ? opp.Id : "",
                opponentName = opp != null ? opp.Name : "",
                ghost = mb.BIsGhost,
                boardA = UnitDto.Board(mb.BoardA),
                boardB = UnitDto.Board(mb.BoardB),
                outcome = outcome,
                hpLoss = selfIsA ? mb.HpLossA : mb.HpLossB,
            };
        }

        public static FoodDef FoodById(string id)
        {
            foreach (var f in FoodCatalog.All) if (f.Id == id) return f;
            return null;
        }
    }
}
