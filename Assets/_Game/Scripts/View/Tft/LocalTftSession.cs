using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Game.Logic.Tft;
using UnityEngine;

namespace Game.View.Tft
{
    [RequireComponent(typeof(TftPrepController), typeof(CombatPlayer))]
    public sealed class LocalTftSession : MonoBehaviour
    {
        private enum ScreenState { Menu, Prep, Combat, Result }
        [SerializeField] private TextAsset rlPolicyJson;
        private static RlPolicy _cachedRlPolicy;
        private TftPrepController _prep; private CombatPlayer _combat; private TftBoardView _board;
        private TftMatch _match; private TftMenuScreen _menu; private TftMatchHud _hud;
        private ScreenState _screen = ScreenState.Menu;
        private BotDifficulty _difficulty = BotDifficulty.Normal; private BrainKind _brain = BrainKind.Rule;
        private float _prepDeadline, _hpPreview; private int _prepSeconds = -1, _viewPlayerId, _opponentId = -1;
        private Coroutine _roundRoutine; private IReadOnlyList<CombatRecord> _roundCombats;
        private readonly Dictionary<int,int> _previewHpFrom = new Dictionary<int,int>();
        private readonly Dictionary<int,int> _previewHpTo = new Dictionary<int,int>();

        private void Awake()
        {
            _prep = GetComponent<TftPrepController>(); _combat = GetComponent<CombatPlayer>(); _board = GetComponent<TftBoardView>();
            _prep.SetVisible(false); _board.SetVisible(false);
            Canvas canvas = FindFirstObjectByType<Canvas>(); if (canvas == null) return;
            Transform safe = canvas.transform.Find("TftSafeArea");
            if (safe == null) { var area = SafeArea.Create(canvas.transform); area.name = "TftSafeArea"; safe = area; }
            _menu = gameObject.AddComponent<TftMenuScreen>(); _menu.Build(safe, StartMatch);
            _hud = gameObject.AddComponent<TftMatchHud>(); _hud.Build(safe, BeginCombat, ViewPlayer, () => ViewPlayer(0), StartMatch, BackToMenu);
        }

        private void Start() { if (_screen == ScreenState.Menu) { _prep.SetVisible(false); _board.SetVisible(false); _hud?.SetMode(false,false,false); _menu?.SetVisible(true); } }

        private void StartMatch()
        {
            if (_menu != null) { _difficulty = _menu.Difficulty; _brain = _menu.Brain; _prepSeconds = _menu.PrepSeconds; _combat.SetSpeed(_menu.ReplaySpeed); }
            if (_brain == BrainKind.Rl && _cachedRlPolicy == null && rlPolicyJson != null) _cachedRlPolicy = RlPolicy.FromJson(rlPolicyJson.text);
            _match = new TftMatch(new TftMatchSettings { BotCount=7, BotDifficulty=_difficulty, BrainForPlayer=_brain, BrainForBots=_brain, RlPolicy=_brain == BrainKind.Rl ? _cachedRlPolicy : null, PlayerAvatar=_menu != null ? _menu.PlayerAvatar : "knight" }, Environment.TickCount);
            _viewPlayerId = 0; _menu?.SetVisible(false); EnterPrep();
        }

        private void EnterPrep()
        {
            _screen = ScreenState.Prep; _opponentId = -1;
            _prepDeadline = _prepSeconds > 0 ? Time.unscaledTime + _prepSeconds : float.PositiveInfinity;
            _match.PrepEndsAtMs = _prepSeconds > 0 ? DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + _prepSeconds * 1000L : 0;
            _combat.Stop(); _board.SetVisible(true);
            _prep.Bind(_match.PlayerById(_viewPlayerId), _match.ShopFor(_viewPlayerId), _viewPlayerId != 0);
            _prep.SetSpectating(_viewPlayerId != 0); _prep.SetVisible(true); _hud?.SetMode(true, true, false);
        }

        private void Update()
        {
            if (_screen == ScreenState.Prep && _prepSeconds > 0 && Time.unscaledTime >= _prepDeadline) BeginCombat();
            if (_match != null && (_screen == ScreenState.Prep || _screen == ScreenState.Combat))
            {
                int seconds = _screen == ScreenState.Prep && _prepSeconds > 0 ? Mathf.Max(0, Mathf.CeilToInt(_prepDeadline-Time.unscaledTime)) : 0;
                _hud?.Refresh(_match, _screen == ScreenState.Prep, _viewPlayerId, _opponentId, seconds, _prepSeconds, DisplayHp);
            }
        }

