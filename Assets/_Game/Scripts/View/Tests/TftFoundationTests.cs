using Game.View.Tft;
using Game.Logic.Tft;
using Game.Data;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine;

namespace Game.View.Tests
{
    public sealed class TftFoundationTests
    {
        [Test]
        public void HexLayout_RoundTripsEveryBoardCell()
        {
            var go = new GameObject("HexLayout test", typeof(HexLayout));
            try
            {
                var layout = go.GetComponent<HexLayout>();
                for (int row = 0; row < HexLayout.Rows; row++)
                for (int col = 0; col < HexLayout.Columns; col++)
                {
                    var expected = new Cell(col, row);
                    Assert.That(layout.TryWorldToCell(layout.CellToWorld(expected), out Cell actual), Is.True);
                    Assert.That(actual, Is.EqualTo(expected));
                }
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void HexLayout_OddRowsAreShiftedRight()
        {
            var go = new GameObject("HexLayout test", typeof(HexLayout));
            try
            {
                var layout = go.GetComponent<HexLayout>();
                Assert.That(layout.CellToWorld(new Cell(0, 1)).x - layout.CellToWorld(new Cell(0, 0)).x,
                    Is.EqualTo(0.5f).Within(0.0001f));
                Assert.That(layout.CellToWorld(new Cell(0, 1)).y - layout.CellToWorld(new Cell(0, 0)).y,
                    Is.EqualTo(0.875f).Within(0.0001f));
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void Localization_ContainsTftCatalogInBothLanguages()
        {
            Localization.SetLanguage(GameLanguage.Vietnamese, false);
            Assert.That(Localization.Get("champ.shield_knight"), Is.EqualTo("Hiệp Sĩ Khiên"));
            Assert.That(Localization.Get("trait.mystic"), Is.EqualTo("Trợ Thủ"));
            Assert.That(Localization.Get("item.steel_shield"), Is.EqualTo("Khiên Thép"));
            Assert.That(Localization.Get("creep.dire_wolf"), Is.EqualTo("Sói Hoang"));

            Localization.SetLanguage(GameLanguage.English, false);
            Assert.That(Localization.Get("champ.shield_knight"), Is.EqualTo("Shield Knight"));
            Assert.That(Localization.Get("tft.buy_xp"), Is.EqualTo("Buy XP"));
            Localization.SetLanguage(GameLanguage.Vietnamese, false);
        }

        [Test]
        public void TftDatabase_MirrorsCatalogAndResolvesDefinitions()
        {
            var db = AssetDatabase.LoadAssetAtPath<TftDatabase>("Assets/_Game/Data/Tft/Resources/TftDatabase.asset");
            Assert.That(db, Is.Not.Null);
            Assert.That(db.champions, Has.Count.EqualTo(30));
            Assert.That(db.traits, Has.Count.EqualTo(12));
            Assert.That(db.items, Has.Count.EqualTo(20));
            Assert.That(db.creeps, Has.Count.EqualTo(3));
            Assert.That(db.FindChampion("shield_knight").Def, Is.SameAs(TftCatalog.Default.FindChampion("shield_knight")));
            Assert.That(db.FindTrait("mystic").Def, Is.SameAs(TftCatalog.Default.FindTrait("mystic")));
            Assert.That(db.FindItem("steel_shield").Def, Is.SameAs(TftCatalog.Default.FindItem("steel_shield")));
            Assert.That(db.FindCreep("stone_golem").Def, Is.SameAs(TftCatalog.Default.FindCreep("stone_golem")));
        }

        /// <summary>
        /// TftPrepController.Awake lui về Resources.Load khi database chưa được serialize (harness dựng rig
        /// bằng AddComponent). Đường lui đó từng là code chết vì asset không nằm trong thư mục Resources nào:
        /// nó trả null không tiếng động và 48 ảnh nghiệm thu bị chụp khi không hề có art. Giữ test này để
        /// việc dời asset ra khỏi Resources gãy ngay tại đây thay vì âm thầm ở màn hình.
        /// </summary>
        [Test]
        public void TftDatabase_IsReachableFromResources()
        {
            Assert.That(Resources.Load<TftDatabase>("TftDatabase"), Is.Not.Null);
        }

        /// <summary>
        /// Mỗi tướng phải có tên kỹ năng riêng. Localization.AbilityName lui về champ.&lt;id&gt; khi thiếu
        /// chuỗi ability.&lt;id&gt;, nên lỗi này không ném exception – nó chỉ lặng lẽ hiện "Kỹ năng: &lt;tên tướng&gt;"
        /// trên bong bóng thông tin và chữ bay khi niệm.
        /// </summary>
        [Test]
        public void EveryChampionHasItsOwnAbilityName()
        {
            foreach (GameLanguage language in new[] { GameLanguage.Vietnamese, GameLanguage.English })
            {
                Localization.SetLanguage(language, false);
                foreach (ChampionDef champion in TftCatalog.Default.Champions)
                {
                    string ability = Localization.AbilityName(champion.AbilityId);
                    Assert.That(ability, Is.Not.Empty, champion.Id + " / " + language);
                    Assert.That(ability, Is.Not.EqualTo(Localization.Get("champ." + champion.Id)),
                        "Kỹ năng của " + champion.Id + " đang trùng tên tướng (" + language + ") – thiếu chuỗi ability." + champion.Id);
                }
            }
            Localization.SetLanguage(GameLanguage.Vietnamese, false);
        }

        [Test]
        public void TftScene_ContainsPreparationControllerAndDatabase()
        {
            Scene scene = EditorSceneManager.OpenScene("Assets/_Game/Scenes/Tft.unity", OpenSceneMode.Additive);
            try
            {
                TftPrepController prep = null;
                foreach (var root in scene.GetRootGameObjects())
                    if ((prep = root.GetComponentInChildren<TftPrepController>(true)) != null) break;
                Assert.That(prep, Is.Not.Null);
                var serialized = new SerializedObject(prep);
                Assert.That(serialized.FindProperty("database").objectReferenceValue, Is.Not.Null);
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }
    }
}
