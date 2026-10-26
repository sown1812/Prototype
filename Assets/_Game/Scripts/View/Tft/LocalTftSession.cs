using System;
using System.Collections;
using System.Linq;
using System.Collections.Generic;
using Game.Logic.Tft;
using UnityEngine;

namespace Game.View.Tft
{
    /// <summary>Điều phối một ván TFT 8 người cục bộ; toàn bộ luật và bot nằm trong TftMatch.</summary>
    [RequireComponent(typeof(TftPrepController), typeof(CombatPlayer))]
    public sealed class LocalTftSession : MonoBehaviour
    {
        private enum ScreenState { Menu, Prep, Combat, Result }

        [SerializeField] private TextAsset rlPolicyJson;
        private static RlPolicy _cachedRlPolicy;

        private TftPrepController _prep;
        private CombatPlayer _combat;
        private TftBoardView _board;
        private TftMatch _match;
        private ScreenState _screen = ScreenState.Menu;
        private BotDifficulty _difficulty = BotDifficulty.Normal;
        private BrainKind _brain = BrainKind.Rule;
        private float _prepDeadline;
        private int _prepSeconds = -1;
        private Coroutine _roundRoutine;
        private int _viewPlayerId;
        private int _opponentId = -1;
        private IReadOnlyList<CombatRecord> _roundCombats;
        private readonly Dictionary<int, int> _previewHpFrom = new Dictionary<int, int>();
        private readonly Dictionary<int, int> _previewHpTo = new Dictionary<int, int>();
        private float _hpPreview;
        private GUIStyle _title;
        private GUIStyle _center;

        private void Awake()
        {
            _prep = GetComponent<TftPrepController>();
            _combat = GetComponent<CombatPlayer>();
            _board = GetComponent<TftBoardView>();
            _prep.SetVisible(false);
            _board.SetVisible(false);
        }

        private void StartMatch()
        {
            if (_brain == BrainKind.Rl && _cachedRlPolicy == null && rlPolicyJson != null)
                _cachedRlPolicy = RlPolicy.FromJson(rlPolicyJson.text);
            var settings = new TftMatchSettings
            {
                BotCount = 7,
                BotDifficulty = _difficulty,
                BrainForPlayer = _brain,
                BrainForBots = _brain,
                RlPolicy = _brain == BrainKind.Rl ? _cachedRlPolicy : null
            };
            _match = new TftMatch(settings, Environment.TickCount);
            _viewPlayerId = 0;
            EnterPrep();
        }

        private void EnterPrep()
        {
            _screen = ScreenState.Prep;
            _prepDeadline = _prepSeconds > 0 ? Time.unscaledTime + _prepSeconds : float.PositiveInfinity;
            _match.PrepEndsAtMs = _prepSeconds > 0 ? DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + _prepSeconds * 1000L : 0;
            _combat.Stop();
            _board.SetVisible(true);
            _prep.Bind(_match.PlayerById(_viewPlayerId), _match.ShopFor(_viewPlayerId), _viewPlayerId != 0);
            _prep.SetVisible(true);
        }

        private void Update()
        {
            if (_screen == ScreenState.Prep && _prepSeconds > 0 && Time.unscaledTime >= _prepDeadline) BeginCombat();
        }

        private void BeginCombat()
        {
            if (_match == null || _match.Phase != TftPhase.Prep) return;
            var records = _match.EndPrep();
            _roundCombats = records;
            var own = records == null ? null : records.FirstOrDefault(x => x.SideOf(0) >= 0);
            if (own == null) { FinishCombat(); return; }
            _screen = ScreenState.Combat;
            _board.SetVisible(true);
            _prep.SetVisible(false);
            int side = own.SideOf(0);
            _opponentId = side == 0 ? (own.PlayerB >= 0 ? own.PlayerB : own.GhostOf) : own.PlayerA;
            _combat.Play(own.Result, own.SetupA, own.SetupB, side == 0, own.DamageToLoser);
            if (_roundRoutine != null) StopCoroutine(_roundRoutine);
            _roundRoutine = StartCoroutine(CompleteAfter(own.Result.DurationMs / 1000f));
        }

        private IEnumerator CompleteAfter(float seconds)
        {
            float elapsed = 0f;
            while (elapsed < seconds)
            {
                elapsed += Time.unscaledDeltaTime * CombatPlayer.PlaybackSpeed;
                yield return null;
            }
            _combat.Skip();
            BeginHpPreview();
            elapsed = 0f;
            while (elapsed < 2f)
            {
                elapsed += Time.unscaledDeltaTime;
                _hpPreview = Mathf.Clamp01(elapsed / 2f);
                yield return null;
            }
            FinishCombat();
        }

