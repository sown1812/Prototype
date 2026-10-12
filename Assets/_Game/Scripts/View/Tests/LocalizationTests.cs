using System;
using System.Collections;
using System.Linq;
using Game.Data;
using Game.Logic;
using Game.Net;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.TestTools;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.TestTools;

namespace Game.View.Tests
{
    public sealed class LocalizationTests
    {
        private bool _hadPreference;
        private int _preference;
        private GameLanguage _language;
        private GameObject _root;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _language = Localization.Language;
            _hadPreference = PlayerPrefs.HasKey(Localization.PreferenceKey);
            _preference = PlayerPrefs.GetInt(Localization.PreferenceKey);
            yield return new EnterPlayMode();
            Localization.SetLanguage(GameLanguage.Vietnamese, false);
            _root = new GameObject("Test UI", typeof(RectTransform));
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            UnityEngine.Object.DestroyImmediate(_root);
            if (_hadPreference) PlayerPrefs.SetInt(Localization.PreferenceKey, _preference);
            else PlayerPrefs.DeleteKey(Localization.PreferenceKey);
            PlayerPrefs.Save();
            Localization.SetLanguage(_language, false);
            yield return new ExitPlayMode();
        }

        [Test]
        public void LanguageSelectionPersistsAndInvalidPreferenceFallsBackToVietnamese()
        {
            Localization.SetLanguage(GameLanguage.English);
            Assert.That(PlayerPrefs.GetInt(Localization.PreferenceKey), Is.EqualTo(1));
            Localization.SetLanguage(GameLanguage.Vietnamese, false);
            Localization.Initialize();
            Assert.That(Localization.Language, Is.EqualTo(GameLanguage.English));
            PlayerPrefs.SetInt(Localization.PreferenceKey, 500);
            Localization.Initialize();
            Assert.That(Localization.Language, Is.EqualTo(GameLanguage.Vietnamese));
        }

        [Test]
        public void EveryExistingUnitAbilityAndShopErrorHasEnglishPresentation()
        {
            var database = AssetDatabase.LoadAssetAtPath<UnitDatabase>("Assets/_Game/Data/UnitDatabase.asset");
            var abilities = AbilityRegistry.CreateDefault();
            Localization.SetLanguage(GameLanguage.English, false);
            Assert.That(database.units.Count, Is.EqualTo(32));
            Assert.That(database.units.Count(u => !string.IsNullOrEmpty(u.abilityId)), Is.EqualTo(30));
            foreach (var data in database.units)
            {
                Assert.That(Localization.Get("unit." + data.id), Is.Not.EqualTo("unit." + data.id));
                Assert.That(Localization.UnitName(data.ToDef()), Does.Not.Contain("unit."));
                var ability = abilities.Get(data.abilityId);
                if (ability != null) Assert.That(Localization.AbilityDescription(ability), Is.Not.EqualTo(ability.Description));
            }
            foreach (ShopResult result in Enum.GetValues(typeof(ShopResult)))
                if (result != ShopResult.Ok)
                    Assert.That(PrepController.ErrorText(result), Is.Not.Empty, result.ToString());
            var unknown = new UnitDef("custom", "Custom unit", 1, 1, 1, "");
            Assert.That(Localization.UnitName(unknown), Is.EqualTo("Custom unit"));
        }

        [Test]
        public void HiddenLabelsRefreshWhenReopenedAndDestroyedLabelsUnsubscribe()
        {
            var text = Ui.LocalizedText("Label", _root.transform, "restart", 24, Ui.Dark);
            Assert.That(text.text, Is.EqualTo("Chơi lại"));
            text.gameObject.SetActive(false);
            Localization.SetLanguage(GameLanguage.English, false);
            text.gameObject.SetActive(true);
            Assert.That(text.text, Is.EqualTo("Play again"));
            UnityEngine.Object.DestroyImmediate(text.gameObject);
            Assert.DoesNotThrow(() => Localization.SetLanguage(GameLanguage.Vietnamese, false));
        }

