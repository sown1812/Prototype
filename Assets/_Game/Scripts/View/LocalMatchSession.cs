using System;
using System.Linq;
using Game.Data;
using Game.Logic;
using Game.Net;
using UnityEngine;

namespace Game.View
{
    /// <summary>
    /// Chơi với máy: chạy Match 4 người ngay trên máy (bạn + 3 bot), phát cùng sự kiện như phiên online
    /// để OnlineGameController dùng lại toàn bộ màn hình. Luật nằm trong Match; ở đây chỉ điều phối pha như Room của server.
    /// </summary>
    public sealed class LocalMatchSession : MonoBehaviour, IOnlineGameSession
    {
        public const string SelfId = "local";
        public const float PrepSeconds = 30f;
        private static readonly string[] BotNames = { "Bot Tý", "Bot Sửu", "Bot Dần", "Bot Mão", "Bot Thìn", "Bot Tỵ" };

        public event Action Connected;
        public event Action<LobbyDto> LobbyChanged { add { } remove { } }
        public event Action<StateDto> StateChanged;
        public event Action<BattleDto, BattleResult> BattleReceived;
        public event Action<ResultDto> GameOver;
        public event Action<string> Error { add { } remove { } }
        public event Action Disconnected { add { } remove { } }
        public event Action<int> Reconnecting { add { } remove { } }
        public event Action Rejoined { add { } remove { } }
        public event Action<ProfileDto> ProfileReceived { add { } remove { } }
        public event Action<LeaderboardEntryDto[]> LeaderboardReceived { add { } remove { } }

        public IShopActions Shop => _self.Shop;
        public AbilityRegistry Abilities { get; private set; }
        public string PlayerId => SelfId;
        public bool DefsMatch => true;
        public bool IsHost => true;
        public string RoomCode => "";
        public Match Match => _match;

        private Match _match;
        private MatchPlayer _self;
        private string _name = "";
        private string _spectate;
        private float _deadline;
        private bool _awaitingReplay;

        /// <param name="balanceJson">Nội dung <c>Data/Balance/balance.json</c> – cùng bản cân bằng server gửi khi vào phòng, để chơi với máy khớp online.</param>
        public static LocalMatchSession Create(UnitDatabase db, int seed = 0, string balanceJson = null)
        {
            var s = new GameObject("LocalMatch").AddComponent<LocalMatchSession>();
            var defs = db.ToDefs();
            var abilities = AbilityRegistry.CreateDefault();
            Economy economy = null;
            if (!string.IsNullOrEmpty(balanceJson))
            {
                try
                {
                    var balance = BalanceDto.FromConfigJson(balanceJson);
                    defs = balance.ApplyDefs(defs);
                    balance.ApplyAbilities(abilities);
                    economy = balance.CreateEconomy();
                }
                catch (Exception e) { Debug.LogWarning("LocalMatchSession: bỏ qua balance.json lỗi – " + e.Message); }
            }
            s._match = new Match(defs, new SeededRandom(seed != 0 ? seed : Environment.TickCount), abilities);
            if (economy != null) s._match.Economy = economy;
            s.Abilities = abilities;
            // Prep cần Shop ngay khi phiên được tạo, trước Connect – tên thật được thay khi gửi DTO.
            s._self = s._match.AddPlayer(SelfId, SelfId, false);
            return s;
        }

        public void Connect(string url, string name) { _name = name ?? ""; Connected?.Invoke(); }
        public void QuickMatch() => StartMatch();
        public void CreateRoom() => StartMatch();
        public void JoinRoom(string code) => StartMatch();
        public void StartRoom() => StartMatch();
        public void Spectate(string playerId) => _spectate = playerId;
        public void RequestProfile() { }
        public void RequestLeaderboard() { }

        private bool _holdPrep;

