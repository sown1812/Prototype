using System;
using Game.Logic.Tft;
using UnityEngine;
using UnityEngine.UI;

namespace Game.View.Tft
{
    /// <summary>Responsive uGUI front-end for the local TFT mode.</summary>
    public sealed class TftMenuScreen : MonoBehaviour
    {
        public const string DifficultyKey = "Tft.BotDifficulty";
        public const string BrainKey = "Tft.Brain";
        public const string PrepKey = "Tft.PrepSeconds";
        public const string SpeedKey = "Tft.ReplaySpeed";
        public const string OverlayKey = "Tft.AiOverlay";
        public const string AvatarKey = "Tft.PlayerAvatar";

        public BotDifficulty Difficulty { get; private set; }
        public BrainKind Brain { get; private set; }
        public int PrepSeconds { get; private set; }
        public float ReplaySpeed { get; private set; }
        public bool AiOverlay { get; private set; }
        public string PlayerAvatar { get; private set; }

        private RectTransform _root;
        private RectTransform _settings, _panel, _settingsPanel;
        private TftGuideScreen _guide;
        private Text _difficultyHint;
        private Text _brainHint;
        private readonly Button[] _difficulty = new Button[3];
        private readonly Button[] _brain = new Button[3];
        private Action _play;
        private Action _continue;
        private Button _continueButton;
        private Button _avatarButton;
        private static readonly string[] Avatars = { "knight", "elf", "necro", "dragon", "beast", "dwarf", "witch", "captain" };

        public void Build(Transform parent, Action play, Action continueMatch = null)
        {
            _play = play;
            _continue = continueMatch;
            Difficulty = (BotDifficulty)PlayerPrefs.GetInt(DifficultyKey, (int)BotDifficulty.Normal);
            Brain = (BrainKind)PlayerPrefs.GetInt(BrainKey, (int)BrainKind.Rule);
            PrepSeconds = PlayerPrefs.GetInt(PrepKey, -1);
            ReplaySpeed = PlayerPrefs.GetFloat(SpeedKey, 1f);
            AiOverlay = PlayerPrefs.GetInt(OverlayKey, 0) != 0;
            PlayerAvatar = PlayerPrefs.GetString(AvatarKey, "knight");

            _root = Ui.Rect("TftMenuScreen", parent);
            _root.Stretch();
            var bg = Ui.Image("MenuBackground", _root, new Color(0.035f, 0.09f, 0.11f));
            bg.rectTransform.Stretch();
            var glow = Ui.Image("ArenaGlow", bg.transform, new Color(0.08f, 0.35f, 0.31f, 0.55f));
            glow.rectTransform.anchorMin = new Vector2(.43f, 0); glow.rectTransform.anchorMax = Vector2.one;
            glow.rectTransform.offsetMin = glow.rectTransform.offsetMax = Vector2.zero;

            _panel = Ui.ParchmentPanel("MenuPanel", _root).rectTransform;
            var layout = _panel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(36, 36, 28, 28); layout.spacing = 12;
            layout.childControlHeight = true; layout.childForceExpandHeight = false;

            Label(_panel, L("ĐẤU TRƯỜNG CHIẾN THUẬT", "TACTICS ARENA"), 36, 70, true);
            _continueButton = Ui.Button("ContinueOffline", _panel, L("TIẾP TỤC VÁN", "CONTINUE MATCH"), new Color(.55f,.38f,.12f), () => _continue?.Invoke());
            Height(_continueButton.gameObject, 64);
            Label(_panel, L("Độ khó bot", "Bot difficulty"), 23, 34, true);
            var difficultyRow = Row(_panel, 74);
            _difficulty[0] = Choice(difficultyRow, L("Dễ", "Easy"), () => SelectDifficulty(BotDifficulty.Easy));
            _difficulty[1] = Choice(difficultyRow, L("Thường", "Normal"), () => SelectDifficulty(BotDifficulty.Normal));
            _difficulty[2] = Choice(difficultyRow, L("Khó", "Hard"), () => SelectDifficulty(BotDifficulty.Hard));
            _difficultyHint = Label(_panel, "", 18, 42, false);

            Label(_panel, L("AI tướng", "Champion AI"), 23, 34, true);
            var brainRow = Row(_panel, 74);
            _brain[0] = Choice(brainRow, "⚙  " + L("Luật", "Rules"), () => SelectBrain(BrainKind.Rule));
            _brain[1] = Choice(brainRow, "◆  Utility", () => SelectBrain(BrainKind.Utility));
            _brain[2] = Choice(brainRow, "✦  RL", () => SelectBrain(BrainKind.Rl));
            _brainHint = Label(_panel, "", 18, 42, false);

            var playButton = Ui.Button("PlayBots", _panel, L("CHƠI VỚI MÁY", "PLAY VS BOTS"), Ui.Accent, () => _play?.Invoke());
            Height(playButton.gameObject, 72);
            var lower = Row(_panel, 58);
            Choice(lower, L("Cẩm nang", "Guide"), () => _guide.Show());
            Choice(lower, L("Cài đặt", "Settings"), () => _settings.gameObject.SetActive(true));
            var language = Ui.Button("Language", _panel, Localization.Language == GameLanguage.Vietnamese ? "English" : "Tiếng Việt", Ui.Secondary, ToggleLanguage);
            Height(language.gameObject, 52);

            BuildSettings();
            _guide = gameObject.AddComponent<TftGuideScreen>(); _guide.Build(_root);
            ApplyLayout();
            Refresh();
        }

