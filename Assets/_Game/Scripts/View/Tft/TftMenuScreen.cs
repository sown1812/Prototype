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
        private Button _playButton, _guideButton, _settingsButton, _languageButton, _settingsClose;
        private Text _titleLabel, _difficultyLabel, _brainLabel, _settingsTitle, _volumeLabel, _speedLabel, _timerLabel;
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
            Sprite menuArt = TftArt.Ui("menu_bg");
            var bg = menuArt != null ? Ui.Background("MenuBackground", _root, menuArt, Color.black) : Ui.Image("MenuBackground", _root, new Color(0.035f, 0.09f, 0.11f));
            bg.rectTransform.Stretch();
            var glow = Ui.Image("ArenaGlow", bg.transform, new Color(0.08f, 0.35f, 0.31f, menuArt != null ? 0f : 0.55f));
            glow.rectTransform.anchorMin = new Vector2(.43f, 0); glow.rectTransform.anchorMax = Vector2.one;
            glow.rectTransform.offsetMin = glow.rectTransform.offsetMax = Vector2.zero;

            _panel = PixelUi.FramedPanel("MenuPanel", _root).rectTransform;
            var layout = _panel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(36, 36, 28, 28); layout.spacing = 12;
            layout.childControlHeight = true; layout.childForceExpandHeight = false;

            _titleLabel=Label(_panel, "", 36, 70, true);
            _titleLabel.color=PixelUi.GoldBright;_titleLabel.alignment=TextAnchor.MiddleCenter;PixelUi.PixelShadow(_titleLabel);
            _continueButton = Ui.Button("ContinueOffline", _panel, L("TIẾP TỤC VÁN", "CONTINUE MATCH"), new Color(.55f,.38f,.12f), () => _continue?.Invoke());
            Height(_continueButton.gameObject, 64);
            _difficultyLabel=Label(_panel, "", 23, 34, true);
            var difficultyRow = Row(_panel, 74);
            _difficulty[0] = Choice(difficultyRow, L("Dễ", "Easy"), () => SelectDifficulty(BotDifficulty.Easy));
            _difficulty[1] = Choice(difficultyRow, L("Thường", "Normal"), () => SelectDifficulty(BotDifficulty.Normal));
            _difficulty[2] = Choice(difficultyRow, L("Khó", "Hard"), () => SelectDifficulty(BotDifficulty.Hard));
            _difficultyHint = Label(_panel, "", 18, 42, false);
            _difficultyHint.color=PixelUi.MutedInk;

            _brainLabel=Label(_panel, "", 23, 34, true);
            var brainRow = Row(_panel, 74);
            _brain[0] = Choice(brainRow, "⚙  " + L("Luật", "Rules"), () => SelectBrain(BrainKind.Rule));
            _brain[1] = Choice(brainRow, "◆  Utility", () => SelectBrain(BrainKind.Utility));
            _brain[2] = Choice(brainRow, "✦  RL", () => SelectBrain(BrainKind.Rl));
            _brainHint = Label(_panel, "", 18, 42, false);
            _brainHint.color=PixelUi.MutedInk;

            _playButton = Ui.Button("PlayBots", _panel, "", Ui.Accent, () => _play?.Invoke());
            PixelUi.StyleButton(_playButton,true);
            Height(_playButton.gameObject, 72);
            var lower = Row(_panel, 58);
            _guideButton=Ui.Button("Guide", lower, "", Ui.Secondary, () => _guide.Show());
            _settingsButton=Ui.Button("Settings", lower, "", Ui.Secondary, () => _settings.gameObject.SetActive(true));
            _languageButton = Ui.Button("Language", _panel, "", Ui.Secondary, ToggleLanguage);
            Height(_languageButton.gameObject, 52);

            BuildSettings();
            _guide = gameObject.AddComponent<TftGuideScreen>(); _guide.Build(_root);
            ApplyLayout();
            Localization.Changed += Refresh;
            Refresh();
        }

        private void OnDestroy() => Localization.Changed -= Refresh;

        public void SetContinueAvailable(bool available) { if (_continueButton != null) _continueButton.gameObject.SetActive(available); }

        public void SetVisible(bool visible) { if (_root != null) _root.gameObject.SetActive(visible); }

        private void BuildSettings()
        {
            _settings = Ui.Rect("TftSettings", _root);
            _settings.Stretch();
            Ui.Image("Scrim", _settings, new Color(0, 0, 0, .72f)).rectTransform.Stretch();
            _settingsPanel = PixelUi.FramedPanel("SettingsPanel", _settings).rectTransform;
            var layout = _settingsPanel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(42, 42, 34, 34); layout.spacing = 14;
            layout.childControlHeight = true; layout.childForceExpandHeight = false;
            _settingsTitle=Label(_settingsPanel, "", 34, 62, true);
            _settingsTitle.color=PixelUi.GoldBright;_settingsTitle.alignment=TextAnchor.MiddleCenter;PixelUi.PixelShadow(_settingsTitle);
            _avatarButton = Ui.Button("Avatar", _settingsPanel, "", Ui.Secondary, CycleAvatar); Height(_avatarButton.gameObject, 58);
            _volumeLabel=Label(_settingsPanel, "", 22, 34, true);
            var sliderGo = Ui.Rect("Volume", _settingsPanel).gameObject; Height(sliderGo, 44);
            var slider = sliderGo.AddComponent<Slider>();
            var baseImage = Ui.Surface("Track", sliderGo.transform, new Color(.1f, .15f, .16f)); baseImage.rectTransform.Stretch();
            var fill = Ui.Surface("Fill", baseImage.transform, Ui.Accent); fill.rectTransform.Stretch();
            slider.fillRect = fill.rectTransform; slider.targetGraphic = fill; slider.value = AudioListener.volume;
            slider.onValueChanged.AddListener(v => { AudioListener.volume = v; PlayerPrefs.SetFloat("Game.SoundVolume", v); });
            _speedLabel=Label(_settingsPanel, "", 22, 34, true);
            var speed = Row(_settingsPanel, 58);
            Choice(speed, "×1", () => SaveSpeed(1)); Choice(speed, "×2", () => SaveSpeed(2));
            _timerLabel=Label(_settingsPanel, "", 22, 34, true);
            var timer = Row(_settingsPanel, 58);
            Choice(timer, "30s", () => SavePrep(30)); Choice(timer, "45s", () => SavePrep(45)); Choice(timer, "∞", () => SavePrep(-1));
            var overlay = Ui.Button("AiOverlay", _settingsPanel, "", Ui.Secondary, () => { AiOverlay = !AiOverlay; PlayerPrefs.SetInt(OverlayKey, AiOverlay ? 1 : 0); Refresh(); });
            Height(overlay.gameObject, 58);
            _settingsClose = Ui.Button("Close", _settingsPanel, "", Ui.Accent, () => _settings.gameObject.SetActive(false)); Height(_settingsClose.gameObject, 62);
            PixelUi.StyleButton(_settingsClose,true);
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
            if (_titleLabel != null) _titleLabel.text=L("ĐẤU TRƯỜNG CHIẾN THUẬT","TACTICS ARENA");
            if (_continueButton != null) _continueButton.SetLabel(L("TIẾP TỤC VÁN","CONTINUE MATCH"));
            if (_difficultyLabel != null) _difficultyLabel.text=L("Độ khó bot","Bot difficulty");
            if (_brainLabel != null) _brainLabel.text=L("AI tướng","Champion AI");
            string[] difficultyLabels={L("Dễ","Easy"),L("Thường","Normal"),L("Khó","Hard")};
            for(int i=0;i<3;i++) if(_difficulty[i]!=null)_difficulty[i].SetLabel(difficultyLabels[i]);
            if(_brain[0]!=null)_brain[0].SetLabel("⚙  "+L("Luật","Rules"));
            if(_playButton!=null)_playButton.SetLabel(L("CHƠI VỚI MÁY","PLAY VS BOTS"));
            if(_guideButton!=null)_guideButton.SetLabel(L("Cẩm nang","Guide")); if(_settingsButton!=null)_settingsButton.SetLabel(L("Cài đặt","Settings"));
            if(_languageButton!=null)_languageButton.SetLabel(Localization.Language==GameLanguage.Vietnamese?"English":"Tiếng Việt");
            if(_settingsTitle!=null)_settingsTitle.text=L("CÀI ĐẶT","SETTINGS"); if(_volumeLabel!=null)_volumeLabel.text=L("Âm lượng","Volume"); if(_speedLabel!=null)_speedLabel.text=L("Tốc độ phát lại mặc định","Default replay speed"); if(_timerLabel!=null)_timerLabel.text=L("Đồng hồ chuẩn bị","Preparation timer");
            if(_settingsClose!=null)_settingsClose.SetLabel(L("Xong","Done"));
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
            var text = Ui.Text(value, parent, value, size, PixelUi.Ink, TextAnchor.MiddleLeft); Height(text.gameObject, height); if (bold) Ui.Emphasize(text); return text;
        }
        private static void Height(GameObject go, float value) { var e = go.AddComponent<LayoutElement>(); e.preferredHeight = value; e.minHeight = value; }
        private static string L(string vi, string en) => Localization.Language == GameLanguage.Vietnamese ? vi : en;
    }
}
