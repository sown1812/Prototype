using System;
using System.Collections;
using System.Linq;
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
        private TftMatch _match;
        private ScreenState _screen = ScreenState.Menu;
        private BotDifficulty _difficulty = BotDifficulty.Normal;
        private BrainKind _brain = BrainKind.Rule;
        private float _prepDeadline;
        private Coroutine _roundRoutine;
        private int _viewPlayerId;
        private int _opponentId = -1;
        private GUIStyle _title;
        private GUIStyle _center;

        private void Awake()
        {
            _prep = GetComponent<TftPrepController>();
            _combat = GetComponent<CombatPlayer>();
            _prep.SetVisible(false);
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
            _prepDeadline = Time.unscaledTime + 30f;
            _match.PrepEndsAtMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + 30000;
            _prep.Bind(_match.PlayerById(_viewPlayerId), _match.ShopFor(_viewPlayerId), _viewPlayerId != 0);
            _prep.SetVisible(true);
        }

        private void Update()
        {
            if (_screen == ScreenState.Prep && Time.unscaledTime >= _prepDeadline) BeginCombat();
        }

        private void BeginCombat()
        {
            if (_match == null || _match.Phase != TftPhase.Prep) return;
            var records = _match.EndPrep();
            var own = records == null ? null : records.FirstOrDefault(x => x.SideOf(0) >= 0);
            if (own == null) { FinishCombat(); return; }
            _screen = ScreenState.Combat;
            _prep.SetVisible(false);
            int side = own.SideOf(0);
            _opponentId = side == 0 ? (own.PlayerB >= 0 ? own.PlayerB : own.GhostOf) : own.PlayerA;
            _combat.Play(own.Result, own.SetupA, own.SetupB, side == 0, own.DamageToLoser);
            if (_roundRoutine != null) StopCoroutine(_roundRoutine);
            _roundRoutine = StartCoroutine(CompleteAfter(own.Result.DurationMs / 1000f + 1.2f));
        }

        private IEnumerator CompleteAfter(float seconds)
        {
            float elapsed = 0f;
            while (elapsed < seconds)
            {
                elapsed += Time.unscaledDeltaTime * CombatPlayer.PlaybackSpeed;
                yield return null;
            }
            FinishCombat();
        }

        private void FinishCombat()
        {
            if (_match == null || _match.Phase != TftPhase.Combat) return;
            _combat.Skip();
            _match.FinishRound();
            _roundRoutine = null;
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
                _prep.SetVisible(false);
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
            GUI.Label(new Rect(Screen.width / 2f - 220, 120, 440, 55), "PIXEL TACTICS", _title);
            GUI.Label(new Rect(Screen.width / 2f - 210, 190, 420, 32), "Độ khó bot: " + _difficulty, _center);
            if (GUI.Button(new Rect(Screen.width / 2f - 190, 230, 120, 44), "Dễ")) _difficulty = BotDifficulty.Easy;
            if (GUI.Button(new Rect(Screen.width / 2f - 60, 230, 120, 44), "Thường")) _difficulty = BotDifficulty.Normal;
            if (GUI.Button(new Rect(Screen.width / 2f + 70, 230, 120, 44), "Khó")) _difficulty = BotDifficulty.Hard;
            GUI.Label(new Rect(Screen.width / 2f - 210, 290, 420, 32), "AI tướng: " + _brain, _center);
            if (GUI.Button(new Rect(Screen.width / 2f - 190, 330, 120, 44), "Luật")) _brain = BrainKind.Rule;
            if (GUI.Button(new Rect(Screen.width / 2f - 60, 330, 120, 44), "Utility")) _brain = BrainKind.Utility;
            if (GUI.Button(new Rect(Screen.width / 2f + 70, 330, 120, 44), "RL")) _brain = BrainKind.Rl;
            if (GUI.Button(new Rect(Screen.width / 2f - 150, 410, 300, 58), "CHƠI VỚI MÁY")) StartMatch();
            GUI.enabled = false;
            GUI.Button(new Rect(Screen.width / 2f - 150, 480, 145, 44), "Tìm trận");
            GUI.enabled = true;
            if (GUI.Button(new Rect(Screen.width / 2f + 5, 480, 145, 44), AudioListener.volume > 0f ? "Âm thanh: Bật" : "Âm thanh: Tắt"))
            {
                AudioListener.volume = AudioListener.volume > 0f ? 0f : 1f;
                PlayerPrefs.SetFloat("Game.SoundVolume", AudioListener.volume);
            }
            if (GUI.Button(new Rect(Screen.width / 2f - 150, 535, 300, 42), Localization.Language == GameLanguage.Vietnamese ? "English" : "Tiếng Việt"))
                Localization.SetLanguage(Localization.Language == GameLanguage.Vietnamese ? GameLanguage.English : GameLanguage.Vietnamese);
        }

        private void DrawMatchHud()
        {
            string phase = _screen == ScreenState.Combat ? "GIAO TRANH" : "CHUẨN BỊ";
            int seconds = _screen == ScreenState.Prep ? Mathf.Max(0, Mathf.CeilToInt(_prepDeadline - Time.unscaledTime)) : 0;
            GUI.Box(new Rect(Screen.width / 2f - 155, 8, 310, 54), $"Vòng {_match.Stage}-{_match.StageRound} · {phase}" + (_match.IsPveRound ? " · PvE" : "") + (seconds > 0 ? $" · {seconds}s" : ""));
            if (_screen == ScreenState.Prep && GUI.Button(new Rect(Screen.width / 2f + 165, 12, 125, 44), "Sẵn sàng")) BeginCombat();
            if (_screen == ScreenState.Combat && GUI.Button(new Rect(Screen.width / 2f + 165, 62, 125, 40), "Tiếp tục")) FinishCombat();

            GUI.Box(new Rect(Screen.width - 280, 80, 265, 48 + _match.Players.Count * 56), "8 NGƯỜI CHƠI");
            for (int i = 0; i < _match.Players.Count; i++)
            {
                var p = _match.Players[i];
                bool opponent = p.Id == _opponentId && _screen == ScreenState.Combat;
                string marker = opponent ? "⚔ " : p.Placement > 0 ? "✕ " : "";
                string label = $"{marker}{p.Name}   {Mathf.Max(0, p.Hp)} HP";
                if (GUI.Button(new Rect(Screen.width - 268, 120 + i * 56, 240, 46), label) && _screen == ScreenState.Prep) ViewPlayer(p.Id);
                float hp = Mathf.Clamp01(p.Hp / (float)TftRules.StartHp);
                GUI.Box(new Rect(Screen.width - 258, 159 + i * 56, 220 * hp, 5), "");
            }
            if (_screen == ScreenState.Prep && _viewPlayerId != 0)
                GUI.Label(new Rect(Screen.width / 2f - 150, 65, 300, 34), "Đang xem: " + _match.PlayerById(_viewPlayerId).Name, _center);
        }

        private void DrawResult()
        {
            GUI.Box(new Rect(Screen.width / 2f - 280, 70, 560, 720), "");
            int place = _match.PlayerById(0).Placement;
            GUI.Label(new Rect(Screen.width / 2f - 240, 95, 480, 60), place == 1 ? "CHIẾN THẮNG" : "HẠNG " + place, _title);
            var ordered = _match.Players.OrderBy(p => p.Placement == 0 ? 99 : p.Placement).ToArray();
            for (int i = 0; i < ordered.Length; i++)
                GUI.Label(new Rect(Screen.width / 2f - 190, 175 + i * 54, 380, 45), $"#{ordered[i].Placement}  {ordered[i].Name}  ·  {Mathf.Max(0, ordered[i].Hp)} HP", _center);
            if (GUI.Button(new Rect(Screen.width / 2f - 190, 635, 180, 54), "Chơi lại")) StartMatch();
            if (GUI.Button(new Rect(Screen.width / 2f + 10, 635, 180, 54), "Về menu")) { _combat.Stop(); _match = null; _screen = ScreenState.Menu; }
        }
    }
}