        public void SetContinueAvailable(bool available) { if (_continueButton != null) _continueButton.gameObject.SetActive(available); }

        public void SetVisible(bool visible) { if (_root != null) _root.gameObject.SetActive(visible); }

        private void BuildSettings()
        {
            _settings = Ui.Rect("TftSettings", _root);
            _settings.Stretch();
            Ui.Image("Scrim", _settings, new Color(0, 0, 0, .72f)).rectTransform.Stretch();
            _settingsPanel = Ui.ParchmentPanel("SettingsPanel", _settings).rectTransform;
            var layout = _settingsPanel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(42, 42, 34, 34); layout.spacing = 14;
            layout.childControlHeight = true; layout.childForceExpandHeight = false;
            Label(_settingsPanel, L("CÀI ĐẶT", "SETTINGS"), 34, 62, true);
            _avatarButton = Ui.Button("Avatar", _settingsPanel, "", Ui.Secondary, CycleAvatar); Height(_avatarButton.gameObject, 58);
            Label(_settingsPanel, L("Âm lượng", "Volume"), 22, 34, true);
            var sliderGo = Ui.Rect("Volume", _settingsPanel).gameObject; Height(sliderGo, 44);
            var slider = sliderGo.AddComponent<Slider>();
            var baseImage = Ui.Surface("Track", sliderGo.transform, new Color(.1f, .15f, .16f)); baseImage.rectTransform.Stretch();
            var fill = Ui.Surface("Fill", baseImage.transform, Ui.Accent); fill.rectTransform.Stretch();
            slider.fillRect = fill.rectTransform; slider.targetGraphic = fill; slider.value = AudioListener.volume;
            slider.onValueChanged.AddListener(v => { AudioListener.volume = v; PlayerPrefs.SetFloat("Game.SoundVolume", v); });
            Label(_settingsPanel, L("Tốc độ phát lại mặc định", "Default replay speed"), 22, 34, true);
            var speed = Row(_settingsPanel, 58);
            Choice(speed, "×1", () => SaveSpeed(1)); Choice(speed, "×2", () => SaveSpeed(2));
            Label(_settingsPanel, L("Đồng hồ chuẩn bị", "Preparation timer"), 22, 34, true);
            var timer = Row(_settingsPanel, 58);
            Choice(timer, "30s", () => SavePrep(30)); Choice(timer, "45s", () => SavePrep(45)); Choice(timer, "∞", () => SavePrep(-1));
            var overlay = Ui.Button("AiOverlay", _settingsPanel, "", Ui.Secondary, () => { AiOverlay = !AiOverlay; PlayerPrefs.SetInt(OverlayKey, AiOverlay ? 1 : 0); Refresh(); });
            Height(overlay.gameObject, 58);
            var close = Ui.Button("Close", _settingsPanel, L("Xong", "Done"), Ui.Accent, () => _settings.gameObject.SetActive(false)); Height(close.gameObject, 62);
            _settings.gameObject.SetActive(false);
        }

