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
        }
    }
}
