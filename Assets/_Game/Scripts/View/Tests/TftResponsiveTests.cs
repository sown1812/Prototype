using System.Collections;
using System.Linq;
using System.Reflection;
using Game.Data;
using Game.Logic.Tft;
using Game.View.Tft;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Game.View.Tests
{
    /// <summary>C9.6 regression coverage for TFT screen bounds and live VI/EN switching.</summary>
    public sealed class TftResponsiveTests
    {
        private GameObject _root;
        private RectTransform _viewport;
        private GameLanguage _language;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            yield return new EnterPlayMode();
            _language = Localization.Language;
            _root = new GameObject("TFT responsive test", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            _root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            ScreenLayout.Override = null; ScreenLayout.PortraitOverride = null;
            Localization.SetLanguage(_language, false);
            Object.DestroyImmediate(_root);
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator MenuGuidePauseAndHudStayInsideLandscapeSafeArea()
        {
            foreach (Vector2 size in new[] { new Vector2(1920,1080), new Vector2(2400,1080), new Vector2(1280,720), new Vector2(2048,1536), new Vector2(1600,720) })
            foreach (GameLanguage language in new[] { GameLanguage.Vietnamese, GameLanguage.English })
            {
                BuildViewport(size); Localization.SetLanguage(language, false);
                var host = new GameObject("TFT screens"); host.transform.SetParent(_viewport, false);
                var menu = host.AddComponent<TftMenuScreen>(); menu.Build(_viewport, () => { });
                var pause = host.AddComponent<TftPauseScreen>(); pause.Build(_viewport, () => { }, () => { }); pause.Show(true);
                var hud = host.AddComponent<TftMatchHud>(); hud.Build(_viewport, () => { }, _ => { }, () => { }, () => { }, () => { }, () => { }); hud.SetMode(true,true,false);
                Canvas.ForceUpdateCanvases(); yield return null; Canvas.ForceUpdateCanvases();

                AssertInside("menu", _viewport.Find("TftMenuScreen/MenuPanel") as RectTransform);
                // TftSettings treo NGANG HÀNG với TftMenuScreen, không còn nằm trong nó: màn Tạm dừng giữa
                // ván phải mở được bảng Cài đặt trong khi gốc trang chủ đã tắt (UI_ROADMAP S11).
                AssertInside("settings", _viewport.Find("TftSettings/SettingsPanel") as RectTransform);
                AssertInside("pause", _viewport.Find("TftPause/PausePanel") as RectTransform);
                AssertInside("top HUD", _viewport.Find("TftMatchHud/TopHud") as RectTransform);
                AssertInside("players", _viewport.Find("TftMatchHud/PlayerList") as RectTransform);

                Button(_viewport, "Guide").onClick.Invoke(); Canvas.ForceUpdateCanvases();
                AssertInside("guide", _viewport.Find("TftMenuScreen/TftGuide/GuidePanel") as RectTransform);
                foreach (Text text in _viewport.GetComponentsInChildren<Text>(true).Where(x => x.gameObject.activeInHierarchy && x.GetComponentInParent<Button>() != null))
                    Assert.That(text.preferredWidth, Is.LessThanOrEqualTo(text.rectTransform.rect.width + 4), $"Button text overflow: {text.text} at {size} {language}");

                Object.DestroyImmediate(host); Object.DestroyImmediate(_viewport.gameObject); _viewport=null;
            }
        }

        /// <summary>
        /// C9.6: các vùng chính của màn chuẩn bị không tràn mép và không chồng lên nhau ở cả ba kích thước.
        /// Dựng bằng <see cref="TftMatch"/> seed cố định, không dùng dữ liệu giả.
        /// </summary>
        [UnityTest]
        public IEnumerator PrepRegionsStayInsideAndDoNotOverlap()
        {
            // TftPrepController tự tìm Canvas gốc và dựng HUD dưới đó, nên không dùng được viewport con
            // như các màn khác: phải cho nó một Canvas World Space đúng cỡ màn cần kiểm.
            _root.SetActive(false);
            try
            {
                foreach (Vector2 size in new[] { new Vector2(1920,1080), new Vector2(2400,1080), new Vector2(1280,720), new Vector2(2048,1536), new Vector2(1600,720) })
                foreach (GameLanguage language in new[] { GameLanguage.Vietnamese, GameLanguage.English })
                {
                    Localization.SetLanguage(language, false);
                    ScreenLayout.PortraitOverride = false; ScreenLayout.Override = size.x <= 1600;

                    var canvasGo = new GameObject("Prep canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
                    var canvas = canvasGo.GetComponent<Canvas>();
                    canvas.renderMode = RenderMode.WorldSpace;
                    RectTransform screen = (RectTransform)canvasGo.transform;
                    // Canvas thật dùng ScaleWithScreenSize (tham chiếu 1920×1080, match 0.5), nên kích thước
                    // *logic* mới là thứ bố cục nhìn thấy: màn 16:9 luôn ra 1920×1080, màn rộng hơn thì thấp hơn.
                    screen.sizeDelta = LogicalCanvasSize(size);

                    var match = new TftMatch(new TftMatchSettings { BotCount = 7 }, 20261101);
                    var shop = match.ShopFor(0);
                    shop.BuyXp();
                    for (int slot = 0; slot < TftRules.ShopSize; slot++) shop.Buy(slot);

                    // Nạp trước khi rig tồn tại, xem TftPreviewTests.Build: Awake chạy ngay trong constructor
                    // và database [SerializeField] là null khi component sinh ra bằng AddComponent.
                    TftArt.Database = AssetDatabase.LoadAssetAtPath<TftDatabase>("Assets/_Game/Data/Tft/Resources/TftDatabase.asset");
                    var rig = new GameObject("Prep rig", typeof(HexLayout), typeof(TftBoardView), typeof(TftPrepController));
                    var hud = rig.AddComponent<TftMatchHud>();
                    hud.Build(screen, () => { }, _ => { }, () => { }, () => { }, () => { }, () => { });
                    hud.SetMode(true, true, false);
                    hud.Refresh(match, true, 0, -1, 0, 0, p => p.Hp);
                    var prep = rig.GetComponent<TftPrepController>();
                    prep.Bind(match.PlayerById(0), shop);
                    prep.SetVisible(true);
                    Canvas.ForceUpdateCanvases(); yield return null; Canvas.ForceUpdateCanvases();

                    string where = $"{size.x}x{size.y} {language}";
                    var regions = new (string Label, RectTransform Rect)[]
                    {
                        ("shop bar", Find(screen, "ShopBar")),
                        ("trait panel", Find(screen, "TraitPanel")),
                        ("item bench", Find(screen, "ItemBench")),
                        ("top HUD", Find(screen, "TopHud")),
                        ("players", Find(screen, "PlayerList")),
                    };
                    foreach (var region in regions)
                    {
                        Assert.That(region.Rect, Is.Not.Null, region.Label + " " + where);
                        AssertInsideOf(screen, region.Label + " " + where, region.Rect);
                    }

                    // Năm vùng này rời nhau theo thiết kế ở mọi kích thước, nên duyệt ĐỦ MỌI CẶP.
                    // Bản trước chỉ kiểm 2 cặp đã chọn sẵn nên bỏ lọt "economy" đè "trait panel" ở cả ba cỡ.
                    for (int a = 0; a < regions.Length; a++)
                    for (int b = a + 1; b < regions.Length; b++)
                        AssertNoOverlap(screen, regions[a].Label, regions[b].Label, regions, where);

                    // Nút thao tác phải nằm trong thanh cửa hàng và không đè nhau hay đè lên thẻ tướng.
                    RectTransform bar = regions.First(r => r.Label == "shop bar").Rect;
                    foreach (string button in new[] { "Reroll", "BuyXp", "Lock" })
                    {
                        RectTransform rect = Find(screen, button);
                        Assert.That(rect, Is.Not.Null, button + " " + where);
                        AssertInsideOf(bar, button + " trong thanh cửa hàng " + where, rect);
                        AssertSeparate(bar, button, rect, "Shop_4", Find(screen, "Shop_4"), where);
                    }
                    AssertSeparate(bar, "BuyXp", Find(screen, "BuyXp"), "Lock", Find(screen, "Lock"), where);

                    // Trong một thẻ cửa hàng, ba dòng chữ phải nằm rời nhau và không tràn khỏi thẻ.
                    RectTransform card = Find(screen, "Shop_0");
                    Assert.That(card, Is.Not.Null, "Shop_0 " + where);
                    // Dòng chữ tộc/hệ đã bỏ khỏi thẻ (sàn chữ 16 px, U0) – tên tướng dùng chỗ đó cho 2 dòng.
                    RectTransform cardName = Find(card, "Name"), cardCost = Find(card, "Cost"), trait0 = Find(card, "Trait0"), trait1 = Find(card, "Trait1");
                    foreach (var part in new[] { ("Name", cardName), ("Cost", cardCost), ("Trait0", trait0), ("Trait1", trait1) })
                        AssertInsideOf(card, "thẻ cửa hàng · " + part.Item1 + " " + where, part.Item2);
                    AssertSeparate(card, "Name", cardName, "Cost", cardCost, where);
                    AssertSeparate(card, "Cost", cardCost, "Trait0", trait0, where);
                    AssertSeparate(card, "Cost", cardCost, "Trait1", trait1, where);

                    // Kinh tế nằm trong thanh cửa hàng (UI_ROADMAP S4): cột phải không đè thẻ tướng hay nút Khoá,
                    // số vàng ≠ dòng lãi suất, dòng tỉ lệ cửa hàng không bị cắt; cột trái: dòng cấp ≠ nút Đổi tướng.
                    RectTransform economy = Find(screen, "Economy");
                    Assert.That(economy, Is.Not.Null, "economy " + where);
                    AssertInsideOf(bar, "bảng kinh tế trong thanh cửa hàng " + where, economy);
                    AssertSeparate(bar, "Economy", economy, "Shop_4", Find(screen, "Shop_4"), where);
                    AssertSeparate(bar, "Economy", economy, "Lock", Find(screen, "Lock"), where);
                    AssertSeparate(economy, "Gold", Find(economy, "Gold"), "Interest", Find(economy, "Interest"), where);
                    AssertInsideOf(economy, "bảng kinh tế · ShopOdds " + where, Find(economy, "ShopOdds"));
                    RectTransform level = Find(bar, "Level");
                    AssertInsideOf(bar, "dòng cấp " + where, level);
                    AssertSeparate(bar, "Level", level, "Reroll", Find(screen, "Reroll"), where);
                    AssertSeparate(bar, "Level", level, "Shop_0", Find(screen, "Shop_0"), where);

                    Object.DestroyImmediate(rig);
                    Object.DestroyImmediate(canvasGo);
                }
            }
            finally { _root.SetActive(true); }
        }

        private static void AssertNoOverlap(RectTransform screen, string a, string b, (string Label, RectTransform Rect)[] regions, string where)
        {
            RectTransform ra = regions.First(r => r.Label == a).Rect, rb = regions.First(r => r.Label == b).Rect;
            if (ra == null || rb == null) return;
            Rect x = Bounds(screen, ra), y = Bounds(screen, rb);
            bool overlap = x.xMin < y.xMax - 1 && y.xMin < x.xMax - 1 && x.yMin < y.yMax - 1 && y.yMin < x.yMax - 1;
            Assert.That(overlap, Is.False, $"{a} chồng lên {b} ở {where}: {x} vs {y}");
        }

        private static void AssertInsideOf(RectTransform screen, string label, RectTransform rect)
        {
            Rect bounds = Bounds(screen, rect);
            Assert.That(bounds.xMin, Is.GreaterThanOrEqualTo(screen.rect.xMin - 1), label + " left");
            Assert.That(bounds.xMax, Is.LessThanOrEqualTo(screen.rect.xMax + 1), label + " right");
            Assert.That(bounds.yMin, Is.GreaterThanOrEqualTo(screen.rect.yMin - 1), label + " bottom");
            Assert.That(bounds.yMax, Is.LessThanOrEqualTo(screen.rect.yMax + 1), label + " top");
        }

        private static RectTransform Find(RectTransform root, string name) =>
            root == null ? null : root.GetComponentsInChildren<RectTransform>(true).FirstOrDefault(r => r.name == name);

        /// <summary>Hai ô chữ nhật phải rời nhau (cho phép chạm mép 1 px).</summary>
        private static void AssertSeparate(RectTransform space, string a, RectTransform ra, string b, RectTransform rb, string where)
        {
            Assert.That(ra, Is.Not.Null, a + " " + where);
            Assert.That(rb, Is.Not.Null, b + " " + where);
            Rect x = Bounds(space, ra), y = Bounds(space, rb);
            bool overlap = x.xMin < y.xMax - 1 && y.xMin < x.xMax - 1 && x.yMin < y.yMax - 1 && y.yMin < x.yMax - 1;
            Assert.That(overlap, Is.False, $"{a} đè lên {b} ở {where}: {x} vs {y}");
        }

        /// <summary>
        /// Kích thước logic của canvas thật: CanvasScaler ScaleWithScreenSize, tham chiếu 1920×1080, match 0.5
        /// → hệ số = (w/1920)^0.5 · (h/1080)^0.5, bố cục làm việc trên <c>màn / hệ số</c>.
        /// </summary>
        private static Vector2 LogicalCanvasSize(Vector2 screen)
        {
            float scale = Mathf.Pow(screen.x / 1920f, 0.5f) * Mathf.Pow(screen.y / 1080f, 0.5f);
            return scale <= 0 ? screen : screen / scale;
        }

        [Test]
        public void EveryTftCatalogEntryHasVietnameseAndEnglishText()
        {
            foreach (GameLanguage language in new[] { GameLanguage.Vietnamese, GameLanguage.English })
            {
                Localization.SetLanguage(language, false);
                foreach (ChampionDef d in TftCatalog.Default.Champions) AssertLocalized("champ."+d.Id, language);
                foreach (TraitDef d in TftCatalog.Default.Traits) { AssertLocalized("trait."+d.Id, language); AssertLocalized("trait."+d.Id+".description", language); }
                foreach (ItemDef d in TftCatalog.Default.Items) { AssertLocalized("item."+d.Id, language); AssertLocalized("item."+d.Id+".description", language); }
                foreach (CreepDef d in TftCatalog.Default.Creeps) AssertLocalized("creep."+d.Id, language);
            }
        }

        [Test]
        public void TftViewContainsNoLegacyOnGuiMethods()
        {
            var offenders = typeof(TftMenuScreen).Assembly.GetTypes()
                .Where(t => t.Namespace == "Game.View.Tft" && t.GetMethod("OnGUI", BindingFlags.Instance|BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.DeclaredOnly) != null)
                .Select(t => t.FullName).ToArray();
            Assert.That(offenders, Is.Empty, "Replace legacy OnGUI in: " + string.Join(", ", offenders));
        }

        [Test]
        public void OfflineSavePolicyHashIsStableSha256()
        {
            Assert.That(TftOfflineSave.PolicyHash("abc"), Is.EqualTo("ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad"));
            Assert.That(TftOfflineSave.PolicyHash(""), Is.Empty);
        }

        private void BuildViewport(Vector2 size)
        {
            ScreenLayout.PortraitOverride=false; ScreenLayout.Override=size.x<=1600;
            _viewport=Ui.Rect("Viewport",_root.transform).Place(.5f,.5f,Vector2.zero,size);
        }

        private void AssertInside(string label, RectTransform rect)
        {
            Assert.That(rect,Is.Not.Null,label); Rect bounds=Bounds(_viewport,rect);
            Assert.That(bounds.xMin,Is.GreaterThanOrEqualTo(_viewport.rect.xMin-1),label+" left");
            Assert.That(bounds.xMax,Is.LessThanOrEqualTo(_viewport.rect.xMax+1),label+" right");
            Assert.That(bounds.yMin,Is.GreaterThanOrEqualTo(_viewport.rect.yMin-1),label+" bottom");
            Assert.That(bounds.yMax,Is.LessThanOrEqualTo(_viewport.rect.yMax+1),label+" top");
        }

        private static Rect Bounds(RectTransform parent,RectTransform rect)
        {
            var corners=new Vector3[4];rect.GetWorldCorners(corners);Vector2 min=parent.InverseTransformPoint(corners[0]),max=min;
            foreach(Vector3 corner in corners){Vector2 point=parent.InverseTransformPoint(corner);min=Vector2.Min(min,point);max=Vector2.Max(max,point);} return Rect.MinMaxRect(min.x,min.y,max.x,max.y);
        }
        private static Button Button(Component root,string name)=>root.GetComponentsInChildren<Button>(true).Single(b=>b.name==name);
        private static void AssertLocalized(string key,GameLanguage language)=>Assert.That(Localization.Get(key),Is.Not.EqualTo(key),key+" missing "+language);
    }
}