        private void FinishCombat()
        {
            if (_match == null || _match.Phase != TftPhase.Combat) return;
            if (_roundRoutine != null) StopCoroutine(_roundRoutine);
            _roundRoutine = null;
            _combat.Skip();
            _match.FinishRound();
            _previewHpFrom.Clear();
            _previewHpTo.Clear();
            if (!_match.PlayerById(0).IsAlive && _match.Phase != TftPhase.Ended)
            {
                // Người chơi đã bị loại: chạy nhanh phần còn lại để bảng kết quả luôn có đủ hạng 1–8.
                _match.RecordAllEvents = false;
                while (_match.Phase != TftPhase.Ended)
                {
                    _match.EndPrep();
                    _match.FinishRound();
                }
            }
            if (_match.Phase == TftPhase.Ended)
            {
                _screen = ScreenState.Result;
                _combat.Stop();
                _prep.SetVisible(false);
                _board.SetVisible(false);
            }
            else
            {
                _viewPlayerId = 0;
                EnterPrep();
            }
        }

        private void ViewPlayer(int id)
        {
            if (_screen != ScreenState.Prep || _match.PlayerById(id) == null) return;
            _viewPlayerId = id;
            _prep.Bind(_match.PlayerById(id), _match.ShopFor(id), id != 0);
        }

