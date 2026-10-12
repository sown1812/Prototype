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
        IShopActions Shop { get; }
        string PlayerId { get; }
        bool DefsMatch { get; }
        void Connect(string url, string name);
        void QuickMatch();
        void ToggleReady();
        void BattleDone();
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
        public IShopActions Shop => _session.Shop;
        public string PlayerId => _session.PlayerId;
        public bool DefsMatch => _session.DefsMatch;
        public void Connect(string url, string name) => _session.Connect(url, name);
        public void QuickMatch() => _session.QuickMatch();
        public void ToggleReady() => _session.ToggleReady();
        public void BattleDone() => _session.BattleDone();
        public void Dispose()
        {
            if (_session == null) return;
            _session.Leave();
            UnityEngine.Object.Destroy(_session.gameObject);
        }
    }
}
