using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Game.Data;
using Game.Logic.Tft;
using UnityEngine;
using UnityEngine.UI;

namespace Game.View.Tft
{
    /// <summary>Replays CombatResult events without reproducing any combat rules.</summary>
    public sealed class CombatPlayer : MonoBehaviour
    {
        [SerializeField] private TftDatabase database;
        [SerializeField] private HexLayout layout;
        [SerializeField] private Sprite arrowSprite;
        [SerializeField] private Sprite boltSprite;
        [SerializeField] private Sprite fireballSprite;
        [SerializeField] private Sprite slashSprite;
        [SerializeField] private Sprite healSprite;

        private readonly Dictionary<int, CombatUnitView> _units = new Dictionary<int, CombatUnitView>();
        private readonly Dictionary<int, UnitArt> _art = new Dictionary<int, UnitArt>();
        private readonly HashSet<GameObject> _effects = new HashSet<GameObject>();
        private Coroutine _replay;
        private CombatResult _result;
        private bool _selfIsA = true;
        private int _damageToLoser;
        private int _cursor;
        private float _clockMs;
        private AiDecisionOverlay _aiOverlay;
        private RectTransform _controls, _banner;
        private RectTransform _details;
        private Text _opponent, _bannerText, _bannerTitle;
        private Image _bannerLine;
        /// <summary>ui_banner là giấy sáng: để Color.white thì chữ trắng "THẮNG" gần như vô hình – nhuộm sẫm.</summary>
        private static readonly Color BannerTint = new Color(.30f, .34f, .46f, 1f);
        private static readonly Color BannerFallback = new Color(.08f, .35f, .29f, .97f);   // băng-rôn không có sprite
        private static readonly Color LoseTone = new Color(1f, .42f, .37f);                  // "THUA": Danger quá tối trên nền băng-rôn
        private static readonly Color DrawTone = new Color(.78f, .8f, .86f);                 // "HOÀ"
        private static readonly Color DetailRowTint = new Color(1f, 1f, 1f, .07f);               // nền hàng thống kê chi tiết
        private static readonly Color HealText = new Color(0.25f, 1f, 0.4f);                 // số hồi máu nổi
        private static readonly Color AbilityText = new Color(.9f, .75f, 1f);                // tên kỹ năng nổi
        private static readonly Color PhysicalText = new Color(1f, 0.55f, 0.15f);           // số sát thương vật lý
        private static readonly Color MagicText = new Color(0.75f, 0.35f, 1f);              // số sát thương phép
        private static readonly Color FireballTint = new Color(1f, 0.35f, 0.05f);
        private static readonly Color TextEdge = new Color(.06f, .05f, .1f, .95f);          // viền chữ nổi trên sân
        private Text _detailsTitle;
        private RectTransform _detailPanel;
        private readonly RectTransform[] _detailColumns = new RectTransform[2];
        private readonly Text[] _detailHeaders = new Text[2];
        private Button _aiButton, _skipButton, _detailButton, _speed1, _speed2;
        private RectTransform _aiLegend;
        private readonly List<Text> _legendLabels = new List<Text>();
        private bool _showAiButton;
        private string _reward;
        private bool _bannerShown;
        private readonly Dictionary<int,int> _damageDone=new Dictionary<int,int>();
        private readonly Dictionary<int,int> _damageTaken=new Dictionary<int,int>();
        private readonly Dictionary<int,int> _healing=new Dictionary<int,int>();
        private readonly Dictionary<int,DamageBurst> _damageBursts=new Dictionary<int,DamageBurst>();
        /// <summary>Ô hiện tại của số bay trên mỗi tướng, để đòn liên tiếp không rơi chồng một chỗ.</summary>
        private readonly Dictionary<int,int> _floatSlots=new Dictionary<int,int>();
        private static Sprite _whiteSprite;
        private sealed class DamageBurst { public CombatUnitView Unit; public int Amount; public bool Crit; public DamageType Type; }

        private struct UnitArt { public Sprite Idle; public Sprite Attack; public bool Enemy; public Color TraitColor; public int ManaMax; public int Star; public IReadOnlyList<ItemDef> Items; public string Name; }

