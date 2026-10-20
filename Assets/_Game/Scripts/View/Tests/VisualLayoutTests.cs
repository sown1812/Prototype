using System.Collections;
using System.Linq;
using Game.Data;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.TestTools;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Game.View.Tests
{
    public sealed class VisualLayoutTests
    {
        private GameObject _root;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            yield return new EnterPlayMode();
            _root = new GameObject("Visual layout", typeof(RectTransform), typeof(Canvas));
            _root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Object.DestroyImmediate(_root);
            yield return new ExitPlayMode();
        }

        [Test]
        public void SceneryKeepsEqualTexelDensityAfterViewportResize()
        {
            var texture = new Texture2D(64, 64);
            var sprite = Sprite.Create(texture, new Rect(8, 16, 40, 20), Vector2.one * 0.5f);
            var background = Ui.Background("Scenery", _root.transform, sprite, Color.black);
            try
            {
                foreach (var size in new[] { new Vector2(1920, 1080), new Vector2(1280, 800),
                    new Vector2(1024, 768), new Vector2(2560, 1080) })
                {
                    background.rectTransform.Place(0.5f, 0.5f, Vector2.zero, size);
                    Canvas.ForceUpdateCanvases();
                    var mesh = background.canvasRenderer.GetMesh();
                    Assert.That(mesh.vertexCount, Is.GreaterThanOrEqualTo(4));
                    var uv = mesh.uv;
                    float width = uv.Max(p => p.x) - uv.Min(p => p.x);
                    float height = uv.Max(p => p.y) - uv.Min(p => p.y);
                    Assert.That(width / size.x, Is.EqualTo(height / size.y).Within(0.000001f), size.ToString());
                    Assert.That(uv.All(p => p.x >= 8f / 64 - 0.0001f && p.x <= 48f / 64 + 0.0001f
                        && p.y >= 16f / 64 - 0.0001f && p.y <= 36f / 64 + 0.0001f), Is.True);
                }
                Assert.That(background.raycastTarget, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(background.gameObject);
                Object.DestroyImmediate(sprite);
                Object.DestroyImmediate(texture);
            }
        }

        [Test]
        public void EveryPortraitHasRoomForMetadataIdleAndStatBadges()
        {
            var database = AssetDatabase.LoadAssetAtPath<UnitDatabase>("Assets/_Game/Data/UnitDatabase.asset");
            var skin = AssetDatabase.LoadAssetAtPath<UiSkin>("Assets/_Game/Data/UiSkin.asset");
            var view = UnitView.Create(_root.transform, skin);
            foreach (var data in database.units)
            {
                view.Set(data.ToDef(), data.attack, data.health, data);
                view.SetLevel(2, 1);
                // Kiểu SAP: cấp ở trên đầu, hai huy hiệu chỉ số dưới tâm ảnh và không chồng nhau.
                var body = (RectTransform)view.transform.Find("Body");
                var level = (RectTransform)view.transform.Find("MetaPlate");
                var atk = (RectTransform)view.transform.Find("Atk");
                var hp = (RectTransform)view.transform.Find("Hp");
                float levelBottom = level.anchoredPosition.y + 85 + level.rect.yMin;
                float statTop = atk.anchoredPosition.y - 85 + atk.rect.yMax;
                Assert.That(level.gameObject.activeSelf, Is.True, data.id + " level");
                Assert.That(levelBottom, Is.GreaterThan(body.anchoredPosition.y + body.rect.yMax - 20), data.id + " level above head");
                Assert.That(statTop, Is.LessThan(body.anchoredPosition.y), data.id + " stats under portrait centre");
                Assert.That(atk.anchoredPosition.x + atk.rect.xMax, Is.LessThanOrEqualTo(hp.anchoredPosition.x + hp.rect.xMin), data.id + " badges overlap");
                Assert.That(view.GetComponentsInChildren<Graphic>().Where(g => g.name == "Icon" || g.name == "Body")
                    .All(g => !g.raycastTarget), Is.True);
            }
        }

        [Test]
        public void PortraitCanSwitchBetweenArtAndRoundedFallbackWithoutLosingItsShape()
        {
            var database = AssetDatabase.LoadAssetAtPath<UnitDatabase>("Assets/_Game/Data/UnitDatabase.asset");
            var view = UnitView.Create(_root.transform, null);
            var body = view.transform.Find("Body").GetComponent<Image>();
            var ant = database.Find("ant");
            var dragon = database.Find("dragon");
            view.Set(ant.ToDef(), ant.attack, ant.health, ant);
            Assert.That(body.sprite, Is.SameAs(ant.sprite));
            // Request the fallback explicitly now that every unit has a portrait.
            view.Set(dragon.ToDef(), dragon.attack, dragon.health, null);
            Assert.That(body.sprite, Is.Not.Null);
            Assert.That(body.sprite.border.sqrMagnitude, Is.GreaterThan(0));
            Assert.That(body.type, Is.EqualTo(Image.Type.Sliced));
            Assert.That(body.color.a, Is.EqualTo(1));
            view.Set(ant.ToDef(), ant.attack, ant.health, ant);
            Assert.That(body.sprite, Is.SameAs(ant.sprite));
            Assert.That(body.type, Is.EqualTo(Image.Type.Simple));
        }

        [UnityTest]
        public IEnumerator HudAndLanguageCaptionsStillRenderAtSmallCanvasScales()
        {
            var skin = AssetDatabase.LoadAssetAtPath<UiSkin>("Assets/_Game/Data/UiSkin.asset");
            HudView.Create((RectTransform)_root.transform, skin);
            LanguageSelector.Create((RectTransform)_root.transform, skin);
            var canvas = _root.GetComponent<Canvas>();
            foreach (float scale in new[] { 1f, 1280f / 1920, 1024f / 1920 })
            {
                canvas.scaleFactor = scale;
                foreach (var text in _root.GetComponentsInChildren<Text>()) text.SetAllDirty();
                yield return null;
                Canvas.ForceUpdateCanvases();
                foreach (var caption in _root.GetComponentsInChildren<Text>().Where(t => t.name == "Caption" || t.name == "Language"))
                    Assert.That(caption.canvasRenderer.GetMesh().vertexCount, Is.GreaterThan(0), caption.text + " at scale " + scale);
            }
        }
    }
}
