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
        private TftWidgets.SegmentedControl _difficulty, _brain, _speed, _timer;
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
        // Trang chủ kiểu game gốc (xem BuildTopBar/BuildSetupCard/BuildEmblem/BuildStartArea/BuildAvatarPlate).
        private RectTransform _topBar, _cluster, _emblem, _startArea;
        private Image _emblemIcon, _emblemHalo, _emblemRays, _avatarPlate, _plateFace;
        private Text _setupTitle, _emblemTier, _emblemBest, _emblemRecord, _modeLine, _plateName, _plateHint;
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
            // Đom đóm trôi trên cảnh + quầng tối dần ở mép màn: dìm nền cho các khối UI nổi lên (game gốc cũng làm vậy).
            TftFireflies.Create(_stage != null ? _stage : _root, 22, new Color(1f, .93f, .55f));
            var vignette = Ui.Image("Vignette", _root, PixelUi.Shade(.62f), TftEffects.Vignette);
            vignette.type = Image.Type.Simple; vignette.preserveAspect = false; vignette.raycastTarget = false;
            vignette.rectTransform.Stretch(); FullBleed.Apply(vignette.rectTransform);

            BuildTopBar();
            BuildSetupCard();
            BuildEmblem();
            BuildStartArea();
            BuildAvatarPlate();

            BuildSettings();
            _guide = gameObject.AddComponent<TftGuideScreen>(); _guide.Build(_root);
            ApplyLayout();
            Localization.Changed += Refresh;
            Refresh();
        }

        // ---------------- trang chủ kiểu game gốc: thanh trên · thẻ thiết lập · huy hiệu giữa · nút BẮT ĐẦU góc phải ----------------

        /// <summary>Thanh trên: biển tên game bên trái (chỗ "‹ RANKED" của game gốc), cụm nút Cẩm nang / Cài đặt / Ngôn ngữ bên phải.</summary>
        private void BuildTopBar()
        {
            _topBar = Ui.Rect("TopBar", _root);
            _topBar.anchorMin = new Vector2(0, 1); _topBar.anchorMax = new Vector2(1, 1); _topBar.pivot = new Vector2(.5f, 1);
            _topBar.sizeDelta = new Vector2(-56, 92); _topBar.anchoredPosition = new Vector2(0, -22);

            // Ruy-băng đỏ thẫm + vương miện + tên game: biển hiệu thay cho dòng chữ trần trên nền cảnh.
            var plate = Ui.Rect("TitlePlate", _topBar);
            plate.anchorMin = new Vector2(0, .5f); plate.anchorMax = new Vector2(0, .5f); plate.pivot = new Vector2(0, .5f);
            plate.sizeDelta = new Vector2(640, 84); plate.anchoredPosition = Vector2.zero;
            var ribbon = PixelUi.SkinPanel(Ui.Image("Ribbon", plate, Color.white), TftArt.Ui("ui_banner"), PixelUi.Shade(.55f));
            ribbon.raycastTarget = false; ribbon.rectTransform.Stretch();
            if (ribbon.sprite != null) ribbon.color = RibbonRed;
            var crown = PixelUi.Icon("Crown", plate, TftArt.Ui("icon_crown"));
            crown.rectTransform.Place(0f, .5f, new Vector2(54, 3), new Vector2(56, 56));
            _titleLabel = PixelUi.Label("Title", plate, "", PixelUi.TextRole.ScreenTitle, PixelUi.GoldBright);
            _titleLabel.rectTransform.Stretch(); _titleLabel.rectTransform.offsetMin = new Vector2(96, 4); _titleLabel.rectTransform.offsetMax = new Vector2(-38, -6);
            _titleLabel.resizeTextForBestFit = true; _titleLabel.resizeTextMinSize = PixelUi.MinFontSize; _titleLabel.resizeTextMaxSize = PixelUi.Size(PixelUi.TextRole.ScreenTitle);
            _titleLabel.alignment = TextAnchor.MiddleCenter;

            _cluster = Ui.Rect("Cluster", _topBar);
            _cluster.anchorMin = new Vector2(1, .5f); _cluster.anchorMax = new Vector2(1, .5f); _cluster.pivot = new Vector2(1, .5f);
            _cluster.sizeDelta = new Vector2(3 * 214 + 2 * 10, 64); _cluster.anchoredPosition = Vector2.zero;
            var row = _cluster.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.spacing = 10; row.childAlignment = TextAnchor.MiddleRight;
            row.childControlWidth = row.childControlHeight = true; row.childForceExpandWidth = row.childForceExpandHeight = true;
            _guideButton = TopButton("Guide", null, () => _guide.Show());
            _settingsButton = TopButton("Settings", "icon_settings", () => _settings.gameObject.SetActive(true));
            _languageButton = TopButton("Language", "icon_language", ToggleLanguage);
        }

        private Button TopButton(string name, string icon, Action onClick)
        {
            var button = Ui.Button(name, _cluster, "", Ui.Secondary, onClick);
            PixelUi.StyleButton(button);
            var element = button.gameObject.AddComponent<LayoutElement>(); element.preferredWidth = 214; element.minWidth = 214; element.preferredHeight = 64;
            if (icon != null) WithIcon(button, icon);
            return button;
        }

        /// <summary>Thẻ thiết lập ván (độ khó bot, AI tướng): gọn hơn bảng cũ vì tên game, nút Chơi và nút phụ đã chuyển chỗ.</summary>
        private void BuildSetupCard()
        {
            _panel = PixelUi.FramedPanel("MenuPanel", _root).rectTransform;
            var layout = _panel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(30, 30, 24, 26); layout.spacing = 6;
            layout.childControlHeight = true; layout.childForceExpandHeight = false;

            _setupTitle = Label(_panel, PixelUi.TextRole.BlockTitle, 42);
            _setupTitle.color = PixelUi.GoldBright; _setupTitle.alignment = TextAnchor.MiddleLeft;
            var rule = PixelUi.Divider("Rule", _setupTitle.transform);
            rule.rectTransform.anchorMin = Vector2.zero; rule.rectTransform.anchorMax = new Vector2(1, 0);
            rule.rectTransform.offsetMin = new Vector2(0, -4); rule.rectTransform.offsetMax = new Vector2(0, -2);

            _difficultyLabel = Label(_panel, PixelUi.TextRole.Body, 34);
            _difficulty = TftWidgets.CreateSegmented(_panel, new[] { L("Dễ", "Easy"), L("Thường", "Normal"), L("Khó", "Hard") }, v => SelectDifficulty((BotDifficulty)v), 62); // thứ tự khớp enum Easy/Normal/Hard
            _difficultyHint = Label(_panel, PixelUi.TextRole.Caption, 36);
            // MutedInk (#9aa9bd) gần như chìm trên nền khung – dùng chữ sáng có viền cho dòng chú thích.
            _difficultyHint.color = PixelUi.Ink; Ui.Stroke(_difficultyHint);
            _difficultyHint.resizeTextForBestFit = true; _difficultyHint.resizeTextMinSize = PixelUi.MinFontSize; _difficultyHint.resizeTextMaxSize = PixelUi.Size(PixelUi.TextRole.Caption);

            _brainLabel = Label(_panel, PixelUi.TextRole.Body, 34);
            // Icon thật ui/ai_*.png thay cho ký tự ⚙ ◆ ✦ (font không có glyph, máy khác hiện ô trống).
            _brain = TftWidgets.CreateSegmented(_panel, new[] { L("Luật", "Rules"), "Utility", "RL" }, v => SelectBrain((BrainKind)v), 62); // thứ tự khớp enum Rule/Utility/Rl
            WithIcon(_brain.Buttons[0], "ai_rule"); WithIcon(_brain.Buttons[1], "ai_utility"); WithIcon(_brain.Buttons[2], "ai_rl");
            _brainHint = Label(_panel, PixelUi.TextRole.Caption, 36);
            _brainHint.color = PixelUi.Ink; Ui.Stroke(_brainHint);
            _brainHint.resizeTextForBestFit = true; _brainHint.resizeTextMinSize = PixelUi.MinFontSize; _brainHint.resizeTextMaxSize = PixelUi.Size(PixelUi.TextRole.Caption);
        }

        /// <summary>
        /// Huy hiệu ở giữa (chỗ huy hiệu hạng "Emerald IV" của game gốc): vương miện sáng trên quầng + tia quay, kèm
        /// cấp danh hiệu theo hạng tốt nhất và số ván/thắng/top 4 (<see cref="TftProfileStats"/>).
        /// </summary>
        private void BuildEmblem()
        {
            _emblem = Ui.Rect("Emblem", _root);
            _emblem.sizeDelta = new Vector2(540, 660);
            _emblemRays = Ui.Image("Rays", _emblem, Color.white, TftEffects.Rays);
            _emblemRays.type = Image.Type.Simple; _emblemRays.preserveAspect = false; _emblemRays.raycastTarget = false;
            _emblemRays.rectTransform.Place(.5f, .5f, new Vector2(0, 150), new Vector2(980, 980));
            _emblemRays.gameObject.AddComponent<TftSpin>().DegreesPerSecond = 5f;
            _emblemHalo = Ui.Ellipse("Halo", _emblem, Color.white);
            _emblemHalo.rectTransform.Place(.5f, .5f, new Vector2(0, 150), new Vector2(520, 520));
            var halo = _emblemHalo.gameObject.AddComponent<TftPulse>(); halo.MinAlpha = .55f; halo.MaxAlpha = 1f; halo.Speed = 1.4f;

            var holder = Ui.Rect("IconHolder", _emblem);
            holder.Place(.5f, .5f, new Vector2(0, 150), new Vector2(280, 280));
            var shadow = Ui.Ellipse("Shadow", holder, PixelUi.Shade(.5f));
            shadow.rectTransform.Place(.5f, 0f, new Vector2(0, -10), new Vector2(210, 28));
            _emblemIcon = PixelSharp.Apply(Ui.Image("Icon", holder, Color.white, TftArt.Ui("icon_crown")));
            _emblemIcon.preserveAspect = true; _emblemIcon.raycastTarget = false; _emblemIcon.rectTransform.Stretch();
            var bob = _emblemIcon.gameObject.AddComponent<IdleBob>(); bob.Height = 8f;

            _emblemTier = Ui.Text("Tier", _emblem, "", 46, Color.white);
            _emblemTier.rectTransform.Place(.5f, .5f, new Vector2(0, -52), new Vector2(520, 60));
            Ui.Emphasize(_emblemTier); Ui.Stroke(_emblemTier);
            _emblemBest = PixelUi.Label("Best", _emblem, "", PixelUi.TextRole.Body, PixelUi.Ink);
            _emblemBest.rectTransform.Place(.5f, .5f, new Vector2(0, -104), new Vector2(520, 36));
            _emblemRecord = PixelUi.Label("Record", _emblem, "", PixelUi.TextRole.Caption, PixelUi.MutedInk);
            _emblemRecord.rectTransform.Place(.5f, .5f, new Vector2(0, -144), new Vector2(520, 32));
            _emblemRecord.color = PixelUi.Ink; Ui.Stroke(_emblemRecord);
        }

        /// <summary>Nút BẮT ĐẦU lớn viền vàng ở góc phải dưới (như nút START của game gốc), kèm "Tiếp tục ván" phía trên và dòng tóm tắt thiết lập.</summary>
        private void BuildStartArea()
        {
            _startArea = Ui.Rect("StartArea", _root);
            var column = _startArea.gameObject.AddComponent<VerticalLayoutGroup>();
            column.spacing = 8; column.childAlignment = TextAnchor.LowerCenter;
            column.childControlWidth = column.childControlHeight = true; column.childForceExpandWidth = true; column.childForceExpandHeight = false;

            // Quầng vàng thở sau nút (không tham gia layout, vẽ dưới nút vì tạo trước).
            var glow = Ui.Ellipse("StartGlow", _startArea, new Color(1f, .82f, .3f, .35f));
            glow.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            glow.rectTransform.anchorMin = new Vector2(0, 0); glow.rectTransform.anchorMax = new Vector2(1, 0);
            glow.rectTransform.pivot = new Vector2(.5f, 0); glow.rectTransform.sizeDelta = new Vector2(80, 190); glow.rectTransform.anchoredPosition = new Vector2(0, -26);
            var pulse = glow.gameObject.AddComponent<TftPulse>(); pulse.MinAlpha = .35f; pulse.MaxAlpha = 1f; pulse.Speed = 2.2f;

            _continueButton = Ui.Button("ContinueOffline", _startArea, L("TIẾP TỤC VÁN", "CONTINUE MATCH"), ContinueTint, () => _continue?.Invoke());
            Height(_continueButton.gameObject, 58);

            _playButton = Ui.Button("PlayBots", _startArea, "", Ui.Accent, () => _play?.Invoke());
            PixelUi.StyleButton(_playButton, true);
            Height(_playButton.gameObject, 104);
            var playLabel = _playButton.GetComponentInChildren<Text>();
            playLabel.resizeTextMaxSize = 46; // chữ BẮT ĐẦU to hơn nút thường (nút thường tối đa 26)
            WithIcon(_playButton, "icon_pvp", 56f);
            _modeLine = Label(_startArea, PixelUi.TextRole.Caption, 32);
            _modeLine.alignment = TextAnchor.MiddleCenter; _modeLine.color = PixelUi.Ink; Ui.Stroke(_modeLine);
        }

        /// <summary>Bảng tên người chơi ở góc trái dưới: avatar đang chọn + gợi ý bấm để đổi (mở Cài đặt).</summary>
        private void BuildAvatarPlate()
        {
            _avatarPlate = PixelUi.PanelLite("AvatarPlate", _root);
            var button = _avatarPlate.gameObject.AddComponent<Button>();
            button.targetGraphic = _avatarPlate; button.onClick.AddListener(() => ShowSettings());
            // KHÔNG PixelUi.StyleButton: nó tô NavyRaised lên Image, mà ui_panel_lite là sprite đục nên bị nhân gần đen.
            // Giữ màu sprite, chỉ sáng lên khi trỏ và tối đi khi nhấn.
            var colors = button.colors;
            colors.normalColor = Color.white; colors.highlightedColor = new Color(1.18f, 1.18f, 1.18f); colors.pressedColor = new Color(.72f, .76f, .82f);
            colors.selectedColor = Color.white; colors.fadeDuration = .04f; button.colors = colors;
            _plateFace = PixelSharp.Apply(Ui.Image("Face", _avatarPlate.transform, Color.white));
            _plateFace.preserveAspect = true; _plateFace.raycastTarget = false;
            _plateFace.rectTransform.anchorMin = new Vector2(0, .1f); _plateFace.rectTransform.anchorMax = new Vector2(0, .9f);
            _plateFace.rectTransform.pivot = new Vector2(0, .5f); _plateFace.rectTransform.sizeDelta = new Vector2(84, 0); _plateFace.rectTransform.anchoredPosition = new Vector2(14, 0);
            var crown = PixelUi.Icon("Crown", _avatarPlate.transform, TftArt.Ui("icon_crown"));
            crown.rectTransform.Place(0f, 1f, new Vector2(122, -14), new Vector2(26, 26));
            _plateName = PixelUi.Label("Name", _avatarPlate.transform, "", PixelUi.TextRole.BlockTitle, PixelUi.GoldBright, TextAnchor.MiddleLeft);
            _plateName.rectTransform.anchorMin = new Vector2(0, .5f); _plateName.rectTransform.anchorMax = new Vector2(1, 1);
            _plateName.rectTransform.offsetMin = new Vector2(156, 0); _plateName.rectTransform.offsetMax = new Vector2(-12, -6);
            _plateHint = PixelUi.Label("Hint", _avatarPlate.transform, "", PixelUi.TextRole.Caption, PixelUi.MutedInk, TextAnchor.MiddleLeft);
            _plateHint.rectTransform.anchorMin = Vector2.zero; _plateHint.rectTransform.anchorMax = new Vector2(1, .5f);
            _plateHint.rectTransform.offsetMin = new Vector2(112, 6); _plateHint.rectTransform.offsetMax = new Vector2(-12, 0);
            _plateHint.alignment = TextAnchor.UpperLeft; _plateHint.resizeTextForBestFit = true; _plateHint.resizeTextMinSize = PixelUi.MinFontSize; _plateHint.resizeTextMaxSize = PixelUi.Size(PixelUi.TextRole.Caption);
        }

        /// <summary>Cập nhật huy hiệu và thống kê từ <see cref="TftProfileStats"/> (gọi khi về menu sau một ván).</summary>
        public void RefreshStats()
        {
            if (_emblem == null) return;
            TftProfileStats.Snapshot stats = TftProfileStats.Read();
            Color tint; string tier;
            if (stats.IsEmpty) { tint = new Color(.6f, .65f, .75f); tier = L("CHƯA XẾP HẠNG", "UNRANKED"); }
            else if (stats.Best == 1) { tint = new Color(1f, .82f, .3f); tier = L("NHÀ VÔ ĐỊCH", "CHAMPION"); }
            else if (stats.Best <= TftProfileStats.TopFourCutoff) { tint = new Color(.6f, .8f, 1f); tier = L("CAO THỦ", "CONTENDER"); }
            else { tint = new Color(.86f, .56f, .32f); tier = L("TÂN BINH", "ROOKIE"); }
            _emblemTier.text = tier; _emblemTier.color = tint;
            _emblemIcon.color = stats.IsEmpty ? new Color(.55f, .58f, .66f, .85f) : Color.white;
            _emblemHalo.color = new Color(tint.r, tint.g, tint.b, stats.IsEmpty ? .10f : .26f);
            _emblemRays.color = new Color(tint.r, tint.g, tint.b, stats.IsEmpty ? 0f : .12f);
            _emblemBest.text = stats.IsEmpty ? L("Chưa có ván nào – bắt đầu thôi!", "No matches yet – jump in!")
                : string.Format(L("Hạng tốt nhất: #{0}", "Best finish: #{0}"), stats.Best);
            _emblemRecord.text = stats.IsEmpty ? "" : string.Format(L("{0} ván · {1} thắng · {2} lần top 4", "{0} matches · {1} wins · {2} top-4 finishes"), stats.Games, stats.Wins, stats.TopFour);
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
            _volumeSlider = TftWidgets.CreateSlider("Volume", audio, 300);
            _volumeSlider.value = AudioListener.volume;
            _volumeSlider.onValueChanged.AddListener(v => { AudioListener.volume = v; PlayerPrefs.SetFloat("Game.SoundVolume", v); });

            _matchGroup = GroupHeader(_settingsPanel);
            var speed = SettingRow(_settingsPanel, out _speedLabel);
            _speed = TftWidgets.CreateSegmented(speed, new[] { "×1", "×2" }, v => SaveSpeed(v + 1), 0f, 145f);
            var timer = SettingRow(_settingsPanel, out _timerLabel);
            _timer = TftWidgets.CreateSegmented(timer, new[] { "30s", "45s", "∞" }, v => SavePrep(v == 0 ? 30 : v == 1 ? 45 : -1), 0f, 280f / 3f);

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
            // Bố cục theo tỉ lệ màn, trái → phải: thẻ thiết lập + bảng người chơi | huy hiệu | nút BẮT ĐẦU phía trên hàng tướng
            // (tướng đứng trên 5 bệ vẽ sẵn trong menu_bg, cao tới ~0,21 chiều cao màn nên nút bắt đầu nằm từ 0,245 trở lên).
            Anchor(_panel, compact ? new Vector2(.025f, .24f) : new Vector2(.03f, .30f), compact ? new Vector2(.37f, .82f) : new Vector2(.32f, .80f));
            Anchor(_avatarPlate.rectTransform, compact ? new Vector2(.025f, .07f) : new Vector2(.03f, .155f), compact ? new Vector2(.37f, .20f) : new Vector2(.32f, .265f));
            Anchor(_startArea, compact ? new Vector2(.655f, .25f) : new Vector2(.655f, .245f), compact ? new Vector2(.975f, .48f) : new Vector2(.965f, .46f));
            _emblem.anchorMin = _emblem.anchorMax = _emblem.pivot = compact ? new Vector2(.515f, .53f) : new Vector2(.495f, .545f);
            _emblem.anchoredPosition = Vector2.zero;
            _emblem.localScale = Vector3.one * (compact ? .82f : 1f);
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

        private static void Anchor(RectTransform rect, Vector2 min, Vector2 max) { rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = rect.offsetMax = Vector2.zero; }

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
            _difficulty?.SetLabels(difficultyLabels);
            if(_brain!=null)_brain.Buttons[0].SetLabel(L("Luật","Rules"));
            if(_playButton!=null)_playButton.SetLabel(L("BẮT ĐẦU","START"));
            if (_setupTitle != null) _setupTitle.text = L("THIẾT LẬP VÁN", "MATCH SETUP");
            if (_modeLine != null) _modeLine.text = string.Format(L("Đấu với 7 bot · {0} · AI {1}", "Vs 7 bots · {0} · {1} AI"),
                Difficulty == BotDifficulty.Easy ? L("Dễ", "Easy") : Difficulty == BotDifficulty.Hard ? L("Khó", "Hard") : L("Thường", "Normal"),
                Brain == BrainKind.Rule ? L("Luật", "Rules") : Brain == BrainKind.Utility ? "Utility" : "RL");
            if (_plateName != null) _plateName.text = L("Người chơi", "Player");
            if (_plateHint != null) _plateHint.text = L("Chạm để đổi ảnh đại diện", "Tap to change avatar");
            if (_plateFace != null) { _plateFace.sprite = TftArt.Ui("avatar_" + PlayerAvatar); _plateFace.enabled = _plateFace.sprite != null; }
            RefreshStats();
            if(_guideButton!=null)_guideButton.SetLabel(L("Cẩm nang","Guide")); if(_settingsButton!=null)_settingsButton.SetLabel(L("Cài đặt","Settings"));
            if(_languageButton!=null)_languageButton.SetLabel(Localization.Language==GameLanguage.Vietnamese?"English":"Tiếng Việt");
            if(_settingsTitle!=null)_settingsTitle.text=L("CÀI ĐẶT","SETTINGS"); if(_volumeLabel!=null)_volumeLabel.text=L("Âm lượng","Volume"); if(_speedLabel!=null)_speedLabel.text=L("Tốc độ phát lại","Replay speed"); if(_timerLabel!=null)_timerLabel.text=L("Đồng hồ chuẩn bị","Preparation timer");
            if(_settingsClose!=null)_settingsClose.SetLabel(L("Xong","Done"));
            _difficulty?.SetSelected((int)Difficulty); _brain?.SetSelected((int)Brain);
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
                _speed?.SetSelected(Mathf.Approximately(ReplaySpeed, 1f) ? 0 : Mathf.Approximately(ReplaySpeed, 2f) ? 1 : -1);
                int timerIndex = PrepSeconds == 30 ? 0 : PrepSeconds == 45 ? 1 : 2;
                _timer?.SetSelected(timerIndex);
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
        private static Button WithIcon(Button button, string sprite, float size = 40f)
        {
            Sprite art = TftArt.Ui(sprite);
            if (art == null) return button;
            var icon = PixelUi.Icon("Icon", button.transform, art);
            icon.rectTransform.Place(0f, .5f, new Vector2(14 + (size - 40f) * .25f, 0), new Vector2(size, size));
            ((RectTransform)button.transform.Find("Label")).offsetMin = new Vector2(size + 18f, 8);
            return button;
        }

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