        private void BeginCombat()
        {
            if (_match == null || _match.Phase != TftPhase.Prep) return;
            var records = _match.EndPrep(); _roundCombats = records;
            var own = records == null ? null : records.FirstOrDefault(x => x.SideOf(0) >= 0);
            if (own == null) { FinishCombat(); return; }
            _screen = ScreenState.Combat; _board.SetVisible(true); _prep.SetVisible(false); _hud?.SetMode(true, false, false);
            int side = own.SideOf(0); _opponentId = side == 0 ? (own.PlayerB >= 0 ? own.PlayerB : own.GhostOf) : own.PlayerA;
            string opponent = _match.IsPveRound ? $"PvE {_match.Stage}-{_match.StageRound}" : (own.IsGhost ? (Localization.Language == GameLanguage.Vietnamese ? "Bóng của " : "Ghost of ") : "") + TftMatchHud.DisplayName(Mathf.Max(0,_opponentId));
            string reward = null;
            if (_match.IsPveRound && _match.LastReport != null)
                reward = string.Join(" · ", _match.LastReport.Loot.Where(x => x.PlayerId == 0).Select(x => x.Item != null ? x.Item.Id : x.Gold + " gold"));
            _combat.ConfigureHud(_brain == BrainKind.Utility, _menu != null && _menu.AiOverlay, opponent, reward);
            _combat.Play(own.Result, own.SetupA, own.SetupB, side == 0, own.DamageToLoser);
            if (_roundRoutine != null) StopCoroutine(_roundRoutine); _roundRoutine = StartCoroutine(CompleteAfter(own.Result.DurationMs/1000f));
        }

        private IEnumerator CompleteAfter(float seconds)
        {
            float elapsed=0; while (elapsed<seconds) { elapsed += Time.unscaledDeltaTime*CombatPlayer.PlaybackSpeed; yield return null; }
            _combat.Skip(); BeginHpPreview(); elapsed=0;
            while (elapsed<2f) { elapsed += Time.unscaledDeltaTime; _hpPreview=Mathf.Clamp01(elapsed/2f); yield return null; }
            FinishCombat();
        }

        private void FinishCombat()
        {
            if (_match == null || _match.Phase != TftPhase.Combat) return;
            if (_roundRoutine != null) StopCoroutine(_roundRoutine); _roundRoutine=null; _combat.Skip(); _match.FinishRound(); _previewHpFrom.Clear(); _previewHpTo.Clear();
            if (!_match.PlayerById(0).IsAlive && _match.Phase != TftPhase.Ended)
            { _match.RecordAllEvents=false; while (_match.Phase != TftPhase.Ended) { _match.EndPrep(); _match.FinishRound(); } }
            if (_match.Phase == TftPhase.Ended)
            { _screen=ScreenState.Result; _combat.Stop(); _prep.SetVisible(false); _board.SetVisible(false); _hud?.ShowResult(_match); }
            else { _viewPlayerId=0; EnterPrep(); }
        }

        private void ViewPlayer(int id)
        {
            if (_screen != ScreenState.Prep || _match.PlayerById(id) == null) return;
            _viewPlayerId=id; _prep.Bind(_match.PlayerById(id), _match.ShopFor(id), id != 0); _prep.SetSpectating(id != 0);
        }
        private void BackToMenu()
        { _combat.Stop(); _prep.SetVisible(false); _board.SetVisible(false); _match=null; _screen=ScreenState.Menu; _hud?.SetMode(false,false,false); _menu?.SetVisible(true); }
        private void BeginHpPreview()
        {
            _previewHpFrom.Clear(); _previewHpTo.Clear(); _hpPreview=0;
            if (_roundCombats == null) return;
            foreach (CombatRecord c in _roundCombats) { AddHpPreview(c.PlayerA,c.DamageToA); if (c.PlayerB>=0) AddHpPreview(c.PlayerB,c.DamageToB); }
        }
        private void AddHpPreview(int id,int damage) { TftPlayer p=_match.PlayerById(id); if (p==null)return; _previewHpFrom[id]=Mathf.Max(0,p.Hp); _previewHpTo[id]=Mathf.Max(0,p.Hp-damage); }
        private int DisplayHp(TftPlayer p) => _previewHpFrom.TryGetValue(p.Id,out int from) && _previewHpTo.TryGetValue(p.Id,out int to) ? Mathf.RoundToInt(Mathf.Lerp(from,to,_hpPreview)) : Mathf.Max(0,p.Hp);
    }
}