        public static float PlaybackSpeed { get; private set; } = 1f;
        public static bool Paused { get; private set; }
        public static float DeltaTime => Paused ? 0f : Time.unscaledDeltaTime * PlaybackSpeed;
        public static float UiDeltaTime => Paused ? 0f : Time.unscaledDeltaTime;
        public static void SetPaused(bool paused) => Paused = paused;
        public static Sprite WhiteSprite
        {
            get
            {
                if (_whiteSprite != null) return _whiteSprite;
                var texture = new Texture2D(1, 1) { name = "TFT White Pixel", filterMode = FilterMode.Point };
                texture.SetPixel(0, 0, Color.white);
                texture.Apply();
                _whiteSprite = Sprite.Create(texture, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
                return _whiteSprite;
            }
        }

        private void Awake()
        {
            if (layout == null) layout = GetComponent<HexLayout>();
            _aiOverlay = GetComponent<AiDecisionOverlay>();
            if (_aiOverlay == null) _aiOverlay = gameObject.AddComponent<AiDecisionOverlay>();
            BuildHud();
            Localization.Changed += RefreshLanguage;
        }

        private void OnDestroy() => Localization.Changed -= RefreshLanguage;

        private void BuildHud()
        {
            Canvas canvas = FindFirstObjectByType<Canvas>(); if (canvas == null) return;
            Transform safe = canvas.transform.Find("TftSafeArea") ?? canvas.transform;
            // Thanh ngang 610 neo giữa-trên nằm lọt vào trong khung bàn cờ: nó che hàng hex trên cùng và cả
            // số sát thương bay lên ở nửa sân địch. Dồn về cột trái (dưới nút Tạm dừng), chỗ duy nhất trống
            // ở cả hai cỡ canvas logic (1920×1080 và 2147×966 của màn 2400×1080).
            _controls = Ui.Rect("TftCombatControls", safe); _controls.Place(0f, 1f, new Vector2(108,-108), new Vector2(228,124));
            var controlsPanel = PixelUi.PanelLite("Panel", _controls); controlsPanel.rectTransform.Stretch();
            // Nền không phải một hàng của VerticalLayoutGroup – thiếu dòng này nó co thành dải mỏng ở đầu cột.
            controlsPanel.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            // Lưới 2×2 cứng (ô 103×53) cắt nhãn tiếng Việt "Bỏ qua" thành "Bỏ" và để trống một ô
            // khi nút AI bị ẩn. Danh sách dọc rộng hết thanh: nhãn dài vẫn vừa, và chiều cao
            // tính theo số nút đang bật nên không còn ô rỗng.
            var layoutGroup = _controls.gameObject.AddComponent<VerticalLayoutGroup>();
            layoutGroup.padding = new RectOffset(ControlPad, ControlPad, ControlPad, ControlPad);
            layoutGroup.spacing = ControlGap;
            layoutGroup.childControlWidth = true; layoutGroup.childForceExpandWidth = true;
            layoutGroup.childControlHeight = true; layoutGroup.childForceExpandHeight = false;
            // Tốc độ là MỘT lựa chọn hai giá trị: hai nút nằm chung một hàng, nút đang chọn có viền vàng (như hàng
            // tốc độ trong Cài đặt) – bản cũ là hai nút xám riêng không cho biết đang ở tốc độ nào.
            var speedRow = Ui.Rect("SpeedRow", _controls);
            speedRow.gameObject.AddComponent<LayoutElement>().preferredHeight = ControlRowHeight;
            var speedLayout = speedRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            speedLayout.spacing = ControlGap; speedLayout.childControlWidth = speedLayout.childControlHeight = true;
            speedLayout.childForceExpandWidth = speedLayout.childForceExpandHeight = true;
            _speed1 = Ui.Button("Speed1", speedRow, "×1", Ui.Secondary, () => SetSpeed(1));
            _speed2 = Ui.Button("Speed2", speedRow, "×2", Ui.Secondary, () => SetSpeed(2));
            WithIcon(_speed1, TftArt.Ui("icon_speed"));
            _skipButton=Ui.Button("Skip", _controls, Localization.Get("tut_skip"), Ui.Secondary, Skip); ControlRow(_skipButton);
            WithIcon(_skipButton, TftArt.Ui("icon_skip"));
            _aiButton = Ui.Button("Ai", _controls, "AI", Ui.Secondary, () => { if (_aiOverlay != null) { _aiOverlay.Toggle(); RefreshAiLabel(); } }); ControlRow(_aiButton);
            WithIcon(_aiButton, TftArt.Ui("icon_eye"));
            BuildAiLegend();
            // -174 rơi đúng vào hàng hex trên cùng và đè lên quân. Dời sát dưới thanh HUD.
            // (Đã thử bọc trong một viên nền tối: nền hiện ra nhưng chữ không lên, và khi tên
            // đối thủ rỗng thì còn trơ lại một thanh đen — không đáng, nên giữ chữ có viền.)
            // Tên đối thủ nằm TRONG thanh HUD trên, ở chỗ nút "Sẵn sàng" của pha chuẩn bị (pha giao tranh
            // nút đó ẩn). Chỗ cũ (dưới thanh HUD, giữa màn) đè lên nhãn chế độ AI của hàng quân trên cùng.
            _opponent = Ui.Text("Opponent", safe, "", PixelUi.Size(PixelUi.TextRole.BlockTitle), PixelUi.GoldBright, TextAnchor.MiddleRight); _opponent.rectTransform.Place(.5f,1f,new Vector2(300,-10),new Vector2(440,50)); Ui.Emphasize(_opponent); Ui.Stroke(_opponent);
            _banner = Ui.Rect("TftCombatResult", safe); _banner.Place(.5f,.5f,new Vector2(0,0),new Vector2(680,224)); // giữa bàn (bàn nay nằm giữa màn, không còn lệch .44)
            OnTopOfBoard(_banner, 110);
            var banner=Ui.Image("Banner",_banner,Color.white,TftArt.Ui("ui_banner"));banner.type=banner.sprite!=null?Image.Type.Sliced:Image.Type.Simple;banner.color=banner.sprite!=null?BannerTint:BannerFallback;banner.rectTransform.Stretch();
            // Gờ vàng 9-slice như mọi bảng khác – tấm phẳng không khung trông lạc lõng. ui_frame rỗng ruột nên chỉ vẽ
            // viền; khoác bằng SkinPanel (không tô màu: sprite đã mang sẵn màu vàng).
            var rim = PixelUi.SkinPanel(Ui.Image("Rim", _banner, Color.white), TftArt.Ui("ui_frame"), Color.clear);
            rim.raycastTarget = false; rim.rectTransform.Stretch(); rim.rectTransform.offsetMin = new Vector2(-6, -6); rim.rectTransform.offsetMax = new Vector2(6, 6);
            // Chữ chiếm phần trên, nút "Chi tiết" nằm riêng ở dưới giữa – bản cũ để nút ở góc phải dưới, đè lên
            // dòng thứ ba ("Nhận: …") của băng-rôn PvE.
            // Ba tầng: kết quả thật to theo màu (THẮNG vàng / THUA đỏ / HOÀ xám) – vạch màu cùng tông – dòng phụ
            // (máu mất/gây, đối thủ, phần thưởng) cỡ chữ thường. Bản cũ dồn tất cả vào một khối chữ trắng 32 px.
            _bannerTitle=PixelUi.Label("Title",_banner,"",PixelUi.TextRole.ScreenTitle,Color.white);
            _bannerTitle.rectTransform.Place(.5f,1f,new Vector2(0,-12),new Vector2(620,64)); Ui.Stroke(_bannerTitle);
            _bannerLine=Ui.Image("Line",_banner,Color.white); _bannerLine.raycastTarget=false;
            _bannerLine.rectTransform.Place(.5f,1f,new Vector2(0,-80),new Vector2(360,4));
            _bannerText=PixelUi.Label("Label",_banner,"",PixelUi.TextRole.Body,PixelUi.Ink); _bannerText.rectTransform.Stretch(); _bannerText.rectTransform.offsetMin=new Vector2(24,70); _bannerText.rectTransform.offsetMax=new Vector2(-24,-88);
            _bannerText.resizeTextForBestFit=true; _bannerText.resizeTextMinSize=PixelUi.MinFontSize; _bannerText.resizeTextMaxSize=PixelUi.Size(PixelUi.TextRole.Body); _bannerText.verticalOverflow=VerticalWrapMode.Truncate;
            Ui.Stroke(_bannerText);
            _detailButton=Ui.Button("Details",_banner,"",Ui.Secondary,ToggleDetails);
            _detailButton.GetComponent<RectTransform>().anchorMin=new Vector2(.32f,.07f);_detailButton.GetComponent<RectTransform>().anchorMax=new Vector2(.68f,.29f);_detailButton.GetComponent<RectTransform>().offsetMin=_detailButton.GetComponent<RectTransform>().offsetMax=Vector2.zero;
            BuildDetails(safe);
            _controls.gameObject.SetActive(false); _opponent.gameObject.SetActive(false); _banner.gameObject.SetActive(false);
            RefreshLanguage();
        }

        private void RefreshLanguage()
        {
            if(_skipButton!=null)_skipButton.SetLabel(Localization.Get("tut_skip"));
            for (int i = 0; i < _legendLabels.Count; i++) _legendLabels[i].text = AiDecisionOverlay.ModeLabel(LegendModes[i]);
            if(_detailButton!=null)_detailButton.SetLabel(Localization.Language==GameLanguage.Vietnamese?"Chi tiết":"Details");
            RefreshAiLabel();
        }

        public void ConfigureHud(bool showAi, bool overlayDefault, string opponent, string reward = null)
        {
            _showAiButton=showAi; if (_aiButton != null) _aiButton.gameObject.SetActive(showAi);
            LayoutControls();
            _reward = reward;
            if (_aiOverlay != null) _aiOverlay.SetVisible(showAi && overlayDefault);
            if (_opponent != null)
            {
                _opponent.text=string.IsNullOrEmpty(opponent) ? "" : "vs " + opponent;
                _opponent.transform.SetAsLastSibling(); // HUD trên dựng sau CombatPlayer – phải vẽ đè lên tấm nền của nó
            }
            RefreshAiLabel();
        }

        private const int ControlPad = 8, ControlGap = 6, ControlRowHeight = 60, ControlWidth = 236, LegendRow = 30;
        private static readonly int[] LegendModes = { (int)BrainMode.Engage, (int)BrainMode.Support, (int)BrainMode.Retreat };

        /// <summary>Icon nhỏ ở mép trái nút, chữ lùi vào nhường chỗ.</summary>
        private static void WithIcon(Button button, Sprite icon)
        {
            if (button == null || icon == null) return;
            var image = PixelUi.Icon("Icon", button.transform, icon);
            image.rectTransform.Place(0f, .5f, new Vector2(12, 2), new Vector2(30, 30));
            var label = button.GetComponentInChildren<Text>();
            if (label != null) label.rectTransform.offsetMin = new Vector2(46, label.rectTransform.offsetMin.y);
        }

        /// <summary>Chú giải huy hiệu chế độ AI trên sân (chỉ hiện khi lớp phủ AI bật).</summary>
        private void BuildAiLegend()
        {
            _aiLegend = Ui.Rect("AiLegend", _controls);
            _aiLegend.gameObject.AddComponent<LayoutElement>().preferredHeight = LegendRow * LegendModes.Length;
            for (int i = 0; i < LegendModes.Length; i++)
            {
                var row = Ui.Rect("Mode" + i, _aiLegend);
                row.anchorMin = new Vector2(0, 1); row.anchorMax = new Vector2(1, 1); row.pivot = new Vector2(.5f, 1);
                row.offsetMin = new Vector2(0, -(i + 1) * LegendRow); row.offsetMax = new Vector2(0, -i * LegendRow);
                var icon = PixelSharp.Apply(Ui.Image("Icon", row, Color.white, TftPlaceholderArt.AiMode(LegendModes[i])));
                icon.raycastTarget = false; icon.rectTransform.Place(0f, .5f, new Vector2(8, 0), new Vector2(26, 26));
                var text = PixelUi.Label("Text", row, "", PixelUi.TextRole.Caption, TftPlaceholderArt.AiModeColor(LegendModes[i]), TextAnchor.MiddleLeft);
                text.rectTransform.Stretch(); text.rectTransform.offsetMin = new Vector2(42, 0);
                _legendLabels.Add(text);
            }
        }

        private void RefreshSpeed()
        {
            if (_speed1 != null) Ui.Focus(_speed1.targetGraphic, PlaybackSpeed < 2f);
            if (_speed2 != null) Ui.Focus(_speed2.targetGraphic, PlaybackSpeed >= 2f);
        }

        private static void ControlRow(Button button)
        {
            var element = button.gameObject.AddComponent<LayoutElement>();
            element.preferredHeight = ControlRowHeight; element.minHeight = ControlRowHeight;
        }

        /// <summary>Thanh điều khiển cao đúng theo số nút đang bật – ẩn nút AI thì thanh ngắn lại.</summary>
        private void LayoutControls()
        {
            if (_controls == null) return;
            int rows = 2 + (_showAiButton ? 1 : 0);
            bool legend = _showAiButton && _aiOverlay != null && _aiOverlay.Visible;
            if (_aiLegend != null) _aiLegend.gameObject.SetActive(legend);
            float height = ControlPad * 2 + rows * ControlRowHeight + (rows - 1) * ControlGap
                           + (legend ? ControlGap + LegendRow * LegendModes.Length : 0);
            _controls.sizeDelta = new Vector2(ControlWidth, height);
        }

        private void RefreshAiLabel()
        {
            if (_aiButton == null) return;
            bool on = _aiOverlay != null && _aiOverlay.Visible;
            bool vi = Localization.Language == GameLanguage.Vietnamese;
            _aiButton.SetLabel("AI: " + (on ? (vi ? "Bật" : "On") : (vi ? "Tắt" : "Off")));
            Ui.Focus(_aiButton.targetGraphic, on);
            LayoutControls();
            RefreshSpeed();
        }

        public void Play(CombatResult result, CombatSetup setupA, CombatSetup setupB, bool selfIsA = true, int damageToLoser = 0)
        {
            Stop();
            if (result == null) return;
            _result = result;
            _selfIsA = selfIsA;
            _damageToLoser = damageToLoser;
            if (_controls != null) _controls.gameObject.SetActive(true);
            if (_opponent != null) _opponent.gameObject.SetActive(true);
            if (_aiButton != null) _aiButton.gameObject.SetActive(_showAiButton);
            IndexSetup(setupA, !selfIsA);
            IndexSetup(setupB, selfIsA);
            _replay = StartCoroutine(Replay());
        }

        public void Stop()
        {
            StopAllCoroutines();
            _replay = null;
            foreach (var unit in _units.Values) if (unit != null) Destroy(unit.gameObject);
            foreach (var effect in _effects) if (effect != null) Destroy(effect);
            _units.Clear();
            _effects.Clear();
            _art.Clear();
            _damageDone.Clear(); _damageTaken.Clear(); _healing.Clear();
            _damageBursts.Clear();
            _floatSlots.Clear();
            if (_aiOverlay != null) _aiOverlay.Clear();
            _result = null;
            _cursor = 0;
            _clockMs = 0f;
            _bannerShown=false;
            if (_controls != null) _controls.gameObject.SetActive(false);
            if (_opponent != null) _opponent.gameObject.SetActive(false);
            if (_banner != null) _banner.gameObject.SetActive(false);
            if (_details != null) _details.gameObject.SetActive(false);
        }

        public bool IsFinished => _bannerShown;

        public void SetSpeed(float speed) { PlaybackSpeed = speed >= 2f ? 2f : 1f; RefreshSpeed(); }

        public void Skip()
        {
            if (_result == null) return;
            StopAllCoroutines();
            foreach (var unit in _units.Values) if (unit != null) unit.CancelAnimations();
            foreach (var effect in _effects) if (effect != null) Destroy(effect);
            _effects.Clear();
            while (_cursor < _result.Events.Count) Apply(_result.Events[_cursor++], true);
            ShowBanner();
            _replay = null;
        }

        private void ShowBanner()
        {
            if (_banner == null || _result == null || _bannerShown) return;
            _bannerShown=true;
            int selfSide = _selfIsA ? 0 : 1;
            bool won = _result.Winner == selfSide, draw = _result.Winner < 0;
            Color tone = draw ? DrawTone : won ? PixelUi.GoldBright : LoseTone;
            _bannerTitle.text = Localization.Get(draw ? "tft.draw" : won ? "tft.win" : "tft.lose");
            _bannerTitle.color = tone;
            _bannerLine.color = new Color(tone.r, tone.g, tone.b, .8f);
            var parts = new List<string>();
            if (_damageToLoser > 0)
                parts.Add(won ? (Localization.Language == GameLanguage.Vietnamese ? "Gây " : "Dealt ") + _damageToLoser + " HP" : "-" + _damageToLoser + " HP");
            if (_opponent != null && !string.IsNullOrEmpty(_opponent.text)) parts.Add(_opponent.text);
            string label = string.Join("  ·  ", parts);
            if (!string.IsNullOrEmpty(_reward)) label += (label.Length > 0 ? "\n" : "") + (Localization.Language == GameLanguage.Vietnamese ? "Nhận: " : "Loot: ") + _reward;
            _bannerText.text=label; _banner.gameObject.SetActive(true);
            string outcome=_result.Winner<0?"draw":_result.Winner==selfSide?"win":"loss";
            Feel.Result(_banner.parent as RectTransform,outcome);
            if(!string.IsNullOrEmpty(_reward)) Feel.Buff(_banner.parent as RectTransform,_banner.anchoredPosition);
            foreach(var unit in _units.Values) if(unit!=null && unit.gameObject.activeSelf) StartCoroutine(unit.Celebrate());
        }

        // ---------------- S9 Chi tiết trận ----------------

        private const float DetailWidth = 1040f, DetailHeight = 700f, DetailColumn = 470f, DetailRow = 58f;
        private static readonly Color OwnInk = PixelUi.BoardOwn, EnemyInk = PixelUi.BoardEnemy;

        /// <summary>
        /// S9 (UI_ROADMAP): bảng hai cột "Đội của bạn" / "Đối thủ", mỗi tướng một dòng có ảnh, tên + sao, thanh sát
        /// thương so với tướng gây nhiều nhất trận và ba số Gây / Nhận / Hồi. Bản cũ là một khối chữ căn bằng khoảng
        /// trắng ("◆ Tên   DMG 236   IN 120") – lệch cột với font không đều nét và không đọc được khi trình chiếu.
        /// </summary>
        private void BuildDetails(Transform safe)
        {
            _details = Ui.Rect("CombatDetails", safe); _details.Stretch();
            var scrim = Ui.Image("Scrim", _details, PixelUi.OverlayScrim); scrim.rectTransform.Stretch(); FullBleed.Apply(scrim.rectTransform);
            var scrimClose = scrim.gameObject.AddComponent<Button>(); scrimClose.transition = Selectable.Transition.None;
            scrimClose.onClick.AddListener(() => _details.gameObject.SetActive(false));
            OnTopOfBoard(_details, 120);
            var panel = PixelUi.FramedPanel("Panel", _details).rectTransform;
            panel.Place(.5f, .5f, Vector2.zero, new Vector2(DetailWidth, DetailHeight));
            _detailPanel = panel;
            // 34 giữ cứng: không vai trò nào khớp (Number 32 / ScreenTitle 42–48, chưa thử ScreenTitle trong ô cao 50).
            _detailsTitle = Ui.Text("Title", panel, "", 34, PixelUi.GoldBright);
            _detailsTitle.rectTransform.Place(.5f, 1f, new Vector2(0, -22), new Vector2(DetailWidth - 160, 50));
            Ui.Emphasize(_detailsTitle); PixelUi.PixelShadow(_detailsTitle);
            Ui.Button("Close", panel, "×", Ui.Secondary, () => _details.gameObject.SetActive(false)).GetComponent<RectTransform>().Place(1, 1, new Vector2(-20, -20), new Vector2(58, 58));
            for (int side = 0; side < 2; side++)
            {
                float x = side == 0 ? 36 : -36;
                _detailHeaders[side] = Ui.Text("Header" + side, panel, "", PixelUi.Size(PixelUi.TextRole.Body), side == 0 ? OwnInk : EnemyInk, TextAnchor.MiddleLeft);
                _detailHeaders[side].rectTransform.Place(side, 1f, new Vector2(x, -84), new Vector2(DetailColumn, 34));
                Ui.Emphasize(_detailHeaders[side]); PixelUi.PixelShadow(_detailHeaders[side]);
                var column = Ui.Rect(side == 0 ? "OwnTeam" : "EnemyTeam", panel);
                column.Place(side, 1f, new Vector2(x, -124), new Vector2(DetailColumn, DetailHeight - 160));
                var layout = column.gameObject.AddComponent<VerticalLayoutGroup>();
                layout.spacing = 6; layout.childControlHeight = true; layout.childForceExpandHeight = false;
                layout.childControlWidth = true; layout.childForceExpandWidth = true;
                _detailColumns[side] = column;
            }
            _details.gameObject.SetActive(false);
        }

        /// <summary>
        /// Lớp canvas riêng vẽ TRÊN sprite quân: canvas HUD là Screen Space – Camera nên sprite của quân (thứ tự vẽ
        /// 20–28) đè lên băng-rôn và bảng chi tiết. Có GraphicRaycaster riêng để nút bên trong vẫn bấm được.
        /// </summary>
        private static void OnTopOfBoard(RectTransform rect, int order)
        {
            var layer = rect.gameObject.AddComponent<Canvas>();
            layer.overrideSorting = true;
            layer.sortingOrder = order;
            rect.gameObject.AddComponent<GraphicRaycaster>();
        }

        private void ToggleDetails()
        {
            if (_details == null) return;
            bool show = !_details.gameObject.activeSelf;
            _details.gameObject.SetActive(show);
            if (!show) return;
            _details.SetAsLastSibling();
            bool vi = Localization.Language == GameLanguage.Vietnamese;
            _detailsTitle.text = vi ? "CHI TIẾT TRẬN" : "MATCH DETAILS";
            _detailHeaders[0].text = vi ? "Đội của bạn" : "Your team";
            _detailHeaders[1].text = vi ? "Đối thủ" : "Opponent";
            // Bảng cao vừa số dòng của cột dài hơn (trận ít quân không còn nửa bảng trống).
            int rows = Mathf.Max(_art.Values.Count(a => !a.Enemy), _art.Values.Count(a => a.Enemy));
            _detailPanel.sizeDelta = new Vector2(DetailWidth, Mathf.Clamp(150f + rows * (DetailRow + 6f) + 24f, 360f, DetailHeight));
            int maxDealt = 1;
            foreach (int uid in _art.Keys) maxDealt = Mathf.Max(maxDealt, Stat(_damageDone, uid));
            for (int side = 0; side < 2; side++)
            {
                RectTransform column = _detailColumns[side];
                for (int i = column.childCount - 1; i >= 0; i--) Destroy(column.GetChild(i).gameObject);
                bool enemySide = side == 1;
                foreach (var pair in _art.Where(p => p.Value.Enemy == enemySide).OrderByDescending(p => Stat(_damageDone, p.Key)))
                    DetailRowFor(column, pair.Key, pair.Value, maxDealt, vi);
            }
        }

        private static int Stat(Dictionary<int, int> map, int uid) => map.TryGetValue(uid, out int value) ? value : 0;

        private void DetailRowFor(RectTransform column, int uid, UnitArt art, int maxDealt, bool vi)
        {
            int dealt = Stat(_damageDone, uid), taken = Stat(_damageTaken, uid), heal = Stat(_healing, uid);
            var row = Ui.Image("Row_" + uid, column, DetailRowTint);
            row.raycastTarget = false;
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = DetailRow;
            var face = Ui.Image("Face", row.transform, Color.white, art.Idle);
            face.preserveAspect = true; face.raycastTarget = false;
            face.rectTransform.Place(0f, .5f, new Vector2(6, 0), new Vector2(48, 48));
            // 19 + best-fit 16–19 giữ cứng: tên tướng dài kèm ★ phải co để vừa cột 250 px (sàn PixelUi.MinFontSize).
            var name = Ui.Text("Name", row.transform, art.Name + "  " + new string('★', Mathf.Max(1, art.Star)), 19, PixelUi.Ink, TextAnchor.MiddleLeft);
            name.rectTransform.Place(0f, 1f, new Vector2(62, -4), new Vector2(250, 28));
            name.resizeTextForBestFit = true; name.resizeTextMinSize = PixelUi.MinFontSize; name.resizeTextMaxSize = 19; name.verticalOverflow = VerticalWrapMode.Truncate;
            Ui.Emphasize(name); PixelUi.PixelShadow(name);
            var track = Ui.Image("DamageTrack", row.transform, PixelUi.Shade(.5f));
            track.raycastTarget = false;
            track.rectTransform.Place(0f, 0f, new Vector2(62, 10), new Vector2(250, 10));
            var fill = Ui.Image("Damage", track.transform, art.Enemy ? EnemyInk : OwnInk);
            fill.raycastTarget = false;
            fill.rectTransform.anchorMin = Vector2.zero; fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(dealt / (float)maxDealt), 1f);
            fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;
            var dealtText = Ui.Text("Dealt", row.transform, dealt.ToString(), PixelUi.Size(PixelUi.TextRole.Body), Color.white, TextAnchor.MiddleRight);
            dealtText.rectTransform.Place(1f, 1f, new Vector2(-10, -2), new Vector2(140, 30));
            Ui.Emphasize(dealtText); Ui.Stroke(dealtText);
            var rest = Ui.Text("Taken", row.transform, (vi ? "nhận " : "taken ") + taken + (heal > 0 ? (vi ? " · hồi " : " · healed ") + heal : ""), PixelUi.MinFontSize, PixelUi.MutedInk, TextAnchor.MiddleRight);
            rest.rectTransform.Place(1f, 0f, new Vector2(-10, 4), new Vector2(150, 22));
        }

