using System;
using Game.Data;
using Game.Logic;
using Game.Net;
using Game.Online;
using UnityEngine;

namespace Game.View
{
    /// <summary>Presentation boundary, so UI flow can also be exercised without a socket.</summary>
    public interface IOnlineGameSession : IDisposable
    {
        event Action Connected;
        event Action<LobbyDto> LobbyChanged;
        event Action<StateDto> StateChanged;
        event Action<BattleDto, BattleResult> BattleReceived;
        event Action<ResultDto> GameOver;
        event Action<string> Error;
        event Action Disconnected;
        event Action<int> Reconnecting;
        event Action Rejoined;
        event Action<ProfileDto> ProfileReceived;
        event Action<LeaderboardEntryDto[]> LeaderboardReceived;
        IShopActions Shop { get; }
        /// <summary>Kỹ năng đã áp bản cân bằng của phiên – mô tả ở Prep đọc Value/Count từ đây.</summary>
        AbilityRegistry Abilities { get; }
        string PlayerId { get; }
        bool DefsMatch { get; }
        bool IsHost { get; }
        string RoomCode { get; }
        void Connect(string url, string name);
        void QuickMatch();
        void CreateRoom();
        void JoinRoom(string code);
        void StartRoom();
        void Spectate(string playerId);
        void ToggleReady();
        void BattleDone();
        void RequestProfile();
        void RequestLeaderboard();
    }

    public sealed class OnlineSessionAdapter : IOnlineGameSession
    {
        private readonly OnlineSession _session;
        public OnlineSessionAdapter(UnitDatabase database) { _session = OnlineSession.Create(database); }
        public event Action Connected { add => _session.Connected += value; remove => _session.Connected -= value; }
        public event Action<LobbyDto> LobbyChanged { add => _session.LobbyChanged += value; remove => _session.LobbyChanged -= value; }
        public event Action<StateDto> StateChanged { add => _session.StateChanged += value; remove => _session.StateChanged -= value; }
        public event Action<BattleDto, BattleResult> BattleReceived { add => _session.BattleReceived += value; remove => _session.BattleReceived -= value; }
        public event Action<ResultDto> GameOver { add => _session.GameOver += value; remove => _session.GameOver -= value; }
        public event Action<string> Error { add => _session.Error += value; remove => _session.Error -= value; }
        public event Action Disconnected { add => _session.Disconnected += value; remove => _session.Disconnected -= value; }
        public event Action<int> Reconnecting { add => _session.Reconnecting += value; remove => _session.Reconnecting -= value; }
        public event Action Rejoined { add => _session.Rejoined += value; remove => _session.Rejoined -= value; }
        public event Action<ProfileDto> ProfileReceived { add => _session.ProfileReceived += value; remove => _session.ProfileReceived -= value; }
        public event Action<LeaderboardEntryDto[]> LeaderboardReceived { add => _session.LeaderboardReceived += value; remove => _session.LeaderboardReceived -= value; }
        public IShopActions Shop => _session.Shop;
        public AbilityRegistry Abilities => _session.Abilities;
        public string PlayerId => _session.PlayerId;
        public bool DefsMatch => _session.DefsMatch;
        public bool IsHost => _session.IsHost;
        public string RoomCode => _session.RoomCode;
        public void Connect(string url, string name) => _session.Connect(url, name);
        public void QuickMatch() => _session.QuickMatch();
        public void CreateRoom() => _session.CreateRoom();
        public void JoinRoom(string code) => _session.JoinRoom(code);
        public void StartRoom() => _session.StartRoom();
        public void Spectate(string playerId) => _session.Spectate(playerId);
        public void ToggleReady() => _session.ToggleReady();
        public void BattleDone() => _session.BattleDone();
        public void RequestProfile() => _session.RequestProfile();
        public void RequestLeaderboard() => _session.RequestLeaderboard();
        public void Dispose()
        {
            if (_session == null) return;
            _session.Leave();
            UnityEngine.Object.Destroy(_session.gameObject);
        }
    }
}