        private void ApplyLayout()
        {
            bool compact = ScreenLayout.Compact || ScreenLayout.Portrait;
            _panel.anchorMin = compact ? new Vector2(.025f,.035f) : new Vector2(.04f,.06f); _panel.anchorMax = compact ? new Vector2(.58f,.965f) : new Vector2(.44f,.94f); _panel.offsetMin = _panel.offsetMax = Vector2.zero;
            _settingsPanel.anchorMin = compact ? new Vector2(.16f,.04f) : new Vector2(.34f,.18f); _settingsPanel.anchorMax = compact ? new Vector2(.84f,.96f) : new Vector2(.66f,.82f); _settingsPanel.offsetMin = _settingsPanel.offsetMax = Vector2.zero;
        }

        private void SelectDifficulty(BotDifficulty value) { Difficulty = value; PlayerPrefs.SetInt(DifficultyKey, (int)value); Refresh(); }
        private void SelectBrain(BrainKind value) { Brain = value; PlayerPrefs.SetInt(BrainKey, (int)value); Refresh(); }
        private void SavePrep(int value) { PrepSeconds = value; PlayerPrefs.SetInt(PrepKey, value); Refresh(); }
        private void SaveSpeed(float value) { ReplaySpeed = value; PlayerPrefs.SetFloat(SpeedKey, value); Refresh(); }
        private void ToggleLanguage() { Localization.SetLanguage(Localization.Language == GameLanguage.Vietnamese ? GameLanguage.English : GameLanguage.Vietnamese); Refresh(); }
        private void CycleAvatar()
        {
            int index = Array.IndexOf(Avatars, PlayerAvatar); PlayerAvatar = Avatars[(index + 1 + Avatars.Length) % Avatars.Length];
            PlayerPrefs.SetString(AvatarKey, PlayerAvatar); Refresh();
        }

        private void Refresh()
        {
            for (int i = 0; i < 3; i++) { Ui.Focus(_difficulty[i].targetGraphic, (int)Difficulty == i); Ui.Focus(_brain[i].targetGraphic, (int)Brain == i); }
            if (_difficultyHint != null) _difficultyHint.text = Difficulty == BotDifficulty.Easy ? L("Chơi thư giãn, bot ít tối ưu.", "Relaxed bots with fewer optimizations.") : Difficulty == BotDifficulty.Hard ? L("Bot quản lý vàng và đội hình quyết liệt.", "Bots optimize economy and positioning.") : L("Trải nghiệm cân bằng cho ván đầu.", "A balanced first-match experience.");
            if (_brainHint != null) _brainHint.text = Brain == BrainKind.Rule ? L("L0 – luật cố định", "L0 – fixed rules") : Brain == BrainKind.Utility ? L("L1 – chấm điểm theo vai trò", "L1 – role-based scoring") : L("L2 – học tăng cường", "L2 – reinforcement learning");
            if (_settings != null)
            {
                if (_avatarButton != null) _avatarButton.SetLabel(L("Avatar: ", "Avatar: ") + PlayerAvatar);
                var b = _settings.Find("SettingsPanel/AiOverlay")?.GetComponent<Button>();
                if (b != null) b.SetLabel(L("Lớp phủ AI: ", "AI overlay: ") + (AiOverlay ? L("Bật", "On") : L("Tắt", "Off")));
            }
        }

        private static RectTransform Row(Transform parent, float height)
        {
            var row = Ui.Rect("Row", parent); Height(row.gameObject, height);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>(); layout.spacing = 10; layout.childControlWidth = true; layout.childForceExpandWidth = true;
            return row;
        }
        private static Button Choice(Transform parent, string text, Action action) { var b = Ui.Button(text, parent, text, Ui.Secondary, action); return b; }
        private static Text Label(Transform parent, string value, int size, float height, bool bold)
        {
            var text = Ui.Text(value, parent, value, size, Ui.Dark, TextAnchor.MiddleLeft); Height(text.gameObject, height); if (bold) Ui.Emphasize(text); return text;
        }
        private static void Height(GameObject go, float value) { var e = go.AddComponent<LayoutElement>(); e.preferredHeight = value; e.minHeight = value; }
        private static string L(string vi, string en) => Localization.Language == GameLanguage.Vietnamese ? vi : en;
    }
}
