using System.Collections;
using System.Linq;
using Game.Data;
using Game.Logic;
using Game.Net;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Game.View.Tests
{
    public sealed class SelectionBubbleTests
    {
        private GameObject _root;
        private GameLanguage _language;

        private sealed class Fixture
        {
            public RectTransform Viewport;
            public PrepController Prep;
            public GameLoop Loop;
        }

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            yield return new EnterPlayMode();
            _language = Localization.Language;
            Localization.SetLanguage(GameLanguage.Vietnamese, false);
            _root = new GameObject("Selection preview", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            _root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            ScreenLayout.Override = null;
            ScreenLayout.PortraitOverride = null;
            Localization.SetLanguage(_language, false);
            Object.DestroyImmediate(_root);
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator BubbleStaysInsideThePlayAreaForEveryRowAndScreenShape()
        {
            foreach (var size in new[] { new Vector2(1920, 1080), new Vector2(1600, 840), new Vector2(900, 1600), new Vector2(900, 1950) })
            {
                var fixture = Build(size);
                Canvas.ForceUpdateCanvases();
                var roll = Bounds(fixture.Viewport, (RectTransform)fixture.Prep.transform.Find("ActionBar/Reroll"));
                var ready = Bounds(fixture.Viewport, (RectTransform)fixture.Prep.transform.Find("ActionBar/Ready"));
                Assert.That(roll.Overlaps(ready), Is.False, "Primary actions overlap at " + size);
                foreach (string slot in new[] { "Board0", "Board4", "Shop0", "Shop4", "Food0", "Food1" })
                {
                    var bounds = Bounds(fixture.Viewport, (RectTransform)fixture.Prep.transform.Find(slot));
                    Assert.That(bounds.xMin, Is.GreaterThanOrEqualTo(fixture.Viewport.rect.xMin + 8), slot);
                    Assert.That(bounds.xMax, Is.LessThanOrEqualTo(fixture.Viewport.rect.xMax - 8), slot);
                    Assert.That(bounds.Overlaps(roll) || bounds.Overlaps(ready), Is.False, slot + " covers a primary action");
                }
                foreach (var language in new[] { GameLanguage.Vietnamese, GameLanguage.English })
                {
                    Localization.SetLanguage(language, false);
                    foreach (string name in new[] { "Board0", "Board4", "Shop0", "Shop4", "Food0", "Food1" })
                    {
                        fixture.Prep.Show();
                        Click(fixture.Prep, name);
                        yield return null;
                        Canvas.ForceUpdateCanvases();
                        var bubble = fixture.Prep.GetComponentInChildren<SelectionBubble>();
                        Assert.That(bubble, Is.Not.Null, name + " " + size);
                        var rect = Bounds(fixture.Viewport, (RectTransform)bubble.transform);
                        var target = Bounds(fixture.Viewport, (RectTransform)fixture.Prep.transform.Find(name));
                        var footer = Bounds(fixture.Viewport, (RectTransform)fixture.Prep.transform.Find("ActionBar"));
                        float topInset = PlayfieldUi.TopInset;
                        Assert.That(rect.xMin, Is.GreaterThanOrEqualTo(fixture.Viewport.rect.xMin + 17), name);
                        Assert.That(rect.xMax, Is.LessThanOrEqualTo(fixture.Viewport.rect.xMax - 17), name);
                        Assert.That(rect.yMin, Is.GreaterThanOrEqualTo(footer.yMax + 15), name);
                        Assert.That(rect.yMax, Is.LessThanOrEqualTo(fixture.Viewport.rect.yMax - topInset + 1), name);
                        Assert.That(rect.Overlaps(target), Is.False, name + " covers its selected item at " + size);
                        foreach (var text in bubble.GetComponentsInChildren<Text>())
                            Assert.That(text.preferredHeight, Is.LessThanOrEqualTo(text.rectTransform.rect.height + 1), text.name + " " + language);
                        Assert.That(bubble.GetComponent<CanvasGroup>().blocksRaycasts, Is.False);
                        Assert.That(bubble.GetComponentsInChildren<Graphic>().All(g => !g.raycastTarget), Is.True);
                        var pointer = bubble.GetComponentInChildren<BubblePointer>();
                        Assert.That(pointer.canvasRenderer.GetMesh().vertexCount, Is.GreaterThanOrEqualTo(3), "Bubble pointer must render");
                    }
                }
                Object.DestroyImmediate(fixture.Viewport.gameObject);
            }
        }

        [UnityTest]
        public IEnumerator SelectionDismissesAfterBuyingTogglingBackgroundTapAndDragging()
        {
            var fixture = Build(new Vector2(1600, 840));
            var prep = fixture.Prep;
            fixture.Loop.Player.Board[0] = null;
            prep.Show();
            var bubble = prep.GetComponentInChildren<SelectionBubble>(true);
            Assert.That(bubble.gameObject.activeSelf, Is.False);
            Click(prep, "Shop0");
            Assert.That(bubble.gameObject.activeSelf, Is.True);
            Click(prep, "Shop0");
            Assert.That(bubble.gameObject.activeSelf, Is.False);
            Click(prep, "Shop0");
            Click(prep, "Board0");
            Assert.That(fixture.Loop.Player.Board[0].Def.Id, Is.EqualTo("ant"));
            Assert.That(bubble.gameObject.activeSelf, Is.False);
            Click(prep, "Board0");
            Localization.SetLanguage(GameLanguage.English, false);
            Assert.That(bubble.GetComponentsInChildren<Text>().Single(t => t.name == "Name").text, Is.EqualTo("Ant"));
            Click(prep, "SelectionDismiss");
            Assert.That(bubble.gameObject.activeSelf, Is.False);
            Click(prep, "Shop1");
            var events = new GameObject("Events", typeof(EventSystem));
            events.transform.SetParent(_root.transform);
            var pointer = new PointerEventData(events.GetComponent<EventSystem>()) { position = new Vector2(300, 300) };
            var source = prep.transform.Find("Shop1").gameObject;
            ExecuteEvents.Execute(source, pointer, ExecuteEvents.beginDragHandler);
            Assert.That(bubble.gameObject.activeSelf, Is.False);
            ExecuteEvents.Execute(source, pointer, ExecuteEvents.endDragHandler);
            prep.Hide();
            prep.Show();
            Assert.That(bubble.gameObject.activeSelf, Is.False);
            yield return null;
        }

        private Fixture Build(Vector2 size)
        {
            ScreenLayout.PortraitOverride = size.y > size.x;
            ScreenLayout.Override = size.y > size.x || size.x < 1800;
            var viewport = Ui.Rect("Viewport", _root.transform).Place(0.5f, 0.5f, Vector2.zero, size);
            var db = AssetDatabase.LoadAssetAtPath<UnitDatabase>("Assets/_Game/Data/UnitDatabase.asset");
            var skin = AssetDatabase.LoadAssetAtPath<UiSkin>("Assets/_Game/Data/UiSkin.asset");
            var abilities = AbilityRegistry.CreateDefault();
            var loop = new GameLoop(db.ToDefs(), new SeededRandom(6), abilities);
            loop.StartGame();
            loop.Player.Round = 9;
            string[] shopIds = { "ant", "dragon", "phoenix", "goldenturtle", "jaderabbit" };
            string[] boardIds = { "tiger", "dog", "otter", "cat", "buffalo" };
            for (int i = 0; i < loop.Player.Shop.Length; i++) loop.Player.Shop[i] = db.Find(shopIds[i]).ToDef();
            for (int i = 0; i < loop.Player.Board.Length; i++) loop.Player.Board[i] = new UnitInstance(db.Find(boardIds[i]).ToDef());
            loop.Player.FoodShop[0] = FoodCatalog.All.Single(f => f.Id == "chocolate");
            loop.Player.FoodShop[1] = FoodCatalog.All.Single(f => f.Id == "salad");
            var hud = HudView.Create(viewport, skin);
            var prep = PrepController.Create(viewport, loop.Shop, db, abilities, hud, skin);
            hud.transform.SetAsLastSibling();
            PlayerTableView.Create(viewport).SetPlayers(new[] {
                new PlayerSummaryDto { id = "self", name = "Sơn", hp = 8, wins = 4, connected = true },
                new PlayerSummaryDto { id = "bot0", name = "Bot Tý", hp = 6, wins = 3, isBot = true, ready = true },
                new PlayerSummaryDto { id = "bot1", name = "Bot Sửu", hp = 5, wins = 2, isBot = true },
                new PlayerSummaryDto { id = "bot2", name = "Bot Dần", hp = 3, wins = 1, isBot = true }
            }, "self");
            LanguageSelector.Create(viewport, skin);
            prep.Show(30);
            return new Fixture { Viewport = viewport, Prep = prep, Loop = loop };
        }

        private static void Click(Component root, string name)
            => root.GetComponentsInChildren<Button>(true).Single(b => b.name == name).onClick.Invoke();

        private static Rect Bounds(RectTransform parent, RectTransform rect)
        {
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            Vector2 min = parent.InverseTransformPoint(corners[0]);
            Vector2 max = min;
            foreach (var corner in corners)
            {
                Vector2 point = parent.InverseTransformPoint(corner);
                min = Vector2.Min(min, point);
                max = Vector2.Max(max, point);
            }
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        [UnityTest, Explicit, Timeout(180000)]
        public IEnumerator RenderSelectionScreens()
        {
            foreach (var size in new[] { new Vector2(1920, 1080), new Vector2(1600, 840), new Vector2(900, 1600), new Vector2(900, 1950) })
            {
                var fixture = Build(size);
                yield return Capture((int)size.x, (int)size.y, "idle");
                foreach (string name in new[] { "Shop1", "Board0", "Food0" })
                {
                    fixture.Prep.Show();
                    Click(fixture.Prep, name);
                    yield return Capture((int)size.x, (int)size.y, name);
                }
                Localization.SetLanguage(GameLanguage.English, false);
                fixture.Prep.Show();
                Click(fixture.Prep, "Shop4");
                yield return Capture((int)size.x, (int)size.y, "english-Shop4");
                Localization.SetLanguage(GameLanguage.Vietnamese, false);
                Object.DestroyImmediate(fixture.Viewport.gameObject);
            }
        }

        private IEnumerator Capture(int width, int height, string name)
        {
            var canvas = _root.GetComponent<Canvas>();
            var scaler = _root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            scaler.scaleFactor = canvas.scaleFactor = 1;
            var cameraRoot = new GameObject("Selection capture", typeof(Camera));
            var camera = cameraRoot.GetComponent<Camera>();
            camera.orthographic = true;
            camera.transform.position = new Vector3(0, 0, -10);
            var target = new RenderTexture(width, height, 24);
            var previous = RenderTexture.active;
            camera.targetTexture = target;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 5;
            try
            {
                foreach (var text in _root.GetComponentsInChildren<Text>()) text.SetAllDirty();
                yield return null;
                Canvas.ForceUpdateCanvases();
                yield return null;
                camera.Render();
                RenderTexture.active = target;
                var texture = new Texture2D(width, height, TextureFormat.RGB24, false);
                texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                texture.Apply();
                var folder = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "../.utmp/selection-previews"));
                System.IO.Directory.CreateDirectory(folder);
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(folder, width + "x" + height + "-" + name + ".png"), texture.EncodeToPNG());
                Object.DestroyImmediate(texture);
            }
            finally
            {
                RenderTexture.active = previous;
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.worldCamera = null;
                camera.targetTexture = null;
                target.Release();
                Object.DestroyImmediate(target);
                Object.DestroyImmediate(cameraRoot);
            }
        }
    }
}