        [Test]
        public void ChangingLanguageRefreshesSelectionWithoutChangingTheGame()
        {
            var database = AssetDatabase.LoadAssetAtPath<UnitDatabase>("Assets/_Game/Data/UnitDatabase.asset");
            var skin = AssetDatabase.LoadAssetAtPath<UiSkin>("Assets/_Game/Data/UiSkin.asset");
            var abilities = AbilityRegistry.CreateDefault();
            var loop = new GameLoop(database.ToDefs(), new SeededRandom(10), abilities);
            loop.StartGame();
            loop.Player.Shop[0] = database.Find("turtle").ToDef();
            var hud = HudView.Create((RectTransform)_root.transform, skin);
            var prep = PrepController.Create((RectTransform)_root.transform, loop.Shop, database, abilities, hud, skin);
            prep.Show();
            prep.GetComponentsInChildren<Button>().Single(b => b.name == "Shop0").onClick.Invoke();
            var gold = loop.Player.Gold;
            var round = loop.Player.Round;
            var shopUnit = loop.Player.Shop[0];
            var info = prep.GetComponentsInChildren<Text>().Single(t => t.name == "Info");
            Assert.That(info.text, Does.Contain("Khi bị hạ"));
            Localization.SetLanguage(GameLanguage.English, false);
            Assert.That(info.text, Does.StartWith("On faint"));
            Assert.That(loop.Player.Gold, Is.EqualTo(gold));
            Assert.That(loop.Player.Round, Is.EqualTo(round));
            Assert.That(loop.Player.Shop[0], Is.SameAs(shopUnit));
            Assert.That(prep.GetComponentsInChildren<Button>().Single(b => b.name == "Freeze").gameObject.activeSelf, Is.True);
            Assert.That(prep.GetComponentsInChildren<Text>().Any(t => t.text == "Turtle"), Is.True);
        }

        [Test]
        public void UnitLevelAndFrozenLabelAndGameOverRefreshInBothLanguages()
        {
            var database = AssetDatabase.LoadAssetAtPath<UnitDatabase>("Assets/_Game/Data/UnitDatabase.asset");
            var skin = AssetDatabase.LoadAssetAtPath<UiSkin>("Assets/_Game/Data/UiSkin.asset");
            var data = database.Find("crocodile");
            var unit = UnitView.Create(_root.transform, skin);
            unit.Set(data.ToDef(), 3, 4, data);
            unit.SetLevel(2, 3);
            unit.SetFrozen(true);
            var loop = new GameLoop(database.ToDefs(), new SeededRandom(1), AbilityRegistry.CreateDefault());
            loop.StartGame();
            var gameOver = GameOverView.Create((RectTransform)_root.transform, skin);
            gameOver.Show(new ResultDto { placement = 1, standings = new[] { new PlayerSummaryDto { id = "self", name = "Player", hp = 10, wins = 10, placement = 1 } } }, "self");
            Localization.SetLanguage(GameLanguage.English, false);
            Assert.That(unit.GetComponentsInChildren<Text>().Single(t => t.name == "Name").text, Is.EqualTo("Crocodile"));
            Assert.That(unit.GetComponentsInChildren<Text>().Single(t => t.name == "Level").text, Is.EqualTo("Lv 2 3/5"));
            Assert.That(unit.GetComponentsInChildren<Text>().Any(t => t.text == "Frozen"), Is.True);
            Assert.That(gameOver.GetComponentsInChildren<Text>().Single(t => t.name == "Detail").text, Is.EqualTo(Localization.Get("first_place")));
            Localization.SetLanguage(GameLanguage.Vietnamese, false);
            Assert.That(unit.GetComponentsInChildren<Text>().Single(t => t.name == "Name").text, Is.EqualTo("Cá sấu"));
        }