        private void IndexSetup(CombatSetup setup, bool enemy)
        {
            if (setup == null) return;
            foreach (var entry in setup.Entries)
            {
                string id = entry.Champion != null ? entry.Champion.Def.Id : entry.Creep?.Id;
                Sprite idle = entry.Champion != null ? database?.ChampionSprite(id) : database?.CreepSprite(id);
                if (idle == null) idle = entry.Champion != null ? TftPlaceholderArt.Champion(entry.Champion.Def) : TftPlaceholderArt.Creep(entry.Creep);
                Sprite attack = entry.Champion != null ? database?.AttackSprite(id) : database?.CreepAttackSprite(id);
                _art[entry.Uid] = new UnitArt
                {
                    Enemy = enemy,
                    Idle = idle,
                    Attack = attack != null ? attack : idle,
                    TraitColor = TraitColor(entry.Champion?.Def.TraitIds),
                    ManaMax = entry.Champion != null ? entry.Champion.Def.ManaMax : 1,
                    Star = entry.Champion != null ? entry.Champion.Star : 1,
                    Items = entry.Champion?.Items,
                    Name = entry.Champion != null ? Localization.Get("champ."+entry.Champion.Def.Id) : Localization.Get("creep."+entry.Creep.Id)
                };
            }
        }

        private static Color TraitColor(IReadOnlyList<string> traits)
        {
            string id = traits != null && traits.Count > 0 ? traits[0] : "creep";
            uint hash = 2166136261;
            for (int i = 0; i < id.Length; i++) hash = (hash ^ id[i]) * 16777619;
            return Color.HSVToRGB((hash % 360) / 360f, 0.68f, 1f);
        }

