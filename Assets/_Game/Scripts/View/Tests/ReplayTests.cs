using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Game.Data;
using Game.Logic;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.TestTools;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace Game.View.Tests
{
    public sealed class ReplayTests
    {
        private GameObject _root;
        private UnitDatabase _db;
        private UiSkin _skin;
        private AbilityRegistry _abilities;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            yield return new EnterPlayMode();
            _root = new GameObject("Replay test", typeof(RectTransform));
            _root.GetComponent<RectTransform>().sizeDelta = new Vector2(1920, 1080);
            _root.AddComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = _root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            _db = AssetDatabase.LoadAssetAtPath<UnitDatabase>("Assets/_Game/Data/UnitDatabase.asset");
            _skin = AssetDatabase.LoadAssetAtPath<UiSkin>("Assets/_Game/Data/UiSkin.asset");
            _abilities = AbilityRegistry.CreateDefault();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Object.DestroyImmediate(_root);
            Localization.SetLanguage(GameLanguage.Vietnamese, false);
            yield return new ExitPlayMode();
        }

        [Test]
        public void ZodiacLabelAndTierSixRefreshInBothLanguages()
        {
            var view = UnitView.Create(_root.transform, _skin);
            var dragon = _db.Find("dragon");
            view.Set(dragon.ToDef(), 9, 9, dragon);
            Assert.That(view.GetComponentsInChildren<Text>().Any(t => t.text == "T6"), Is.True);
            foreach (var language in new[] {GameLanguage.Vietnamese, GameLanguage.English})
            {
                Localization.SetLanguage(language, false);
                var label = view.GetComponentsInChildren<Text>().Single(t => t.name == "Zodiac");
                Assert.That(label.text, Is.EqualTo(Localization.Get("zodiac")));
                Assert.That(label.preferredHeight, Is.LessThanOrEqualTo(label.rectTransform.rect.height));
            }
            var toad = _db.Find("toad");
            view.Set(toad.ToDef(), 1, 1, toad);
            Assert.That(view.GetComponentsInChildren<Text>().Any(t => t.name == "Zodiac"), Is.False);
        }

        [Test]
        public void ShowDisplaysStartTurnActivationsWithoutReapplyingThem()
        {
            var loop = new GameLoop(_db.ToDefs(), new SeededRandom(22), _abilities);
            loop.StartGame();
            loop.Player.Board[2] = new UnitInstance(_db.Find("rooster").ToDef());
            loop.Shop.StartRound();
            var gold = loop.Player.Gold;
            var hud = HudView.Create((RectTransform)_root.transform, _skin);
            var prep = PrepController.Create((RectTransform)_root.transform, loop, _db, _abilities, hud, _skin, 0);
            prep.Show();
            Assert.That(prep.GetComponentsInChildren<Text>().Any(t => t.name == "Float" && t.text == Localization.Get("ability")), Is.True);
            Assert.That(loop.Player.Gold, Is.EqualTo(gold));
        }

        [UnityTest]
        public IEnumerator PrepDiscardsTransientEffectsBeforeTheNextRound()
        {
            var loop = new GameLoop(_db.ToDefs(), new SeededRandom(10), _abilities);
            loop.StartGame();
            loop.Player.Board[0] = new UnitInstance(_db.Find("ant").ToDef(), 2, 2, 1);
            loop.Player.Shop[0] = _db.Find("ant").ToDef();
            Assert.That(loop.Shop.Buy(0, 0), Is.EqualTo(ShopResult.Ok));
            var hud = HudView.Create((RectTransform)_root.transform, _skin);
            var prep = PrepController.Create((RectTransform)_root.transform, loop, _db, _abilities, hud, _skin, 0);
            prep.Show();
            Assert.That(prep.GetComponentsInChildren<FxTransient>().Length, Is.GreaterThan(0));
            Assert.That(prep.GetComponentsInChildren<FloatingText>().Length, Is.GreaterThan(0));
            prep.Hide();
            loop.Shop.StartRound();
            yield return null;
            prep.Show();
            Assert.That(prep.GetComponentsInChildren<FxTransient>().Length, Is.EqualTo(0));
            Assert.That(prep.GetComponentsInChildren<FloatingText>().Length, Is.EqualTo(0));
        }

        [UnityTest]
        public IEnumerator DragRoutesBuyFoodMoveMergeSellAndRejectsInvalidPurchase()
        {
            var loop = new GameLoop(_db.ToDefs(), new SeededRandom(4), _abilities);
            loop.StartGame();
            loop.Player.Shop[0] = _db.Find("ant").ToDef();
            loop.Player.Shop[1] = _db.Find("ant").ToDef();
            loop.Player.Shop[2] = _db.Find("mosquito").ToDef();
            loop.Player.FoodShop[0] = FoodCatalog.All.Single(f => f.Id == "apple");
            var hud = HudView.Create((RectTransform)_root.transform, _skin);
            var prep = PrepController.Create((RectTransform)_root.transform, loop, _db, _abilities, hud, _skin, 0);
            prep.Show();
            var eventRoot = new GameObject("Test events", typeof(EventSystem));
            eventRoot.transform.SetParent(_root.transform);
            var pointer = new PointerEventData(eventRoot.GetComponent<EventSystem>()) { position = new Vector2(300, 300) };
            Drag(prep, "Shop0", "Board0", pointer);
            Assert.That(loop.Player.Board[0].Def.Id, Is.EqualTo("ant"));
            Assert.That(loop.Player.Gold, Is.EqualTo(7));
            yield return new WaitForSeconds(0.12f);
            Drag(prep, "Shop2", "Board0", pointer);
            Assert.That(loop.Player.Shop[2], Is.Not.Null);
            Assert.That(loop.Player.Gold, Is.EqualTo(7));
            yield return new WaitForSeconds(0.12f);
            Drag(prep, "Shop1", "Board0", pointer);
            Assert.That(loop.Player.Board[0].Exp, Is.EqualTo(1));
            yield return new WaitForSeconds(0.12f);
            int attack = loop.Player.Board[0].Attack;
            Drag(prep, "Food0", "Board0", pointer);
            Assert.That(loop.Player.Board[0].Attack, Is.EqualTo(attack + 1));
            Assert.That(loop.Player.FoodShop[0], Is.Null);
            yield return new WaitForSeconds(0.12f);
            Drag(prep, "Board0", "Board3", pointer);
            Assert.That(loop.Player.Board[0], Is.Null);
            Assert.That(loop.Player.Board[3], Is.Not.Null);
            yield return new WaitForSeconds(0.12f);
            int gold = loop.Player.Gold;
            Drag(prep, "Board3", "Sell", pointer);
            Assert.That(loop.Player.Board[3], Is.Null);
            Assert.That(loop.Player.Gold, Is.EqualTo(gold + GameRules.SellValue));
            yield return new WaitForSeconds(0.12f);
            prep.GetComponentsInChildren<Button>().Single(b => b.name == "Reroll").onClick.Invoke();
            yield return new WaitForSeconds(0.7f);
            Assert.That(prep.GetComponentsInChildren<Button>().Single(b => b.name == "Shop2").transform.localScale, Is.EqualTo(Vector3.one));
            // Cancellation restores the visual and does not buy; an unaffordable drag has no lit targets.
            loop.Player.Gold = 0;
            prep.Refresh();
            var source = prep.GetComponentsInChildren<Button>().Single(b => b.name == "Shop2").gameObject;
            ExecuteEvents.Execute(source, pointer, ExecuteEvents.beginDragHandler);
            foreach (var board in prep.GetComponentsInChildren<Image>().Where(i => i.name.StartsWith("Board")))
                Assert.That(board.color, Is.EqualTo(Ui.Paper));
            ExecuteEvents.Execute(source, pointer, ExecuteEvents.endDragHandler);
            Assert.That(source.GetComponent<CanvasGroup>().alpha, Is.EqualTo(1));
            Assert.That(loop.Player.Shop[2], Is.Not.Null);
        }

        private static void Drag(PrepController prep, string from, string to, PointerEventData pointer)
        {
            var buttons = prep.GetComponentsInChildren<Button>(true);
            var source = buttons.Single(b => b.name == from).gameObject;
            ExecuteEvents.Execute(source, pointer, ExecuteEvents.beginDragHandler);
            var target = buttons.Single(b => b.name == to).gameObject;
            Assert.That(target.activeInHierarchy, Is.True, to);
            ExecuteEvents.Execute(target, pointer, ExecuteEvents.dropHandler);
            ExecuteEvents.Execute(source, pointer, ExecuteEvents.endDragHandler);
        }

        [UnityTest]
        public IEnumerator ProjectilePrecedesDamageAndReplaySpeedAppliesToWholeSequence()
        {
            var a = new BattleUnit(0, BattleSide.A, _db.Find("mosquito").ToDef(), 2, 9);
            var b = new BattleUnit(100, BattleSide.B, _db.Find("ant").ToDef(), 2, 9);
            var result = new BattleResult(new List<BattleEvent> {
                BattleEvent.AbilityEvent(0, AbilityIds.StartSnipeRandom),
                BattleEvent.DamageEvent(0, 100, 1, 2, 8),
                BattleEvent.BuffEvent(0, 0, 1, 1, 3, 10),
                BattleEvent.AttackEvent(0, 100),
                BattleEvent.DamageEvent(0, 100, 3, 2, 5),
                BattleEvent.DamageEvent(100, 0, 2, 3, 8),
                BattleEvent.EndEvent(BattleOutcome.Draw)
            }, BattleOutcome.Draw, 1, new[] {new BattleUnitSnapshot(a)}, new[] {new BattleUnitSnapshot(b)});
            var battle = BattleView.Create((RectTransform)_root.transform, _db, _abilities, _skin);
            bool finished = false;
            battle.Finished += () => finished = true;
            float start = Time.realtimeSinceStartup;
            battle.Play(result, RoundOutcome.Draw);
            float deadline = start + 12;
            while (!battle.GetComponentsInChildren<Image>().Any(i => i.name == "Projectile") && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(battle.GetComponentsInChildren<Image>().Any(i => i.name == "Projectile"), Is.True);
            var enemy = battle.GetComponentsInChildren<UnitView>().Single(u => u.BattleId == 100);
            Assert.That(enemy.GetComponentsInChildren<Text>().Single(t => t.transform.parent.name == "Hp").text, Is.EqualTo("9"));
            while (!finished && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(finished, Is.True);
            float normal = Time.realtimeSinceStartup - start;
            Assert.That(enemy.GetComponentsInChildren<Text>().Single(t => t.transform.parent.name == "Hp").text, Is.EqualTo("5"));
            Assert.That(enemy.Rect.anchoredPosition.x, Is.GreaterThan(0));
            battle.ToggleSpeed();
            finished = false;
            start = Time.realtimeSinceStartup;
            battle.Play(result, RoundOutcome.Draw);
            deadline = start + 12;
            while (!finished && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(finished, Is.True);
            Assert.That(Time.realtimeSinceStartup - start, Is.LessThan(normal * 0.8f));
            Assert.That(battle.GetComponentsInChildren<UnitView>().Single(u => u.BattleId == 100)
                .GetComponentsInChildren<Text>().Single(t => t.transform.parent.name == "Hp").text, Is.EqualTo("5"));
        }

        // Captured legal shopping actions against the real database and default opponent, seed 2.
        private const string FullGamePlan = @"1 buy 0 0
1 buy 2 1
1 buy 1 2
2 buy 1 2
2 buy 0 3
2 buy 2 4
2 swap 2 0
2 swap 2 1
2 swap 4 3
3 buy 1 0
3 buy 0 1
3 sell 2 -1
3 buy 2 2
3 swap 3 2
4 buy 0 1
4 buy 1 3
4 sell 2 -1
4 buy 2 2
4 swap 3 2
5 sell 4 -1
5 buy 1 4
5 sell 3 -1
5 buy 2 3
5 food 0 3
5 food 1 3
5 swap 4 3
6 buy 2 2
6 buy 3 4
6 buy 1 1
6 swap 2 0
6 swap 2 1
7 food 0 4
7 food 1 4
7 roll -1 -1
7 buy 1 3
7 swap 2 1
8 food 0 4
8 food 1 4
8 roll -1 -1
8 food 0 4
9 food 0 4
9 food 1 4
9 roll -1 -1
9 food 0 4
9 swap 2 1
10 food 0 4
10 food 1 4
10 roll -1 -1
10 buy 2 0
11 food 0 4
11 food 1 4
11 roll -1 -1
11 food 0 4
11 swap 2 1
12 food 1 3
12 food 0 4
12 roll -1 -1
12 food 0 3
13 buy 1 2
13 food 0 3
13 food 1 4
13 swap 2 1
13 swap 4 3
14 food 0 3
14 food 1 3
14 roll -1 -1
14 buy 1 1";

        [UnityTest]
        public IEnumerator FullGameThroughViewReachesTierSixAndFinishesAtRoundFourteen()
        {
            var loop = new GameLoop(_db.ToDefs(), new SeededRandom(2), _abilities);
            loop.StartGame();
            var battle = BattleView.Create((RectTransform)_root.transform, _db, _abilities, _skin);
            var hud = HudView.Create((RectTransform)_root.transform, _skin);
            var prep = PrepController.Create((RectTransform)_root.transform, loop, _db, _abilities, hud, _skin, 0);
            var over = GameOverView.Create((RectTransform)_root.transform, _skin);
            over.Hide();
            hud.transform.SetAsLastSibling();
            LanguageSelector.Create((RectTransform)_root.transform, _skin);
            battle.Hide();
            prep.Show();
            prep.EndTurnRequested += () => {
                var result = loop.EndTurn();
                prep.Hide();
                hud.Refresh(loop.Player, -1);
                battle.Play(result, loop.LastOutcome, loop.LastHpLoss);
            };
            battle.Finished += () => {
                battle.Hide();
                if (loop.NextRound()) prep.Show();
                else over.Show(loop);
            };
            var actions = FullGamePlan.Split('\n').Select(line => line.Trim().Split(' ')).ToArray();
            bool sawTierSix = false;
            float oldScale = Time.timeScale;
            Time.timeScale = 20;
            try
            {
                float deadline = Time.realtimeSinceStartup + 180;
                while (loop.Phase != GamePhase.GameOver && Time.realtimeSinceStartup < deadline)
                {
                    Assert.That(loop.Phase, Is.EqualTo(GamePhase.Prep));
                    if (loop.Player.Round == 11)
                    {
                        yield return new WaitForSeconds(1.5f);
                        sawTierSix = loop.Player.Shop.Any(d => d != null && d.Tier == 6);
                        Assert.That(sawTierSix, Is.True);
                        Click(prep, "Shop" + System.Array.FindIndex(loop.Player.Shop, d => d != null && d.Tier == 6));
                        foreach (var language in new[] {GameLanguage.Vietnamese, GameLanguage.English})
                        {
                            Localization.SetLanguage(language, false);
                            yield return null;
                            yield return CapturePreview("prep-tier6-" + language);
                        }
                        // Toggle off the inspection selection before following the recorded actions.
                        Click(prep, "Shop" + System.Array.FindIndex(loop.Player.Shop, d => d != null && d.Tier == 6));
                    }
                    foreach (var action in actions.Where(a => int.Parse(a[0]) == loop.Player.Round))
                    {
                        int a = int.Parse(action[2]), b = int.Parse(action[3]);
                        int gold = loop.Player.Gold;
                        switch (action[1])
                        {
                            case "buy":
                                var bought = loop.Player.Shop[a];
                                Click(prep, "Shop" + a); Click(prep, "Board" + b);
                                Assert.That(loop.Player.Board[b].Def.Id, Is.EqualTo(bought.Id));
                                Assert.That(loop.Player.Shop[a], Is.Null); break;
                            case "food":
                                Click(prep, "Food" + a); Click(prep, "Board" + b);
                                Assert.That(loop.Player.FoodShop[a], Is.Null); break;
                            case "sell":
                                Click(prep, "Board" + a); Click(prep, "Sell");
                                Assert.That(loop.Player.Board[a], Is.Null); break;
                            case "roll":
                                Click(prep, "Reroll");
                                Assert.That(loop.Player.Gold, Is.EqualTo(gold - GameRules.RerollCost)); break;
                            case "swap":
                                var moved = loop.Player.Board[a];
                                Click(prep, "Board" + a); Click(prep, "Board" + b);
                                Assert.That(loop.Player.Board[b], Is.SameAs(moved)); break;
                        }
                    }
                    Click(prep, "EndTurn");
                    while (loop.Phase == GamePhase.Battle && Time.realtimeSinceStartup < deadline) yield return null;
                }
                Assert.That(loop.Phase, Is.EqualTo(GamePhase.GameOver));
                Assert.That(loop.IsVictory, Is.True);
                Assert.That(loop.Player.Round, Is.EqualTo(14));
                Assert.That(sawTierSix, Is.True);
                yield return null;
                yield return CapturePreview("game-complete");
            }
            finally { Time.timeScale = oldScale; }
        }

        private static void Click(PrepController prep, string name)
        {
            var button = prep.GetComponentsInChildren<Button>(true).Single(b => b.name == name);
            Assert.That(button.gameObject.activeInHierarchy && button.interactable, Is.True, name);
            button.onClick.Invoke();
        }

        private IEnumerator CapturePreview(string name)
        {
            var canvas = _root.GetComponent<Canvas>();
            if (canvas == null) canvas = _root.AddComponent<Canvas>();
            var scaler = _root.GetComponent<CanvasScaler>();
            if (scaler == null) scaler = _root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            scaler.scaleFactor = 1;
            canvas.scaleFactor = 1;
            var cameraRoot = new GameObject("Preview camera", typeof(Camera));
            var camera = cameraRoot.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Ui.Dark;
            camera.orthographic = true;
            camera.transform.position = new Vector3(0, 0, -10);
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 5;
            var target = new RenderTexture(1920, 1080, 24);
            var previous = RenderTexture.active;
            try
            {
                camera.targetTexture = target;
                foreach (var text in _root.GetComponentsInChildren<Text>()) text.SetAllDirty();
                yield return null;
                Canvas.ForceUpdateCanvases();
                yield return null;
                Canvas.ForceUpdateCanvases();
                camera.Render();
                RenderTexture.active = target;
                var texture = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
                texture.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
                texture.Apply();
                string folder = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "../.utmp/previews"));
                System.IO.Directory.CreateDirectory(folder);
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(folder, name + ".png"), texture.EncodeToPNG());
                Object.DestroyImmediate(texture);
            }
            finally
            {
                RenderTexture.active = previous;
                camera.targetTexture = null;
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.worldCamera = null;
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                target.Release();
                Object.DestroyImmediate(target);
                Object.DestroyImmediate(cameraRoot);
            }
        }

        [UnityTest]
        public IEnumerator SummonInsertsAtLiveIndexOnBothSidesAndUsesTokenData()
        {
            var a = new BattleUnit(0, BattleSide.A, _db.Find("ant").ToDef(), 2, 3);
            var b = new BattleUnit(100, BattleSide.B, _db.Find("ant").ToDef(), 2, 3);
            var toad = new BattleUnit(200, BattleSide.A, SummonDefs.ToadBaby, 2, 2);
            var phoenix = new BattleUnit(201, BattleSide.B, SummonDefs.PhoenixChick, 6, 6);
            var result = new BattleResult(new List<BattleEvent> {
                BattleEvent.SummonEvent(1, toad, 0), BattleEvent.SummonEvent(101, phoenix, 1)
            }, BattleOutcome.Draw, 0, new[] {new BattleUnitSnapshot(a)}, new[] {new BattleUnitSnapshot(b)});
            var battle = BattleView.Create((RectTransform)_root.transform, _db, _abilities, _skin);
            bool finished = false;
            battle.Finished += () => finished = true;
            battle.Play(result, RoundOutcome.Draw);
            float deadline = Time.realtimeSinceStartup + 10;
            while (!finished && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(finished, Is.True);
            var units = battle.GetComponentsInChildren<UnitView>();
            Assert.That(units.Length, Is.EqualTo(4));
            var tokenA = units.Single(u => u.BattleId == 200);
            var tokenB = units.Single(u => u.BattleId == 201);
            Assert.That(tokenA.Def.Id, Is.EqualTo("toad_baby"));
            Assert.That(tokenA.Rect.anchoredPosition.x, Is.GreaterThan(units.Single(u => u.BattleId == 0).Rect.anchoredPosition.x));
            Assert.That(tokenB.Rect.anchoredPosition.x, Is.GreaterThan(units.Single(u => u.BattleId == 100).Rect.anchoredPosition.x));
            Assert.That(tokenB.transform.Find("Body").localScale.x, Is.LessThan(0));
            Assert.That(tokenB.GetComponentsInChildren<Text>().Single(t => t.transform.parent.name == "Hp").text, Is.EqualTo("6"));
            Assert.That(tokenA.transform.Find("Shadow"), Is.Not.Null);
            Assert.That(units.Single(u => u.BattleId == 0).transform.localScale.x, Is.LessThan(1));
            foreach (var language in new[] {GameLanguage.Vietnamese, GameLanguage.English})
            {
                Localization.SetLanguage(language, false);
                yield return null;
                yield return CapturePreview("battle-summon-" + language);
            }
        }
    }
}