        /// <summary>Hướng dẫn đang mở: dừng đồng hồ pha chuẩn bị; thả ra thì tính lại đủ thời gian.</summary>
        public bool HoldPrep
        {
            get => _holdPrep;
            set
            {
                if (_holdPrep == value) return;
                _holdPrep = value;
                if (value || _match == null || _match.Phase != MatchPhase.Prep) return;
                _deadline = Time.unscaledTime + PrepSeconds;
                EmitState("");
            }
        }

        public void ToggleReady()
        {
            if (_match.Phase != MatchPhase.Prep || _self.Eliminated) return;
            _self.Ready = !_self.Ready;
            EmitState(ShopResult.Ok.ToString());
        }

        public void BattleDone()
        {
            if (_match.Phase != MatchPhase.Battle || !_awaitingReplay) return;
            _awaitingReplay = false;
            Advance();
        }

        private void StartMatch()
        {
            if (_match.Phase != MatchPhase.Lobby) return;
            for (int i = 0; _match.Players.Count < Match.MaxPlayers; i++)
                _match.AddPlayer("bot_" + i, BotNames[i % BotNames.Length], true);
            _match.Start();
            _deadline = Time.unscaledTime + PrepSeconds;
            EmitState("");
        }

        private void Update()
        {
            if (_match == null) return;
            if (_match.Phase == MatchPhase.Prep && ((!_holdPrep && Time.unscaledTime >= _deadline) || _match.AllHumansReady())) Resolve();
            else if (_match.Phase == MatchPhase.Battle && !_awaitingReplay) Advance();
        }

        private void Resolve()
        {
            _match.ResolveRound();
            var battle = BattleForSelf(out var result);
            _awaitingReplay = battle != null;
            if (battle != null) BattleReceived?.Invoke(battle, result);
            EmitState("");
        }

        private void Advance()
        {
            if (_match.NextRound())
            {
                _deadline = Time.unscaledTime + PrepSeconds;
                EmitState("");
            }
            else Finish();
        }

        private MatchBattle OwnBattle(MatchPlayer p) =>
            _match.LastBattles.FirstOrDefault(b => b.PlayerAId == p.Id || (b.PlayerBId == p.Id && !b.BIsGhost));

        /// <summary>Trận của bạn; đã bị loại thì xem trận người đã chọn, mặc định người nhiều máu nhất.</summary>
        private BattleDto BattleForSelf(out BattleResult result)
        {
            result = null;
            var own = OwnBattle(_self);
            if (own != null) { result = own.Result; return NetUtil.Battle(_match, own, _self.Id); }
            var subject = _match.Find(_spectate ?? "");
            if (subject == null || subject.Eliminated || OwnBattle(subject) == null)
                subject = _match.Alive().Where(a => OwnBattle(a) != null).OrderByDescending(a => a.State.Hp).FirstOrDefault();
            if (subject == null) return null;
            var mb = OwnBattle(subject);
            var dto = NetUtil.Battle(_match, mb, subject.Id);
            dto.spectating = true; dto.subjectId = subject.Id; dto.subjectName = subject.Name; dto.hpLoss = 0;
            result = mb.Result;
            return dto;
        }

        private void Finish()
        {
            var standings = _match.Players.OrderBy(p => p.Placement).Select(p => NetUtil.Summary(p, true, true)).ToArray();
            GameOver?.Invoke(new ResultDto { placement = _self.Placement, standings = Rename(standings) });
        }

        private void EmitState(string lastResult)
        {
            var dto = NetUtil.State(_match, _self, "", Mathf.Max(0, _deadline - Time.unscaledTime), lastResult, _ => true);
            Rename(dto.players);
            StateChanged?.Invoke(dto);
        }

        private PlayerSummaryDto[] Rename(PlayerSummaryDto[] players)
        {
            foreach (var p in players) if (p != null && p.id == SelfId) p.name = _name;
            return players;
        }

        public void Dispose()
        {
            if (this != null) Destroy(gameObject);
        }
    }
}