        private IEnumerator Replay()
        {
            while (_cursor < _result.Events.Count)
            {
                _clockMs += DeltaTime * 1000f;
                while (_cursor < _result.Events.Count && _result.Events[_cursor].TimeMs <= _clockMs)
                    Apply(_result.Events[_cursor++], false);
                yield return null;
            }
            ShowBanner();
            _replay = null;
        }

        private Cell DisplayCell(Cell cell) => _selfIsA ? cell : cell.ForSide(1);

        private void Apply(CombatEvent e, bool instant)
        {
            CombatUnitView source = Find(e.Source);
            CombatUnitView target = Find(e.Target);
            switch (e.Type)
            {
                case CombatEventType.Spawn:
                    Spawn(e.Source, e.To, e.Amount, e.Hp);
                    break;
                case CombatEventType.Move:
                    if (source != null)
                    {
                        Vector3 destination = layout.CellToWorld(DisplayCell(e.To));
                        if (instant) source.SnapTo(destination);
                        else StartCoroutine(source.MoveTo(destination, e.DurationMs / 1000f));
                    }
                    break;
                case CombatEventType.Attack:
                    if (!instant && source != null && target != null) { Feel.Attack(); StartCoroutine(source.Attack(target.transform.position)); }
                    break;
                case CombatEventType.Projectile:
                    if (!instant && source != null && target != null) { Feel.Projectile(); StartCoroutine(Projectile(source, target, e)); }
                    break;
                case CombatEventType.Damage:
                    if (target != null)
                    {
                        AddStat(_damageDone,e.Source,e.Amount); AddStat(_damageTaken,e.Target,e.Amount);
                        target.SetHp(e.Hp);
                        if (!instant) { StartCoroutine(target.FlashDamage()); QueueDamage(target, e); }
                    }
                    break;
                case CombatEventType.Heal:
                    if (target != null) { AddStat(_healing,e.Source,e.Amount); target.SetHp(e.Hp); if (!instant) FloatText(target, "+" + e.Amount, HealText, false); }
                    break;
                case CombatEventType.Shield:
                    if (target != null) target.SetShield(e.Amount);
                    break;
                case CombatEventType.Mana:
                    if (source != null) source.SetMana(e.Amount);
                    break;
                case CombatEventType.Cast:
                    if (!instant && source != null) StartCoroutine(CastFlash(source, e.AbilityId));
                    break;
                case CombatEventType.StatusOn:
                    if (!instant && target != null) StartCoroutine(target.ShowStatus(e.Status, e.DurationMs / 1000f));
                    break;
                case CombatEventType.StatusOff:
                    break;
                case CombatEventType.Death:
                    if (target != null) { if (instant) target.gameObject.SetActive(false); else StartCoroutine(target.Die()); }
                    if (_aiOverlay != null) _aiOverlay.UnitDied(e.Target);
                    break;
                case CombatEventType.End:
                    if (!instant) ShowBanner();
                    break;
                case CombatEventType.Decision:
                    if (_aiOverlay != null) _aiOverlay.ShowDecision(source, target, e.Amount);
                    break;
            }
        }