        private void OnGUI()
        {
            _title ??= new GUIStyle(GUI.skin.label) { fontSize = 32, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            _center ??= new GUIStyle(GUI.skin.label) { fontSize = 19, alignment = TextAnchor.MiddleCenter };
            if (_screen == ScreenState.Menu) DrawMenu();
            else if (_screen == ScreenState.Result) DrawResult();
            else DrawMatchHud();
        }

        private void DrawMenu()
        {
            GUI.Box(new Rect(Screen.width / 2f - 250, 90, 500, 520), "");
            GUI.Label(new Rect(Screen.width / 2f - 220, 120, 440, 55), Localization.Get("tft.menu.title"), _title);
            GUI.Label(new Rect(Screen.width / 2f - 210, 190, 420, 32), Localization.Format("tft.menu.bot_difficulty", DifficultyText()), _center);
            if (GUI.Button(new Rect(Screen.width / 2f - 190, 230, 120, 44), Localization.Get("tft.difficulty.easy"))) _difficulty = BotDifficulty.Easy;
            if (GUI.Button(new Rect(Screen.width / 2f - 60, 230, 120, 44), Localization.Get("tft.difficulty.normal"))) _difficulty = BotDifficulty.Normal;
            if (GUI.Button(new Rect(Screen.width / 2f + 70, 230, 120, 44), Localization.Get("tft.difficulty.hard"))) _difficulty = BotDifficulty.Hard;
            GUI.Label(new Rect(Screen.width / 2f - 210, 282, 420, 32), Localization.Format("tft.menu.ai", BrainText()), _center);
            if (GUI.Button(new Rect(Screen.width / 2f - 190, 318, 120, 44), Localization.Get("tft.ai.rule"))) _brain = BrainKind.Rule;
            if (GUI.Button(new Rect(Screen.width / 2f - 60, 318, 120, 44), Localization.Get("tft.ai.utility"))) _brain = BrainKind.Utility;
            if (GUI.Button(new Rect(Screen.width / 2f + 70, 318, 120, 44), Localization.Get("tft.ai.rl"))) _brain = BrainKind.Rl;
            GUI.Label(new Rect(Screen.width / 2f - 210, 367, 420, 30), Localization.Get("tft.prep_timer"), _center);
            if (GUI.Button(new Rect(Screen.width / 2f - 190, 398, 120, 40), "30s")) _prepSeconds = 30;
            if (GUI.Button(new Rect(Screen.width / 2f - 60, 398, 120, 40), "45s")) _prepSeconds = 45;
            if (GUI.Button(new Rect(Screen.width / 2f + 70, 398, 120, 40), Localization.Get("tft.unlimited"))) _prepSeconds = -1;
            if (GUI.Button(new Rect(Screen.width / 2f - 150, 450, 300, 58), Localization.Get("tft.play_bots"))) StartMatch();
            GUI.enabled = false;
            GUI.Button(new Rect(Screen.width / 2f - 150, 516, 145, 44), Localization.Get("find_match"));
            GUI.enabled = true;
            if (GUI.Button(new Rect(Screen.width / 2f + 5, 516, 145, 44), Localization.Get(AudioListener.volume > 0f ? "tft.sound_on" : "tft.sound_off")))
            {
                AudioListener.volume = AudioListener.volume > 0f ? 0f : 1f;
                PlayerPrefs.SetFloat("Game.SoundVolume", AudioListener.volume);
            }
            if (GUI.Button(new Rect(Screen.width / 2f - 150, 565, 300, 42), Localization.Language == GameLanguage.Vietnamese ? "English" : "Tiếng Việt"))
                Localization.SetLanguage(Localization.Language == GameLanguage.Vietnamese ? GameLanguage.English : GameLanguage.Vietnamese);
        }

        private void DrawMatchHud()
        {
            string phase = Localization.Get(_screen == ScreenState.Combat ? "tft.phase.combat" : "tft.phase.prep");
            int seconds = _screen == ScreenState.Prep && _prepSeconds > 0 ? Mathf.Max(0, Mathf.CeilToInt(_prepDeadline - Time.unscaledTime)) : 0;
            string hud = Localization.Format("tft.round_hud", _match.Stage, _match.StageRound, phase) + (_match.IsPveRound ? " · PvE" : "") + (seconds > 0 ? $" · {seconds}s" : "");
            GUI.Box(new Rect(Screen.width / 2f - 155, 8, 310, 54), hud);
            if (_screen == ScreenState.Prep && GUI.Button(new Rect(Screen.width / 2f + 165, 12, 125, 44), Localization.Get("ready"))) BeginCombat();
            if (_screen == ScreenState.Combat && GUI.Button(new Rect(Screen.width / 2f + 165, 62, 125, 40), Localization.Get("tft.continue"))) FinishCombat();

            GUI.Box(new Rect(Screen.width - 280, 80, 265, 48 + _match.Players.Count * 56), Localization.Get("tft.players"));
            for (int i = 0; i < _match.Players.Count; i++)
            {
                var p = _match.Players[i];
                bool opponent = p.Id == _opponentId && _screen == ScreenState.Combat;
                string marker = opponent ? "⚔ " : p.Placement > 0 ? "✕ " : "";
                int shownHp = DisplayHp(p);
                string label = $"{marker}{p.Name}   {shownHp} HP";
                if (GUI.Button(new Rect(Screen.width - 268, 120 + i * 56, 240, 46), label) && _screen == ScreenState.Prep) ViewPlayer(p.Id);
                float hp = Mathf.Clamp01(shownHp / (float)TftRules.StartHp);
                GUI.Box(new Rect(Screen.width - 258, 159 + i * 56, 220 * hp, 5), "");
            }
            if (_screen == ScreenState.Prep && _viewPlayerId != 0)
                GUI.Label(new Rect(Screen.width / 2f - 150, 65, 300, 34), Localization.Format("tft.watching", _match.PlayerById(_viewPlayerId).Name), _center);
        }

        private void DrawResult()
        {
            GUI.Box(new Rect(Screen.width / 2f - 280, 70, 560, 720), "");
            int place = _match.PlayerById(0).Placement;
            GUI.Label(new Rect(Screen.width / 2f - 240, 95, 480, 60), place == 1 ? Localization.Get("tft.result.victory") : Localization.Format("tft.result.place", place), _title);
            var ordered = _match.Players.OrderBy(p => p.Placement == 0 ? 99 : p.Placement).ToArray();
            for (int i = 0; i < ordered.Length; i++)
                GUI.Label(new Rect(Screen.width / 2f - 190, 175 + i * 54, 380, 45), $"#{ordered[i].Placement}  {ordered[i].Name}  ·  {Mathf.Max(0, ordered[i].Hp)} HP", _center);
            if (GUI.Button(new Rect(Screen.width / 2f - 190, 635, 180, 54), Localization.Get("restart"))) StartMatch();
            if (GUI.Button(new Rect(Screen.width / 2f + 10, 635, 180, 54), Localization.Get("tft.back_menu"))) { _combat.Stop(); _board.SetVisible(false); _match = null; _screen = ScreenState.Menu; }
        }

        private string DifficultyText() => Localization.Get(_difficulty == BotDifficulty.Easy ? "tft.difficulty.easy" : _difficulty == BotDifficulty.Hard ? "tft.difficulty.hard" : "tft.difficulty.normal");
        private string BrainText() => Localization.Get(_brain == BrainKind.Rule ? "tft.ai.rule" : _brain == BrainKind.Rl ? "tft.ai.rl" : "tft.ai.utility");

        private void BeginHpPreview()
        {
            _previewHpFrom.Clear();
            _previewHpTo.Clear();
            _hpPreview = 0f;
            if (_roundCombats == null) return;
            foreach (CombatRecord combat in _roundCombats)
            {
                AddHpPreview(combat.PlayerA, combat.DamageToA);
                if (combat.PlayerB >= 0) AddHpPreview(combat.PlayerB, combat.DamageToB);
            }
        }

        private void AddHpPreview(int playerId, int damage)
        {
            TftPlayer player = _match.PlayerById(playerId);
            if (player == null) return;
            _previewHpFrom[playerId] = Mathf.Max(0, player.Hp);
            _previewHpTo[playerId] = Mathf.Max(0, player.Hp - damage);
        }

        private int DisplayHp(TftPlayer player)
        {
            if (_previewHpFrom.TryGetValue(player.Id, out int from) && _previewHpTo.TryGetValue(player.Id, out int to))
                return Mathf.RoundToInt(Mathf.Lerp(from, to, _hpPreview));
            return Mathf.Max(0, player.Hp);
        }
    }
}
