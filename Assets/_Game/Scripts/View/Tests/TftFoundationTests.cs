using Game.View.Tft;
using Game.Logic.Tft;
using NUnit.Framework;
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
    }
}