        private CombatUnitView Find(int uid) => _units.TryGetValue(uid, out var unit) ? unit : null;

        private void Spawn(int uid, Cell cell, int maxHp, int hp)
        {
            if (_units.ContainsKey(uid))
            {
                // Trước đây return lặng lẽ: quân thứ hai cùng uid biến mất không dấu vết.
                Debug.LogWarning($"[CombatPlayer] Spawn trùng uid {uid} – bỏ qua lần sau. Nhật ký trận có hai Spawn cho cùng một quân?");
                return;
            }
            if (!_art.TryGetValue(uid, out var art) || art.Idle == null)
            {
                // IndexSetup luôn đặt Idle khác null cho mọi entry, nên tới đây nghĩa là uid này
                // không có trong CombatSetup (quân triệu hồi giữa trận, hoặc uid lệch giữa hai phe).
                // Bản cũ để art = default → Idle null → quân vẫn đánh và vẫn bay số sát thương
                // nhưng KHÔNG được vẽ. Vẽ bằng hình tạm còn hơn vô hình, và báo để truy nguyên nhân.
                Debug.LogWarning($"[CombatPlayer] uid {uid} không có art trong CombatSetup – dùng hình tạm để quân không bị vô hình.");
                art.Idle = WhiteSprite;
                art.Attack = WhiteSprite;
                if (art.ManaMax <= 0) art.ManaMax = 1;
                if (art.Star <= 0) art.Star = 1;
            }
            var go = new GameObject("Combat Unit " + uid);
            go.transform.SetParent(transform, false);
            var unit = go.AddComponent<CombatUnitView>();
            unit.Initialize(uid, art.Enemy, art.Idle, art.Attack, WhiteSprite, maxHp, art.ManaMax, layout.CellToWorld(DisplayCell(cell)),art.Star,art.Items);
            unit.SetHp(hp);
            _units.Add(uid, unit);
        }