        [Test]
        public void AllUnitAndFoodDescriptionsFitInBothLanguages()
        {
            var database = AssetDatabase.LoadAssetAtPath<UnitDatabase>("Assets/_Game/Data/UnitDatabase.asset");
            var skin = AssetDatabase.LoadAssetAtPath<UiSkin>("Assets/_Game/Data/UiSkin.asset");
            var abilities = AbilityRegistry.CreateDefault();
            Assert.That(abilities.All.Count(), Is.EqualTo(30));
            foreach (var ability in ZodiacAbilities.All())
                Assert.That(Localization.AbilityDescription(ability), Is.EqualTo(ability.Description));
            var loop = new GameLoop(database.ToDefs(), new SeededRandom(6), abilities);
            loop.StartGame();
            var hud = HudView.Create((RectTransform)_root.transform, skin);
            var prep = PrepController.Create((RectTransform)_root.transform, loop.Shop, database, abilities, hud, skin);
            var info = prep.GetComponentsInChildren<Text>(true).Single(t => t.name == "Info");
            foreach (var language in new[] {GameLanguage.Vietnamese, GameLanguage.English})
            {
                Localization.SetLanguage(language, false);
                foreach (var unit in database.units)
                {
                    loop.Player.Shop[0] = unit.ToDef();
                    prep.Show();
                    prep.GetComponentsInChildren<Button>().Single(b => b.name == "Shop0").onClick.Invoke();
                    Assert.That(info.preferredHeight, Is.LessThanOrEqualTo(info.rectTransform.rect.height), unit.id + " " + language);
                }
                foreach (var food in FoodCatalog.All)
                {
                    loop.Player.FoodShop[0] = food;
                    prep.Show();
                    prep.GetComponentsInChildren<Button>().Single(b => b.name == "Food0").onClick.Invoke();
                    Assert.That(info.preferredHeight, Is.LessThanOrEqualTo(info.rectTransform.rect.height), food.Id + " " + language);
                }
            }
        }

        [Test]
        public void HudValuesFitTheirTextRectsAndFoodCatalogHasEnglishText()
        {
            var skin = AssetDatabase.LoadAssetAtPath<UiSkin>("Assets/_Game/Data/UiSkin.asset");
            var hud = HudView.Create((RectTransform)_root.transform, skin);
            hud.Refresh(new PlayerState { Gold = 10, Hp = 10, Round = 9, Wins = 9 }, 30);
            var values = hud.GetComponentsInChildren<Text>().Where(t => t.name == "Value").ToArray();
            Assert.That(values.Length, Is.EqualTo(5));
            foreach (var value in values)
            {
                Assert.That(value.text, Is.Not.Empty);
                Assert.That(value.preferredHeight, Is.LessThanOrEqualTo(value.rectTransform.rect.height), value.text);
            }
            Localization.SetLanguage(GameLanguage.English, false);
            foreach (var food in FoodCatalog.All)
            {
                Assert.That(Localization.FoodName(food), Does.Not.Contain("food."));
                Assert.That(Localization.FoodDescription(food), Is.Not.EqualTo(food.Description));
            }
        }

        [Test]
        public void BundledFontsContainVietnameseGlyphsAndButtonCaptionsFit()
        {
            var regular = Resources.Load<Font>("Fonts/NotoSans-Regular");
            var bold = Resources.Load<Font>("Fonts/NotoSans-SemiBold");
            Assert.That(regular, Is.Not.Null);
            Assert.That(bold, Is.Not.Null);
            foreach (var font in new[] {regular, bold})
            {
                font.RequestCharactersInTexture("Đội hình Tiếng Việt ắếự ×", 28, FontStyle.Normal);
                foreach (char character in "Độếựắ") Assert.That(font.HasCharacter(character), Is.True, character.ToString());
            }
            foreach (var language in new[] {GameLanguage.Vietnamese, GameLanguage.English})
            {
                Localization.SetLanguage(language, false);
                foreach (var key in new[] {"freeze", "unfreeze", "battle", "restart"})
                {
                    var caption = Ui.Text("Fit", _root.transform, Localization.Get(key), 28, Ui.Dark);
                    Assert.That(caption.preferredWidth, Is.LessThan(224), key + " " + language);
                    UnityEngine.Object.DestroyImmediate(caption.gameObject);
                }
            }
        }
    }
}
