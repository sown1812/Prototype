using System;
using System.Linq;
using Game.Data;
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
        private RectTransform _settings, _panel, _settingsPanel, _showcase, _stage;
        private TftDatabase _database;

        /// <summary>Tướng bày ở cột phải trang chủ – trải đủ 5 bậc giá để thấy dải màu viền.</summary>
        private static readonly string[] ShowcaseIds = { "shield_knight", "elf_ranger", "vampire", "lich", "elder_dragon" };
        private const float ShowcaseCell = 132f;
        private static readonly Color RibbonRed = new Color(.62f, .16f, .21f, 1f);      // dải đỏ tiêu đề
        private static readonly Color ContinueTint = new Color(.55f, .38f, .12f);       // nút "Tiếp tục ván" (nâu vàng, khác nút Chơi)
        private static readonly Color SliderTrack = new Color(.1f, .15f, .16f);

        /// <summary>
        /// Tâm mặt trên 5 bệ lục giác vẽ sẵn trong <c>board/menu_bg</c> (đo trên ảnh 1920×1080, gốc
        /// trái-dưới, đã chuẩn hoá) – tướng nổi bật đứng lên đó. Thứ tự trái → phải như ShowcaseIds.
        /// </summary>
        private static readonly Vector2[] Pedestals =
        {
            new Vector2(.583f, .076f), new Vector2(.666f, .039f), new Vector2(.750f, .085f),
            new Vector2(.854f, .048f), new Vector2(.937f, .094f),
        };
        private const float PedestalChampion = 150f;
        private TftGuideScreen _guide;
        private Text _difficultyHint;
        private Text _brainHint;
        private readonly Button[] _difficulty = new Button[3];
        private readonly Button[] _brain = new Button[3];
        private readonly Button[] _speedChoice = new Button[2];
        private readonly Button[] _timerChoice = new Button[3];
        private Button _resetButton;
        private Text _audioGroup, _matchGroup, _displayGroup, _accountGroup, _avatarLabel, _overlayLabel;
        private readonly Button[] _avatarCells = new Button[8];
        private readonly Image[] _avatarFaces = new Image[8];
        private Button _overlayButton;
        private Slider _volumeSlider;
        private Action _play;
        private Action _continue;
        private Button _continueButton;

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
            BuildBackdrop();
            BuildShowcase();

            _panel = PixelUi.FramedPanel("MenuPanel", _root).rectTransform;
            var layout = _panel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(36, 36, 28, 28); layout.spacing = 12;
            layout.childControlHeight = true; layout.childForceExpandHeight = false;

            // Ruy-băng đỏ thẫm sau tên game, hai đuôi thò ra vùng đệm của khung: tên game thành một biển hiệu thay vì
            // dòng chữ trần trên nền xanh. Không tham gia layout (ignoreLayout) và nằm dưới chữ (tạo trước).
            var ribbon = PixelUi.SkinPanel(Ui.Image("Ribbon", _panel, Color.white), TftArt.Ui("ui_banner"), Color.clear);
            if (ribbon.sprite != null)
            {
                ribbon.color = RibbonRed; ribbon.raycastTarget = false;
                ribbon.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                ribbon.rectTransform.anchorMin = new Vector2(0, 1); ribbon.rectTransform.anchorMax = new Vector2(1, 1);
                ribbon.rectTransform.pivot = new Vector2(.5f, 1);
                ribbon.rectTransform.sizeDelta = new Vector2(-16, 80); ribbon.rectTransform.anchoredPosition = new Vector2(0, -22);
            }
            else Destroy(ribbon.gameObject);
            _titleLabel=Label(_panel, PixelUi.TextRole.ScreenTitle, 70);
            _titleLabel.color=PixelUi.GoldBright;_titleLabel.alignment=TextAnchor.MiddleCenter;PixelUi.PixelShadow(_titleLabel);
            _continueButton = Ui.Button("ContinueOffline", _panel, L("TIẾP TỤC VÁN", "CONTINUE MATCH"), ContinueTint, () => _continue?.Invoke());
            Height(_continueButton.gameObject, 64);
            _difficultyLabel=Label(_panel, PixelUi.TextRole.BlockTitle, 34);
            var difficultyRow = Row(_panel, 74);
            _difficulty[0] = Choice(difficultyRow, L("Dễ", "Easy"), () => SelectDifficulty(BotDifficulty.Easy));
            _difficulty[1] = Choice(difficultyRow, L("Thường", "Normal"), () => SelectDifficulty(BotDifficulty.Normal));
            _difficulty[2] = Choice(difficultyRow, L("Khó", "Hard"), () => SelectDifficulty(BotDifficulty.Hard));
            _difficultyHint = Label(_panel, PixelUi.TextRole.Body, 42);
            // MutedInk (#9aa9bd) gần như chìm trên nền vàng của khung menu – đổi sang chữ sáng có viền
            // để đọc được dù khung là vàng (menu) hay xanh đậm (các panel khác).
            _difficultyHint.color=PixelUi.Ink; Ui.Stroke(_difficultyHint);
            _difficultyHint.resizeTextForBestFit=true; _difficultyHint.resizeTextMinSize=PixelUi.MinFontSize; _difficultyHint.resizeTextMaxSize=PixelUi.Size(PixelUi.TextRole.Body);

            _brainLabel=Label(_panel, PixelUi.TextRole.BlockTitle, 34);
            var brainRow = Row(_panel, 74);
            // Icon thật ui/ai_*.png thay cho ký tự ⚙ ◆ ✦ (font không có glyph, máy khác hiện ô trống).
            _brain[0] = WithIcon(Choice(brainRow, L("Luật", "Rules"), () => SelectBrain(BrainKind.Rule)), "ai_rule");
            _brain[1] = WithIcon(Choice(brainRow, "Utility", () => SelectBrain(BrainKind.Utility)), "ai_utility");
            _brain[2] = WithIcon(Choice(brainRow, "RL", () => SelectBrain(BrainKind.Rl)), "ai_rl");
            _brainHint = Label(_panel, PixelUi.TextRole.Body, 42);
            // MutedInk (#9aa9bd) gần như chìm trên nền vàng của khung menu – đổi sang chữ sáng có viền
            // để đọc được dù khung là vàng (menu) hay xanh đậm (các panel khác).
            _brainHint.color=PixelUi.Ink; Ui.Stroke(_brainHint);
            _brainHint.resizeTextForBestFit=true; _brainHint.resizeTextMinSize=PixelUi.MinFontSize; _brainHint.resizeTextMaxSize=PixelUi.Size(PixelUi.TextRole.Body);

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

        /// <summary>
        /// Cột phải của trang chủ (U1): hàng tướng nổi bật lấp khoảng trống ~56% màn hình mà bản
        /// trước để đen. Dùng art thật khi có, rơi về <see cref="TftPlaceholderArt"/> khi chưa có –
        /// nên gọi được cả trong test không gắn <see cref="TftDatabase"/>.
        /// </summary>
        /// <summary>
        /// Nền trang chủ = <c>board/menu_bg</c> phủ kín màn (cắt mép, giữ tỉ lệ). Ảnh đặt trong một
        /// "sân khấu" giữ đúng tỉ lệ ảnh nên mọi thứ neo theo toạ độ ảnh (bệ tướng) khớp ở mọi kích thước.
        /// Chưa có ảnh thì rơi về cảnh ghép từ TftScenery như cũ.
        /// </summary>
        private void BuildBackdrop()
        {
            Sprite art = TftArt.Ui("menu_bg");
            if (art == null) { TftScenery.BuildMenu(_root); return; }
            var bleed = Ui.Rect("MenuBackdrop", _root);
            bleed.Stretch();
            FullBleed.Apply(bleed);
            var mask = bleed.gameObject.AddComponent<RectMask2D>(); // sân khấu tràn mép thì cắt, không lấn ra ngoài canvas
            mask.enabled = true;
            _stage = Ui.Rect("Stage", bleed);
            var fit = _stage.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = art.rect.width / art.rect.height;
            // Màn rộng hơn 16:9 (2400×1080) phải cắt bớt chiều cao: cắt phần trời phía trên, giữ đáy ảnh –
            // năm bệ tướng nằm sát mép dưới. Với neo giãn, pivot quyết định phần dư dồn về phía nào.
            // Màn hẹp hơn 16:9 (4:3 máy tính bảng) cắt bề ngang: giữ mép PHẢI (bệ tướng, lâu đài), cắt bên trái vốn bị
            // khung menu che – pivot x = 1. Màn rộng thì phần dư theo chiều cao, pivot x không ảnh hưởng.
            _stage.pivot = new Vector2(1f, 0f);
            var image = Ui.Image("Art", _stage, Color.white, art);
            image.preserveAspect = false;
            image.raycastTarget = false;
            image.rectTransform.Stretch();
        }

        private void BuildShowcase()
        {
            if (_stage != null) { BuildPedestalShowcase(); return; }
            _showcase = Ui.Rect("Showcase", _root);
            var strip = Ui.Rect("ShowcaseRow", _showcase);
            strip.Stretch();
            var row = strip.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.spacing = 18;
            row.childAlignment = TextAnchor.MiddleCenter;
            row.childControlWidth = false; row.childControlHeight = false;
            row.childForceExpandWidth = false; row.childForceExpandHeight = false;

            for (int i = 0; i < ShowcaseIds.Length; i++)
            {
                var def = TftCatalog.Default.FindChampion(ShowcaseIds[i]);
                if (def == null) continue;
                var cell = Ui.Rect("Champ" + i, strip);
                cell.sizeDelta = new Vector2(ShowcaseCell, ShowcaseCell + 34);

                var art = Ui.Image("Art", cell, Color.white,
                    TftPlaceholderArt.ChampionSprite(def.Id, _database != null ? _database.ChampionSprite(def.Id) : null));
                art.rectTransform.anchorMin = new Vector2(.5f, 1f);
                art.rectTransform.anchorMax = new Vector2(.5f, 1f);
                art.rectTransform.pivot = new Vector2(.5f, 1f);
                art.rectTransform.anchoredPosition = Vector2.zero;
                art.rectTransform.sizeDelta = new Vector2(ShowcaseCell, ShowcaseCell);
                art.preserveAspect = true; PixelSharp.Apply(art);
                var bob = art.gameObject.AddComponent<IdleBob>();
                bob.Height = 6f;
                bob.Phase = i * .37f; // lệch pha để hàng tướng không nhún đồng loạt

                // Viền bậc giá cho biết tướng 1–5 vàng mà không cần chữ.
                var pip = Ui.Image("CostPip", cell, PixelUi.CostColor(def.Cost), null);
                pip.rectTransform.anchorMin = new Vector2(.5f, 0f);
                pip.rectTransform.anchorMax = new Vector2(.5f, 0f);
                pip.rectTransform.pivot = new Vector2(.5f, 0f);
                pip.rectTransform.anchoredPosition = new Vector2(0, 4);
                pip.rectTransform.sizeDelta = new Vector2(ShowcaseCell * .62f, 6);
            }
        }

        /// <summary>Tướng nổi bật đứng trên 5 bệ của ảnh nền; bệ xa (cao hơn trên màn) vẽ trước.</summary>
        private void BuildPedestalShowcase()
        {
            _showcase = Ui.Rect("Showcase", _stage);
            _showcase.Stretch();
            int[] drawOrder = Enumerable.Range(0, Pedestals.Length).OrderByDescending(i => Pedestals[i].y).ToArray();
            foreach (int i in drawOrder)
            {
                if (i >= ShowcaseIds.Length) continue;
                var def = TftCatalog.Default.FindChampion(ShowcaseIds[i]);
                if (def == null) continue;
                var cell = Ui.Rect("Champ" + i, _showcase);
                cell.anchorMin = cell.anchorMax = Pedestals[i];
                cell.pivot = new Vector2(.5f, .14f); // chân tướng đặt giữa mặt bệ chứ không ở mép dưới khung
                cell.sizeDelta = new Vector2(PedestalChampion, PedestalChampion);
                cell.anchoredPosition = Vector2.zero;
                var shadow = Ui.Ellipse("Shadow", cell, PixelUi.Shade(.35f));
                shadow.rectTransform.Place(.5f, .14f, Vector2.zero, new Vector2(PedestalChampion * .55f, 16));
                var art = Ui.Image("Art", cell, Color.white,
                    TftPlaceholderArt.ChampionSprite(def.Id, _database != null ? _database.ChampionSprite(def.Id) : TftArt.Database?.ChampionSprite(def.Id)));
                art.rectTransform.Stretch();
                art.preserveAspect = true; PixelSharp.Apply(art);
                art.raycastTarget = false;
                var bob = art.gameObject.AddComponent<IdleBob>();
                bob.Height = 6f;
                bob.Phase = i * .37f;
            }
        }

        /// <summary>Gắn database để hàng tướng dùng art thật; gọi sau <see cref="Build"/>.</summary>
        public void SetDatabase(TftDatabase value)
        {
            if (_database == value) return;
            _database = value;
            if (_showcase == null) return;
            Destroy(_showcase.gameObject);
            BuildShowcase();
            if (_stage == null) _showcase.SetSiblingIndex(1); // ngay sau cảnh nền, dưới khung menu
            ApplyLayout();
        }

        public void SetContinueAvailable(bool available) { if (_continueButton != null) _continueButton.gameObject.SetActive(available); }

        public void SetVisible(bool visible) { if (_root != null) _root.gameObject.SetActive(visible); }

        /// <summary>Mở bảng Cài đặt từ bên ngoài (nút Cài đặt của màn Tạm dừng, UI_ROADMAP S11).</summary>
        public void ShowSettings()
        {
            if (_settings == null) return;
            Refresh();
            _settings.gameObject.SetActive(true);
            _settings.SetAsLastSibling();
        }

        /// <summary>
        /// Bảng Cài đặt: mỗi tuỳ chọn là một dòng "nhãn trái – điều khiển phải", gom theo nhóm. Bản cũ xếp
        /// nhãn và nút thành hai dòng riêng nên cao gần gấp đôi khung: ba nút cuối rơi ra ngoài bảng.
        /// Bấm ra nền tối cũng đóng bảng (UI_ROADMAP 2.5).
        /// </summary>
        private void BuildSettings()
        {
            // Treo ngoài _root: bảng Cài đặt còn phải mở được từ màn Tạm dừng giữa ván, lúc đó _root đã tắt
            // (UI_ROADMAP S11).
            //
            // Thang sortingOrder của overlay (sprite tướng vẽ ở 20–28, ĐÈ lên canvas Screen Space – Camera,
            // nên mọi bảng phải nằm trên board đều cần Canvas riêng + overrideSorting + GraphicRaycaster):
            //   50  bong bóng thông tin (SelectionBubble)
            //   100 Tạm dừng (TftPauseScreen)
            //   110 băng kết quả hiệp (CombatPlayer)
            //   120 bảng chi tiết giao tranh (CombatPlayer)
            //   130 Cài đặt – mở từ Tạm dừng nên phải trên tất cả những thứ trên
            //   190 TftScreenFade (LocalTftSession, chuyển cảnh) – phải che cả băng/chi tiết/Cài đặt lúc cắt cảnh
            //   200 Khởi động (TftSplashScreen)
            // Thêm overlay mới thì ghi vào thang này; trùng số sẽ do thứ tự cây quyết định, không đoán được.
            _settings = Ui.Rect("TftSettings", _root.parent);
            _settings.Stretch();
            var settingsLayer = _settings.gameObject.AddComponent<Canvas>();
            settingsLayer.overrideSorting = true; settingsLayer.sortingOrder = 130;
            _settings.gameObject.AddComponent<GraphicRaycaster>();
            var scrim = Ui.Image("Scrim", _settings, PixelUi.OverlayScrim);
            scrim.rectTransform.Stretch();
            FullBleed.Apply(scrim.rectTransform);
            var scrimClose = scrim.gameObject.AddComponent<Button>();
            scrimClose.transition = Selectable.Transition.None;
            scrimClose.onClick.AddListener(() => _settings.gameObject.SetActive(false));

            _settingsPanel = PixelUi.FramedPanel("SettingsPanel", _settings).rectTransform;
            var layout = _settingsPanel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(40, 40, 26, 30); layout.spacing = 10;
            layout.childControlHeight = true; layout.childForceExpandHeight = false;
            _settingsTitle=Label(_settingsPanel, PixelUi.TextRole.ScreenTitle, 56);
            _settingsTitle.color=PixelUi.GoldBright;_settingsTitle.alignment=TextAnchor.MiddleCenter;PixelUi.PixelShadow(_settingsTitle);

            _accountGroup = GroupHeader(_settingsPanel);
            var account = SettingRow(_settingsPanel, out _avatarLabel);
            // UI_ROADMAP S8: lưới 8 avatar thay cho nút xoay vòng. Nút cũ phải bấm tới 7 lần mới tới
            // mặt mình muốn và không cho thấy có những mặt nào.
            var grid = Ui.Rect("AvatarGrid", account); Width(grid.gameObject, 300); Height(grid.gameObject, 96);
            var cells = grid.gameObject.AddComponent<GridLayoutGroup>();
            cells.cellSize = new Vector2(68, 44); cells.spacing = new Vector2(6, 6);
            cells.constraint = GridLayoutGroup.Constraint.FixedColumnCount; cells.constraintCount = 4;
            for (int i = 0; i < Avatars.Length; i++)
            {
                string id = Avatars[i];
                var cell = Ui.Button("Avatar_" + id, grid, "", Ui.Secondary, () => SelectAvatar(id));
                var face = Ui.Image("Face", cell.transform, Color.white);
                face.rectTransform.Stretch(); face.rectTransform.offsetMin = new Vector2(6, 4); face.rectTransform.offsetMax = new Vector2(-6, -4);
                face.preserveAspect = true; face.raycastTarget = false;
                _avatarCells[i] = cell; _avatarFaces[i] = face;
            }

            _audioGroup = GroupHeader(_settingsPanel);
            var audio = SettingRow(_settingsPanel, out _volumeLabel);
            var sliderGo = Ui.Rect("Volume", audio).gameObject; Width(sliderGo, 300);
            _volumeSlider = sliderGo.AddComponent<Slider>();
            var track = Ui.Surface("Track", sliderGo.transform, SliderTrack); track.rectTransform.Stretch();
            track.rectTransform.offsetMin = new Vector2(0, 16); track.rectTransform.offsetMax = new Vector2(0, -16);
            var fillArea = Ui.Rect("FillArea", track.transform); fillArea.Stretch();
            var fill = Ui.Surface("Fill", fillArea, Ui.Accent); fill.rectTransform.Stretch();
            var handleArea = Ui.Rect("HandleArea", sliderGo.transform); handleArea.Stretch(); handleArea.offsetMin = new Vector2(12, 4); handleArea.offsetMax = new Vector2(-12, -4);
            var handle = Ui.Surface("Handle", handleArea, PixelUi.GoldBright); handle.rectTransform.sizeDelta = new Vector2(24, 0);
            _volumeSlider.fillRect = fill.rectTransform; _volumeSlider.handleRect = handle.rectTransform; _volumeSlider.targetGraphic = handle;
            _volumeSlider.value = AudioListener.volume;
            _volumeSlider.onValueChanged.AddListener(v => { AudioListener.volume = v; PlayerPrefs.SetFloat("Game.SoundVolume", v); });

            _matchGroup = GroupHeader(_settingsPanel);
            var speed = SettingRow(_settingsPanel, out _speedLabel);
            _speedChoice[0] = Choice(speed, "×1", () => SaveSpeed(1)); Width(_speedChoice[0].gameObject, 145);
            _speedChoice[1] = Choice(speed, "×2", () => SaveSpeed(2)); Width(_speedChoice[1].gameObject, 145);
            var timer = SettingRow(_settingsPanel, out _timerLabel);
            _timerChoice[0] = Choice(timer, "30s", () => SavePrep(30)); Width(_timerChoice[0].gameObject, 93);
            _timerChoice[1] = Choice(timer, "45s", () => SavePrep(45)); Width(_timerChoice[1].gameObject, 93);
            _timerChoice[2] = Choice(timer, "∞", () => SavePrep(-1)); Width(_timerChoice[2].gameObject, 94);

            _displayGroup = GroupHeader(_settingsPanel);
            var display = SettingRow(_settingsPanel, out _overlayLabel);
            _overlayButton = Ui.Button("AiOverlay", display, "", Ui.Secondary, () => { AiOverlay = !AiOverlay; PlayerPrefs.SetInt(OverlayKey, AiOverlay ? 1 : 0); Refresh(); });
            Width(_overlayButton.gameObject, 300);

            var footer = Row(_settingsPanel, 62);
            footer.GetComponent<HorizontalLayoutGroup>().spacing = 14;
            _resetButton = Ui.Button("ResetDefaults", footer, "", Ui.Secondary, RestoreDefaults);
            _settingsClose = Ui.Button("Close", footer, "", Ui.Accent, () => _settings.gameObject.SetActive(false));
            PixelUi.StyleButton(_settingsClose,true);
            _settings.gameObject.SetActive(false);
        }

        /// <summary>Một dòng cài đặt: nhãn co giãn bên trái, các điều khiển (đặt bề rộng riêng) bên phải.</summary>
        private static RectTransform SettingRow(Transform parent, out Text label)
        {
            var row = Ui.Rect("Setting", parent); Height(row.gameObject, 58);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 10; layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = true; layout.childForceExpandWidth = false;
            layout.childControlHeight = true; layout.childForceExpandHeight = true;
            label = Ui.Text("Label", row, "", PixelUi.Size(PixelUi.TextRole.Body), PixelUi.Ink, TextAnchor.MiddleLeft);
            Ui.Emphasize(label);
            var flex = label.gameObject.AddComponent<LayoutElement>(); flex.flexibleWidth = 1; flex.minWidth = 160;
            return row;
        }

        private static void Width(GameObject go, float value)
        {
            var e = go.GetComponent<LayoutElement>();
            if (e == null) e = go.AddComponent<LayoutElement>();
            e.preferredWidth = value; e.minWidth = value; e.flexibleWidth = 0;
        }

        private void ApplyLayout()
        {
            bool compact = ScreenLayout.Compact || ScreenLayout.Portrait;
            _panel.anchorMin = compact ? new Vector2(.025f,.035f) : new Vector2(.04f,.06f); _panel.anchorMax = compact ? new Vector2(.58f,.965f) : new Vector2(.44f,.94f); _panel.offsetMin = _panel.offsetMax = Vector2.zero;
            if (_showcase != null && _stage == null)
            {
                // Desktop: cột phải cạnh khung menu. Compact/portrait: dải ngang thấp dưới đáy,
                // vì bề ngang còn lại quá hẹp để xếp tướng cạnh khung.
                _showcase.anchorMin = compact ? new Vector2(.60f,.04f) : new Vector2(.47f,.30f);
                _showcase.anchorMax = compact ? new Vector2(.975f,.30f) : new Vector2(.96f,.70f);
                _showcase.offsetMin = _showcase.offsetMax = Vector2.zero;
            }
            _settingsPanel.anchorMin = compact ? new Vector2(.14f,.03f) : new Vector2(.29f,.06f); _settingsPanel.anchorMax = compact ? new Vector2(.86f,.97f) : new Vector2(.71f,.94f); _settingsPanel.offsetMin = _settingsPanel.offsetMax = Vector2.zero;
        }

        private void SelectDifficulty(BotDifficulty value) { Difficulty = value; PlayerPrefs.SetInt(DifficultyKey, (int)value); Refresh(); }
        private void SelectBrain(BrainKind value) { Brain = value; PlayerPrefs.SetInt(BrainKey, (int)value); Refresh(); }
        private void SavePrep(int value) { PrepSeconds = value; PlayerPrefs.SetInt(PrepKey, value); Refresh(); }
        private void SaveSpeed(float value) { ReplaySpeed = value; PlayerPrefs.SetFloat(SpeedKey, value); Refresh(); }
        private void ToggleLanguage() { Localization.SetLanguage(Localization.Language == GameLanguage.Vietnamese ? GameLanguage.English : GameLanguage.Vietnamese); Refresh(); }
        private void SelectAvatar(string id)
        {
            PlayerAvatar = id; PlayerPrefs.SetString(AvatarKey, PlayerAvatar); Refresh();
        }

        private void Refresh()
        {
            // Tên chốt 2026-11-03, KHÔNG dịch theo ngôn ngữ: tên riêng, dùng chung VI/EN trên Play.
            // Tên cũ "ĐẤU TRƯỜNG CHIẾN THUẬT" là tên tiếng Việt chính thức của Teamfight Tactics (Riot)
            // nên vi phạm chính sách Impersonation của Play – xem Docs/store/listing-vi.md.
            if (_titleLabel != null) _titleLabel.text=GameTitle.Display;
            if (_continueButton != null) _continueButton.SetLabel(L("TIẾP TỤC VÁN","CONTINUE MATCH"));
            if (_difficultyLabel != null) _difficultyLabel.text=L("Độ khó bot","Bot difficulty");
            if (_brainLabel != null) _brainLabel.text=L("AI tướng","Champion AI");
            string[] difficultyLabels={L("Dễ","Easy"),L("Thường","Normal"),L("Khó","Hard")};
            for(int i=0;i<3;i++) if(_difficulty[i]!=null)_difficulty[i].SetLabel(difficultyLabels[i]);
            if(_brain[0]!=null)_brain[0].SetLabel(L("Luật","Rules"));
            if(_playButton!=null)_playButton.SetLabel(L("CHƠI VỚI MÁY","PLAY VS BOTS"));
            if(_guideButton!=null)_guideButton.SetLabel(L("Cẩm nang","Guide")); if(_settingsButton!=null)_settingsButton.SetLabel(L("Cài đặt","Settings"));
            if(_languageButton!=null)_languageButton.SetLabel(Localization.Language==GameLanguage.Vietnamese?"English":"Tiếng Việt");
            if(_settingsTitle!=null)_settingsTitle.text=L("CÀI ĐẶT","SETTINGS"); if(_volumeLabel!=null)_volumeLabel.text=L("Âm lượng","Volume"); if(_speedLabel!=null)_speedLabel.text=L("Tốc độ phát lại","Replay speed"); if(_timerLabel!=null)_timerLabel.text=L("Đồng hồ chuẩn bị","Preparation timer");
            if(_settingsClose!=null)_settingsClose.SetLabel(L("Xong","Done"));
            for (int i = 0; i < 3; i++) { Ui.Focus(_difficulty[i].targetGraphic, (int)Difficulty == i); Ui.Focus(_brain[i].targetGraphic, (int)Brain == i); }
            if (_difficultyHint != null) _difficultyHint.text = Difficulty == BotDifficulty.Easy ? L("Chơi thư giãn, bot ít tối ưu.", "Relaxed bots with fewer optimizations.") : Difficulty == BotDifficulty.Hard ? L("Bot quản lý vàng và đội hình quyết liệt.", "Bots optimize economy and positioning.") : L("Trải nghiệm cân bằng cho ván đầu.", "A balanced first-match experience.");
            if (_brainHint != null) _brainHint.text = Brain == BrainKind.Rule ? L("L0 – luật cố định", "L0 – fixed rules") : Brain == BrainKind.Utility ? L("L1 – chấm điểm theo vai trò", "L1 – role-based scoring") : L("L2 – học tăng cường", "L2 – reinforcement learning");
            if (_settings != null)
            {
                if (_accountGroup != null) _accountGroup.text = L("TÀI KHOẢN", "ACCOUNT");
                if (_audioGroup != null) _audioGroup.text = L("ÂM THANH", "AUDIO");
                if (_matchGroup != null) _matchGroup.text = L("TRẬN ĐẤU", "MATCH");
                if (_displayGroup != null) _displayGroup.text = L("HIỂN THỊ", "DISPLAY");
                if (_resetButton != null) _resetButton.SetLabel(L("Khôi phục mặc định", "Restore defaults"));
                // Trước đây hai nhóm này không hiện lựa chọn đang bật, người chơi không biết mình đang ở ×1 hay ×2.
                for (int i = 0; i < _speedChoice.Length; i++)
                    if (_speedChoice[i] != null) Ui.Focus(_speedChoice[i].targetGraphic, Mathf.Approximately(ReplaySpeed, i + 1));
                int timerIndex = PrepSeconds == 30 ? 0 : PrepSeconds == 45 ? 1 : 2;
                for (int i = 0; i < _timerChoice.Length; i++)
                    if (_timerChoice[i] != null) Ui.Focus(_timerChoice[i].targetGraphic, i == timerIndex);
                if (_avatarLabel != null) _avatarLabel.text = L("Ảnh đại diện", "Avatar");
                for (int i = 0; i < Avatars.Length; i++)
                {
                    if (_avatarFaces[i] != null)
                    {
                        _avatarFaces[i].sprite = TftArt.Ui("avatar_" + Avatars[i]);
                        _avatarFaces[i].enabled = _avatarFaces[i].sprite != null;
                    }
                    if (_avatarCells[i] != null) Ui.Focus(_avatarCells[i].targetGraphic, Avatars[i] == PlayerAvatar);
                }
                if (_overlayLabel != null) _overlayLabel.text = L("Lớp phủ AI khi giao tranh", "AI overlay in combat");
                if (_overlayButton != null) { _overlayButton.SetLabel(AiOverlay ? L("Bật", "On") : L("Tắt", "Off")); Ui.Focus(_overlayButton.targetGraphic, AiOverlay); }
            }
        }

        /// <summary>Tiêu đề nhóm trong bảng Cài đặt – chia danh sách phẳng thành từng khối đọc được.</summary>
        private static Text GroupHeader(Transform parent)
        {
            // Cỡ Body đậm + vạch vàng mảnh dưới chân: chữ Caption 18 px cũ lép vế cạnh các nút 56 px và không
            // tách được khối.
            var text = Label(parent, PixelUi.TextRole.Body, 40);
            text.color = PixelUi.GoldBright; Ui.Emphasize(text);
            text.alignment = TextAnchor.LowerLeft;
            var rule = PixelUi.Divider("Rule", text.transform);
            rule.rectTransform.anchorMin = Vector2.zero; rule.rectTransform.anchorMax = new Vector2(1, 0);
            rule.rectTransform.offsetMin = new Vector2(0, -4); rule.rectTransform.offsetMax = new Vector2(0, -2);
            return text;
        }

        /// <summary>Trả mọi tuỳ chọn về mặc định (không đụng ngôn ngữ – đó là lựa chọn riêng).</summary>
        private void RestoreDefaults()
        {
            Difficulty = BotDifficulty.Normal; PlayerPrefs.SetInt(DifficultyKey, (int)Difficulty);
            Brain = BrainKind.Rule; PlayerPrefs.SetInt(BrainKey, (int)Brain);
            SavePrep(-1);
            SaveSpeed(1);
            AiOverlay = false; PlayerPrefs.SetInt(OverlayKey, 0);
            PlayerAvatar = "knight"; PlayerPrefs.SetString(AvatarKey, PlayerAvatar);
            AudioListener.volume = 1f; PlayerPrefs.SetFloat("Game.SoundVolume", 1f);
            if (_volumeSlider != null) _volumeSlider.SetValueWithoutNotify(1f);
            Refresh();
        }

        private static RectTransform Row(Transform parent, float height)
        {
            var row = Ui.Rect("Row", parent); Height(row.gameObject, height);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>(); layout.spacing = 10; layout.childControlWidth = true; layout.childForceExpandWidth = true;
            return row;
        }
        private static Button WithIcon(Button button, string sprite)
        {
            Sprite art = TftArt.Ui(sprite);
            if (art == null) return button;
            var icon = PixelUi.Icon("Icon", button.transform, art);
            icon.rectTransform.Place(0f, .5f, new Vector2(14, 0), new Vector2(40, 40));
            ((RectTransform)button.transform.Find("Label")).offsetMin = new Vector2(58, 8);
            return button;
        }

        private static Button Choice(Transform parent, string text, Action action) { var b = Ui.Button(text, parent, text, Ui.Secondary, action); return b; }
        /// <summary>U0: cỡ chữ đến từ vai trò (PixelUi.Size) nên tự co ở màn compact, không còn số cứng.</summary>
        private static Text Label(Transform parent, PixelUi.TextRole role, float height)
        {
            var text = PixelUi.Label("", parent, "", role, PixelUi.Ink, TextAnchor.MiddleLeft);
            text.name = role.ToString(); Height(text.gameObject, height); return text;
        }
        private static void Height(GameObject go, float value) { var e = go.AddComponent<LayoutElement>(); e.preferredHeight = value; e.minHeight = value; }
        private static string L(string vi, string en) => Localization.Language == GameLanguage.Vietnamese ? vi : en;
    }
}