        private IEnumerator Projectile(CombatUnitView source, CombatUnitView target, CombatEvent e)
        {
            var go = new GameObject("Projectile " + e.Projectile);
            _effects.Add(go);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = e.Projectile == ProjectileKind.Arrow ? arrowSprite : e.Projectile == ProjectileKind.Fireball ? fireballSprite : boltSprite;
            if (renderer.sprite == null) renderer.sprite = WhiteSprite;
            renderer.sortingOrder = 40;
            renderer.color = e.Projectile == ProjectileKind.Bomb ? Color.black :
                e.Projectile == ProjectileKind.Fireball ? FireballTint :
                _art.TryGetValue(source.Uid, out var sourceArt) ? sourceArt.TraitColor : Color.cyan;
            go.transform.localScale = e.Projectile == ProjectileKind.Fireball ? Vector3.one * 0.25f : new Vector3(0.28f, 0.08f, 1f);
            Vector3 start = source.transform.position;
            float elapsed = 0f, duration = Mathf.Max(0.05f, e.DurationMs / 1000f);
            while (elapsed < duration && target != null)
            {
                elapsed += DeltaTime;
                go.transform.position = Vector3.Lerp(start, target.transform.position, Mathf.Clamp01(elapsed / duration));
                yield return null;
            }
            _effects.Remove(go);
            Destroy(go);
        }

