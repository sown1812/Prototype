using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Game.Logic.Tft;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.View.Tft
{
    [RequireComponent(typeof(TftPrepController), typeof(CombatPlayer))]
    public sealed class LocalTftSession : MonoBehaviour
    {
        private enum ScreenState { Menu, Prep, Combat, Result }
        [SerializeField] private TextAsset rlPolicyJson;
        private static RlPolicy _cachedRlPolicy;
        private TftPrepController _prep; private CombatPlayer _combat; private TftBoardView _board;
        private TftMatch _match; private TftMenuScreen _menu; private TftMatchHud _hud; private TftPauseScreen _pause; private TftSplashScreen _splash; private TftScreenFade _fade;

        /// <summary>Thời gian giữ màn khởi động (UI_ROADMAP S0). Đủ đọc tên game, không đủ gây khó chịu.</summary>
        private const float SplashSeconds = 1.1f;

        // Chuyển cảnh (TftScreenFade): đổi màn lớn (vào ván, kết quả, về menu) mờ từ tối hẳn; chuẩn bị ↔ giao tranh
        // mỗi vòng chỉ tối nhẹ và ngắn để không mỏi mắt qua hàng chục vòng.
        private const float FadeFull = 1f, FadeFullSeconds = .3f, FadeRound = .55f, FadeRoundSeconds = .22f;
        private TftOfflineSaveData _save;
        private string _rlModelHash;
        private ScreenState _screen = ScreenState.Menu;
        private BotDifficulty _difficulty = BotDifficulty.Normal; private BrainKind _brain = BrainKind.Rule;
        private float _prepDeadline, _hpPreview, _pauseStarted; private int _prepSeconds = -1, _viewPlayerId, _opponentId = -1;
        private bool _paused; private int _announcedStage;
        private Coroutine _roundRoutine; private IReadOnlyList<CombatRecord> _roundCombats;
        private readonly Dictionary<int,int> _previewHpFrom = new Dictionary<int,int>();
        private readonly Dictionary<int,int> _previewHpTo = new Dictionary<int,int>();

        private void Awake()
        {
            _prep = GetComponent<TftPrepController>(); _combat = GetComponent<CombatPlayer>(); _board = GetComponent<TftBoardView>();
            _rlModelHash = TftOfflineSave.PolicyHash(rlPolicyJson != null ? rlPolicyJson.text : null);
            _prep.SetVisible(false); _board.SetVisible(false); _prep.CommandSucceeded += SaveCommand;
            PixelUi.ApplySkin();
            Canvas canvas = FindFirstObjectByType<Canvas>(); if (canvas == null) return;
            Transform safe = canvas.transform.Find("TftSafeArea");
            if (safe == null) { var area = SafeArea.Create(canvas.transform); area.name = "TftSafeArea"; safe = area; }
            _menu = gameObject.AddComponent<TftMenuScreen>(); _menu.Build(safe, StartMatch, ContinueMatch); _menu.SetDatabase(_prep.Database);
            _menu.SetContinueAvailable(TftOfflineSave.TryLoad(out _, _rlModelHash));
            _hud = gameObject.AddComponent<TftMatchHud>(); _hud.Build(safe, BeginCombat, ViewPlayer, () => ViewPlayer(0), StartMatch, BackToMenu, Pause);
            _pause = gameObject.AddComponent<TftPauseScreen>(); _pause.Build(safe, Resume, LeaveToMenu, () => _menu?.ShowSettings());
            _splash = gameObject.AddComponent<TftSplashScreen>(); _splash.Build(safe);
            _fade = TftScreenFade.Create(safe);
        }

        private void OnDestroy() => Ui.ClearSkin();

        private void Start()
        {
            if (_screen != ScreenState.Menu) return;
            _prep.SetVisible(false); _board.SetVisible(false); _hud?.SetMode(false,false,false);
            // Trang chủ chỉ hiện sau màn khởi động; bật cả hai cùng lúc thì trang chủ nhấp nháy phía sau.
            if (_splash != null) { _menu?.SetVisible(false); StartCoroutine(_splash.Run(SplashSeconds, () => _menu?.SetVisible(true))); }
            else _menu?.SetVisible(true);
        }

        private void StartMatch()
        {
            if (_menu != null) { _difficulty = _menu.Difficulty; _brain = _menu.Brain; _prepSeconds = _menu.PrepSeconds; _combat.SetSpeed(_menu.ReplaySpeed); }
            int seed = Environment.TickCount == 0 ? 1 : Environment.TickCount;
            TftOfflineSave.Clear();
            _match = CreateMatch(seed, _difficulty, _brain, _menu != null ? _menu.PlayerAvatar : "knight");
            _save = TftOfflineSave.Create(seed, _difficulty, _brain, _prepSeconds, _menu != null ? _menu.PlayerAvatar : "knight", _rlModelHash);
            _viewPlayerId = 0; _announcedStage = 0; _menu?.SetVisible(false); _fade?.Play(FadeFull, FadeFullSeconds); EnterPrep();
        }

        private TftMatch CreateMatch(int seed, BotDifficulty difficulty, BrainKind brain, string avatar)
        {
            if (brain == BrainKind.Rl && _cachedRlPolicy == null && rlPolicyJson != null) _cachedRlPolicy = RlPolicy.FromJson(rlPolicyJson.text);
            return new TftMatch(new TftMatchSettings { BotCount=7, BotDifficulty=difficulty, BrainForPlayer=brain, BrainForBots=brain,
                RlPolicy=brain == BrainKind.Rl ? _cachedRlPolicy : null, PlayerAvatar=avatar }, seed);
        }

        private void ContinueMatch()
        {
            if (!TftOfflineSave.TryLoad(out TftOfflineSaveData data, _rlModelHash)) { TftOfflineSave.Clear(); _menu?.SetContinueAvailable(false); return; }
            var difficulty = (BotDifficulty)data.difficulty; var brain = (BrainKind)data.brain;
            TftMatch restored = CreateMatch(data.seed, difficulty, brain, data.avatar);
            if (!TftOfflineSave.Replay(restored, data)) { TftOfflineSave.Clear(); _menu?.SetContinueAvailable(false); return; }
            _save=data; _difficulty=difficulty; _brain=brain; _prepSeconds=data.prepSeconds; _match=restored;
            _viewPlayerId=0; _announcedStage=0; _menu?.SetVisible(false); _fade?.Play(FadeFull, FadeFullSeconds); EnterPrep();
        }

        private void SaveCommand(TftSavedCommand command) { if (_screen == ScreenState.Prep && _viewPlayerId == 0) TftOfflineSave.Append(_save, command); }

        private void EnterPrep()
        {
            Feel.PrepMusic();
            _screen = ScreenState.Prep; _opponentId = -1;
            _prepDeadline = _prepSeconds > 0 ? Time.unscaledTime + _prepSeconds : float.PositiveInfinity;
            _match.PrepEndsAtMs = _prepSeconds > 0 ? DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + _prepSeconds * 1000L : 0;
            _combat.Stop(); _board.SetVisible(true);
            _prep.Bind(_match.PlayerById(_viewPlayerId), _match.ShopFor(_viewPlayerId), _viewPlayerId != 0);
            _prep.SetSpectating(_viewPlayerId != 0); _prep.SetVisible(true); _hud?.SetMode(true, true, false);
            AnnounceStage();
        }

        /// <summary>Thông báo nổi ở đầu mỗi giai đoạn mới (và khi vào/tiếp tục ván), như game gốc.</summary>
        private void AnnounceStage()
        {
            if (_hud == null || _match == null || _match.Stage == _announcedStage) return;
            _announcedStage = _match.Stage;
            bool vi = Localization.Language == GameLanguage.Vietnamese;
            string kind = _match.IsPveRound ? (vi ? "Đánh quái PvE" : "PvE creeps") : (vi ? "Đấu người chơi" : "Versus players");
            _hud.Announce(string.Format(vi ? "GIAI ĐOẠN {0}" : "STAGE {0}", _match.Stage),
                string.Format(vi ? "Vòng {0}-{1} · {2}" : "Round {0}-{1} · {2}", _match.Stage, _match.StageRound, kind),
                TftToast.Tone.Info, _match.IsPveRound ? "icon_pve" : "icon_pvp");
        }

        private void Update()
        {
            // Esc như TFT: mở menu tạm dừng, bấm lại thì tiếp tục. Hộp thoại con (cài đặt…) tự đóng bằng Esc trước.
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame && !UiEntrance.EscapeTaken)
            {
                if (_paused) Resume();
                else Pause();
            }
            if (_paused) return;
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
            Feel.Ready(); Feel.BattleMusic();
            var records = _match.EndPrep(); _roundCombats = records;
            var own = records == null ? null : records.FirstOrDefault(x => x.SideOf(0) >= 0);
            if (own == null) { FinishCombat(); return; }
            _screen = ScreenState.Combat; _board.SetVisible(true, false); _prep.SetVisible(false); _hud?.SetMode(true, false, false);
            _fade?.Play(FadeRound, FadeRoundSeconds);
            int side = own.SideOf(0); _opponentId = side == 0 ? (own.PlayerB >= 0 ? own.PlayerB : own.GhostOf) : own.PlayerA;
            string opponent = _match.IsPveRound ? $"PvE {_match.Stage}-{_match.StageRound}" : (own.IsGhost ? (Localization.Language == GameLanguage.Vietnamese ? "Bóng của " : "Ghost of ") : "") + TftMatchHud.DisplayName(Mathf.Max(0,_opponentId));
            string reward = null;
            if (_match.IsPveRound && _match.LastReport != null)
                reward = string.Join(" · ", _match.LastReport.Loot.Where(x => x.PlayerId == 0).Select(x => x.Item != null ? Localization.Get("item." + x.Item.Id) : x.Gold + " " + (Localization.Language == GameLanguage.Vietnamese ? "vàng" : "gold")));
            _combat.ConfigureHud(_brain == BrainKind.Utility, _menu != null && _menu.AiOverlay, opponent, reward);
            _combat.Play(own.Result, own.SetupA, own.SetupB, side == 0, own.DamageToLoser);
            if (_roundRoutine != null) StopCoroutine(_roundRoutine); _roundRoutine = StartCoroutine(CompleteAfter(own.Result.DurationMs/1000f));
        }

        private IEnumerator CompleteAfter(float seconds)
        {
            float elapsed=0; while (elapsed<seconds && !_combat.IsFinished) { elapsed += CombatPlayer.DeltaTime; yield return null; }
            if (_match == null) yield break;
            _combat.Skip(); BeginHpPreview(); elapsed=0;
            while (elapsed<2f) { if (_match == null) yield break; elapsed += CombatPlayer.UiDeltaTime; _hpPreview=Mathf.Clamp01(elapsed/2f); yield return null; }
            FinishCombat();
        }

        private void FinishCombat()
        {
            if (_match == null || _match.Phase != TftPhase.Combat) return;
            if (_roundRoutine != null) StopCoroutine(_roundRoutine); _roundRoutine=null; _combat.Skip(); TftRoundReport report=_match.FinishRound(); _previewHpFrom.Clear(); _previewHpTo.Clear();
            if (!_match.PlayerById(0).IsAlive && _match.Phase != TftPhase.Ended)
            { _match.RecordAllEvents=false; while (_match.Phase != TftPhase.Ended) { _match.EndPrep(); _match.FinishRound(); } }
            if (_match.Phase == TftPhase.Ended)
            { TftOfflineSave.Clear(); _save=null; _screen=ScreenState.Result; TftProfileStats.Record(_match.PlayerById(0).Placement); _combat.Stop(); Feel.StopMusic(); Feel.GameOver(_match.PlayerById(0).Placement==1); _prep.SetVisible(false); _board.SetVisible(false); _hud?.ShowResult(_match); _fade?.Play(FadeFull, FadeFullSeconds); }
            else { TftOfflineSave.Append(_save, new TftSavedCommand("round")); _viewPlayerId=0; _fade?.Play(FadeRound, FadeRoundSeconds); EnterPrep(); if(report!=null) _prep.PlayLoot(report.Loot.Count(x=>x.PlayerId==0&&x.Stashed)); }
        }

        private void ViewPlayer(int id)
        {
            if (_screen != ScreenState.Prep || _match.PlayerById(id) == null) return;
            _viewPlayerId=id; _prep.Bind(_match.PlayerById(id), _match.ShopFor(id), id != 0); _prep.SetSpectating(id != 0);
        }
        private void BackToMenu()
        { if (_roundRoutine != null) { StopCoroutine(_roundRoutine); _roundRoutine = null; } Resume(); _combat.Stop(); _prep.SetVisible(false); _board.SetVisible(false); _match=null; _announcedStage=0; _screen=ScreenState.Menu; _hud?.SetMode(false,false,false); _menu?.RefreshStats(); _menu?.SetVisible(true); _menu?.SetContinueAvailable(TftOfflineSave.TryLoad(out _, _rlModelHash)); _fade?.Play(FadeFull, FadeFullSeconds); }
        private void Pause()
        {
            if (_screen != ScreenState.Prep && _screen != ScreenState.Combat) return;
            _paused=true; _pauseStarted=Time.unscaledTime; CombatPlayer.SetPaused(true); _pause?.Show(true);
        }
        private void Resume()
        {
            if (_paused && _screen == ScreenState.Prep && _prepSeconds > 0) _prepDeadline += Time.unscaledTime-_pauseStarted;
            _paused=false; CombatPlayer.SetPaused(false); _pause?.Show(false);
        }
        private void LeaveToMenu() { Resume(); BackToMenu(); }
        private void BeginHpPreview()
        {
            _previewHpFrom.Clear(); _previewHpTo.Clear(); _hpPreview=0;
            if (_roundCombats == null) return;
            foreach (CombatRecord c in _roundCombats) { AddHpPreview(c.PlayerA,c.DamageToA); if (c.PlayerB>=0) AddHpPreview(c.PlayerB,c.DamageToB); }
        }
        private void AddHpPreview(int id,int damage) { if (_match == null) return; TftPlayer p=_match.PlayerById(id); if (p==null)return; _previewHpFrom[id]=Mathf.Max(0,p.Hp); _previewHpTo[id]=Mathf.Max(0,p.Hp-damage); _hud?.ShowDamage(id,damage); }
        private int DisplayHp(TftPlayer p) => _previewHpFrom.TryGetValue(p.Id,out int from) && _previewHpTo.TryGetValue(p.Id,out int to) ? Mathf.RoundToInt(Mathf.Lerp(from,to,_hpPreview)) : Mathf.Max(0,p.Hp);
    }
}
