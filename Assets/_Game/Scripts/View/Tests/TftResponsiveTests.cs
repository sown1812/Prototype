using System.Collections;
using System.Linq;
using System.Reflection;
using Game.Logic.Tft;
using Game.View.Tft;
using NUnit.Framework;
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
            foreach (Vector2 size in new[] { new Vector2(1920,1080), new Vector2(2400,1080), new Vector2(1280,720) })
            foreach (GameLanguage language in new[] { GameLanguage.Vietnamese, GameLanguage.English })
            {
                BuildViewport(size); Localization.SetLanguage(language, false);
                var host = new GameObject("TFT screens"); host.transform.SetParent(_viewport, false);
                var menu = host.AddComponent<TftMenuScreen>(); menu.Build(_viewport, () => { });
                var pause = host.AddComponent<TftPauseScreen>(); pause.Build(_viewport, () => { }, () => { }); pause.Show(true);
                var hud = host.AddComponent<TftMatchHud>(); hud.Build(_viewport, () => { }, _ => { }, () => { }, () => { }, () => { }, () => { }); hud.SetMode(true,true,false);
                Canvas.ForceUpdateCanvases(); yield return null; Canvas.ForceUpdateCanvases();

                AssertInside("menu", _viewport.Find("TftMenuScreen/MenuPanel") as RectTransform);
                AssertInside("settings", _viewport.Find("TftMenuScreen/TftSettings/SettingsPanel") as RectTransform);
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