        private IEnumerator CastFlash(CombatUnitView source, string abilityId)
        {
            var ring = new GameObject("Cast " + abilityId);
            _effects.Add(ring);
            var renderer = ring.AddComponent<SpriteRenderer>();
            TftAbilityFx.Profile profile=TftAbilityFx.For(abilityId);
            renderer.sprite = profile.Heal ? healSprite : slashSprite;
            if (renderer.sprite == null) renderer.sprite = WhiteSprite;
            renderer.color = profile.Color;
            renderer.sortingOrder = 15;
            ring.transform.position = source.transform.position;
            FloatText(source,Localization.AbilityName(abilityId),AbilityText,false,0f,true);
            float elapsed = 0f;
            while (elapsed < 0.25f)
            {
                elapsed += DeltaTime;
                ring.transform.localScale = Vector3.one * (0.3f + elapsed * 3f) * profile.Scale;
                renderer.color = new Color(renderer.color.r, renderer.color.g, renderer.color.b, 0.35f * (1f - elapsed / 0.25f));
                yield return null;
            }
            _effects.Remove(ring);
            Destroy(ring);
        }

        private void FloatNumber(CombatUnitView unit, CombatEvent e)
        {
            Color color = e.DamageType == DamageType.Physical ? PhysicalText :
                e.DamageType == DamageType.Magic ? MagicText : Color.white;
            FloatText(unit, e.Amount + (e.IsCrit ? "!" : ""), color, e.IsCrit);
        }

        private void QueueDamage(CombatUnitView unit,CombatEvent e)
        {
            if(_damageBursts.TryGetValue(unit.Uid,out DamageBurst burst))
            { burst.Amount+=e.Amount; burst.Crit|=e.IsCrit; if(e.DamageType==DamageType.True)burst.Type=DamageType.True; return; }
            burst=new DamageBurst{Unit=unit,Amount=e.Amount,Crit=e.IsCrit,Type=e.DamageType};_damageBursts[unit.Uid]=burst;StartCoroutine(FlushDamage(unit.Uid,burst));
        }

        private IEnumerator FlushDamage(int uid,DamageBurst burst)
        {
            // Gộp các đòn liên tiếp lên cùng một quân trong 0.2 s thành MỘT số: 0.05 s gần như không gộp được gì
            // nên cụm đánh nhau ra cả chục số chồng lên nhau.
            float elapsed=0;while(elapsed<.2f){elapsed+=DeltaTime;yield return null;}
            if(_damageBursts.TryGetValue(uid,out DamageBurst current)&&ReferenceEquals(current,burst))
            {
                _damageBursts.Remove(uid);var e=new CombatEvent{Amount=burst.Amount,IsCrit=burst.Crit,DamageType=burst.Type};if(burst.Unit!=null)FloatNumber(burst.Unit,e);
            }
        }

        private void FloatText(CombatUnitView unit, string value, Color color, bool large, float lift = 0f, bool ability = false)
        {
            var go = new GameObject("Float " + value);
            _effects.Add(go);
            var text = go.AddComponent<TextMesh>();
            text.text = value;
            text.fontSize = ability ? 34 : large ? 46 : 36;
            text.characterSize = 0.045f;
            text.anchor = TextAnchor.MiddleCenter;
            text.color = color;
            text.GetComponent<MeshRenderer>().sortingOrder = 60;
            // TextMesh không có Outline như uGUI: số cam trên nền cát gần như vô hình. Viền = 4 bản sao
            // tối lệch một nét phía sau; cùng font Nunito đậm với phần UI còn lại.
            Font font = FloatFont;
            if (font != null) { text.font = font; text.GetComponent<MeshRenderer>().sharedMaterial = font.material; }
            foreach (Vector2 offset in OutlineOffsets)
            {
                var edge = new GameObject("Edge").AddComponent<TextMesh>();
                edge.transform.SetParent(go.transform, false);
                edge.transform.localPosition = new Vector3(offset.x, offset.y, 0.01f);
                edge.text = value; edge.fontSize = text.fontSize; edge.characterSize = text.characterSize;
                edge.anchor = TextAnchor.MiddleCenter; edge.color = TextEdge;
                if (font != null) { edge.font = font; edge.GetComponent<MeshRenderer>().sharedMaterial = font.material; }
                edge.GetComponent<MeshRenderer>().sortingOrder = 59;
            }
            // Hai làn tách biệt để chữ không giẫm lên nhau:
            //  - tên kỹ năng: một nhãn ngay trên khối thanh máu/sao của quân, không xoay ô;
            //  - số sát thương/hồi máu: bật ra HAI BÊN thân quân, xen kẽ trái/phải và lên một bậc mỗi vòng,
            //    lệch thêm theo Uid để hai quân đứng cạnh nhau không ra đúng cùng một dòng.
            // Bản cũ cho cả hai bay từ cùng cột trên đầu quân nên "Cung Thủ Hoàng Gia" đè lên "148!".
            float topRow = layout.CellToWorld(new Cell(0, HexLayout.Rows - 1)).y;
            // FitCameraToHud chừa ~1 đơn vị trên tâm hàng trên cùng trước khi tới thanh HUD; giữ chữ dưới đó.
            float ceiling = topRow + 0.85f;
            Vector3 at;
            if (ability)
            {
                // Trên khối thanh + sao. Hàng trên cùng thì kẹp vào trần (camera đã chừa khoảng đó) chứ không lật
                // xuống chân: dưới chân là chỗ nhãn chế độ AI lật xuống (AiDecisionOverlay), hai nhãn sẽ đè nhau.
                at = unit.transform.position + Vector3.up * (0.86f + lift);
            }
            else
            {
                const int slots = 4;
                if (!_floatSlots.TryGetValue(unit.Uid, out int slot)) slot = 0;
                _floatSlots[unit.Uid] = (slot + 1) % slots;
                float side = slot % 2 == 0 ? -1f : 1f;
                // Ra ngoài bề ngang khối thanh máu (±0.37 sau UnitScale) cộng nửa bề rộng một số "236!" (~0.18), nên
                // bay lên tới đâu cũng không cắt qua thanh – bản ±0.42 đè hẳn lên thanh máu.
                at = unit.transform.position
                    + Vector3.right * side * (0.58f + (unit.Uid % 3) * 0.03f)
                    + Vector3.up * (0.02f + lift + (slot / 2) * 0.2f + (unit.Uid % 2) * 0.07f);
            }
            if (at.y > ceiling) at.y = ceiling;
            go.transform.position = at;
            StartCoroutine(FloatAndDestroy(go, ceiling));
        }

        private static readonly Vector2[] OutlineOffsets = { new Vector2(.03f, 0), new Vector2(-.03f, 0), new Vector2(0, .03f), new Vector2(0, -.03f) };
        private static Font _floatFont;
        private static Font FloatFont => _floatFont != null ? _floatFont : (_floatFont = Resources.Load<Font>(Ui.BoldFontPath));

        private static void AddStat(Dictionary<int,int> map,int uid,int amount)
        { if(uid==0)return; map[uid]=(map.TryGetValue(uid,out int old)?old:0)+Mathf.Max(0,amount); }

        private IEnumerator FloatAndDestroy(GameObject go, float ceiling = float.MaxValue)
        {
            float elapsed = 0f;
            while (elapsed < 0.6f)
            {
                elapsed += DeltaTime;
                go.transform.position += Vector3.up * DeltaTime * 0.7f;
                // Không cho chữ bay vượt mép trên của sân mà trèo lên thanh HUD.
                if (go.transform.position.y > ceiling)
                    go.transform.position = new Vector3(go.transform.position.x, ceiling, go.transform.position.z);
                yield return null;
            }
            _effects.Remove(go);
            Destroy(go);
        }

    }

    /// <summary>Presentation-only ability palette; real sprites can replace these profiles without touching rules.</summary>
    public static class TftAbilityFx
    {
        public readonly struct Profile
        {
            public readonly Color Color; public readonly float Scale; public readonly bool Heal;
            public Profile(Color color,float scale,bool heal=false){Color=color;Scale=scale;Heal=heal;}
        }
        public static Profile For(string id)
        {
            id=id??"";
            if(id.Contains("priest")||id.Contains("druid")||id.Contains("sprite")||id.Contains("treant")) return new Profile(new Color(.2f,1f,.45f,.72f),1.15f,true);
            if(id.Contains("dragon")||id.Contains("mage")||id.Contains("lich")) return new Profile(new Color(.72f,.28f,1f,.72f),1.45f);
            if(id.Contains("archer")||id.Contains("ranger")||id.Contains("gunner")) return new Profile(new Color(.2f,.8f,1f,.72f),1.1f);
            if(id.Contains("knight")||id.Contains("guard")||id.Contains("gladiator")) return new Profile(new Color(1f,.72f,.18f,.72f),1.3f);
            return new Profile(new Color(1f,.32f,.2f,.7f),1.2f);
        }
    }
}
