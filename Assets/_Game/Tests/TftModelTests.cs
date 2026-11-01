using System.Collections.Generic;
using System.Linq;
using Game.Logic.Tft;
using NUnit.Framework;

namespace Game.Logic.Tests
{
    public class TftHexTests
    {
        [Test]
        public void Axial_RoundTrips_ForEveryCombatCell()
        {
            for (int i = 0; i < TftRules.CombatCells; i++)
            {
                var c = TftRules.CombatCell(i);
                Assert.AreEqual(c, Cell.FromAxial(c.Q, c.Row));
                Assert.AreEqual(i, TftRules.CombatIndex(c));
            }
        }

        [Test]
        public void Neighbors_AreAtDistanceOne_AndOddRowShiftsRight()
        {
            var even = new Cell(3, 2);
            var odd = new Cell(3, 3);
            for (int d = 0; d < 6; d++)
            {
                Assert.AreEqual(1, Cell.Distance(even, even.Neighbor(d)));
                Assert.AreEqual(1, Cell.Distance(odd, odd.Neighbor(d)));
            }
            // odd-r: hàng chẵn chạm (2,3) và (3,3); hàng lẻ chạm (3,4) và (4,4).
            Assert.AreEqual(1, Cell.Distance(even, new Cell(2, 3)));
            Assert.AreEqual(2, Cell.Distance(even, new Cell(4, 3)));
            Assert.AreEqual(1, Cell.Distance(odd, new Cell(4, 4)));
            Assert.AreEqual(2, Cell.Distance(odd, new Cell(2, 4)));
        }

        [Test]
        public void Distance_AcrossBoard()
        {
            Assert.AreEqual(7, Cell.Distance(new Cell(0, 0), new Cell(0, 7)));
            Assert.AreEqual(6, Cell.Distance(new Cell(0, 0), new Cell(6, 0)));
        }

        [Test]
        public void ForSide_RotatesSideB_AndPreservesDistances()
        {
            var c = new Cell(2, 0);
            Assert.AreEqual(c, c.ForSide(0));
            Assert.AreEqual(new Cell(4, 7), c.ForSide(1));
            Assert.AreEqual(c, c.ForSide(1).ForSide(1));
            // Đối xứng tâm thật: khoảng cách giữa mọi cặp ô giữ nguyên sau khi quay.
            for (int i = 0; i < TftRules.CombatCells; i++)
                for (int j = 0; j < TftRules.CombatCells; j++)
                {
                    Cell x = TftRules.CombatCell(i), y = TftRules.CombatCell(j);
                    Assert.AreEqual(Cell.Distance(x, y), Cell.Distance(x.ForSide(1), y.ForSide(1)));
                }
        }

        [Test]
        public void Pathfinder_GoesAroundWall_AndIsDeterministic()
        {
            var from = new Cell(3, 0);
            var goal = new Cell(3, 4);
            // Tường ngang ở hàng 2 chừa lỗ ở cột 0.
            var wall = new HashSet<Cell>(Enumerable.Range(1, 6).Select(col => new Cell(col, 2)));
            Assert.IsTrue(HexPathfinder.TryNextStep(from, c => c == goal, wall.Contains, out var step));
            Assert.AreEqual(1, Cell.Distance(from, step));
            Assert.IsFalse(wall.Contains(step));

            // Đi hết đường phải tới đích, qua lỗ cột 0.
            var cur = from;
            bool passedHole = false;
            for (int i = 0; i < 20 && cur != goal; i++)
            {
                Assert.IsTrue(HexPathfinder.TryNextStep(cur, c => c == goal, wall.Contains, out cur));
                if (cur == new Cell(0, 2)) passedHole = true;
            }
            Assert.AreEqual(goal, cur);
            Assert.IsTrue(passedHole);

            HexPathfinder.TryNextStep(from, c => c == goal, wall.Contains, out var again);
            Assert.AreEqual(step, again);
        }

        [Test]
        public void Pathfinder_StaysWhenAtGoal_FailsWhenUnreachable()
        {
            var from = new Cell(3, 3);
            Assert.IsTrue(HexPathfinder.TryNextStep(from, c => Cell.Distance(c, new Cell(3, 4)) <= 1, c => false, out var step));
            Assert.AreEqual(from, step);

            var fullRow = new HashSet<Cell>(Enumerable.Range(0, 7).Select(col => new Cell(col, 4)));
            Assert.IsFalse(HexPathfinder.TryNextStep(from, c => c.Row == 6, fullRow.Contains, out _));
        }

        /// <summary>
        /// A* tham chiếu: heuristic = khoảng cách hex, không bao giờ ước lượng quá chi phí thật nên đường tìm
        /// được là ngắn nhất. Trả độ dài đường đi, −1 nếu không có đường.
        /// </summary>
        private static int AStarLength(Cell from, Cell goal, HashSet<Cell> blocked)
        {
            var g = new Dictionary<Cell, int> { [from] = 0 };
            var open = new List<Cell> { from };
            while (open.Count > 0)
            {
                int pick = 0;
                for (int i = 1; i < open.Count; i++)
                    if (g[open[i]] + Cell.Distance(open[i], goal) < g[open[pick]] + Cell.Distance(open[pick], goal))
                        pick = i;
                var cur = open[pick];
                open.RemoveAt(pick);
                if (cur == goal) return g[cur];

                for (int d = 0; d < 6; d++)
                {
                    var n = cur.Neighbor(d);
                    if (!TftRules.InCombatBoard(n) || blocked.Contains(n)) continue;
                    int next = g[cur] + 1;
                    if (g.TryGetValue(n, out int old) && old <= next) continue;
                    g[n] = next;
                    open.Add(n);
                }
            }
            return -1;
        }

        /// <summary>
        /// Phiếu giao nhiệm vụ yêu cầu "tìm đường A* trên lưới lục giác". Mọi bước trên bàn có cùng chi phí nên
        /// BFS của <see cref="HexPathfinder"/> là A* với heuristic 0 và cho đúng đường ngắn nhất. Test khoá tính chất
        /// đó: bước trả về luôn nằm trên một đường ngắn nhất mà A* tham chiếu tìm được, và hai bên nhất trí về
        /// việc có đường hay không.
        /// </summary>
        [Test]
        public void Pathfinder_StepLiesOnAShortestPath_SameAsAStar()
        {
            var rng = new SeededRandom(7);
            int compared = 0, unreachable = 0;

            for (int t = 0; t < 400; t++)
            {
                var from = TftRules.CombatCell(rng.Next(TftRules.CombatCells));
                var goal = TftRules.CombatCell(rng.Next(TftRules.CombatCells));
                if (from == goal) continue;

                var blocked = new HashSet<Cell>();
                int walls = rng.Next(22);
                for (int i = 0; i < walls; i++) blocked.Add(TftRules.CombatCell(rng.Next(TftRules.CombatCells)));
                blocked.Remove(from);
                blocked.Remove(goal);

                int best = AStarLength(from, goal, blocked);
                bool found = HexPathfinder.TryNextStep(from, c => c == goal, blocked.Contains, out var step);

                if (best < 0)
                {
                    Assert.IsFalse(found, $"A* không có đường {from}→{goal} nhưng pathfinder lại tìm ra");
                    unreachable++;
                    continue;
                }

                Assert.IsTrue(found, $"A* có đường dài {best} cho {from}→{goal} nhưng pathfinder trả false");
                Assert.AreEqual(1, Cell.Distance(from, step), "bước đầu phải sang ô kề");
                Assert.IsFalse(blocked.Contains(step), "không được bước vào ô bị chặn");
                Assert.AreEqual(best, 1 + AStarLength(step, goal, blocked),
                    $"bước {step} không nằm trên đường ngắn nhất {from}→{goal} (dài {best})");
                compared++;
            }

            Assert.Greater(compared, 100, "cần đủ trường hợp có đường");
            Assert.Greater(unreachable, 0, "cần cả trường hợp bị chặn hẳn");
        }
    }

    public class TftCatalogTests
    {
        private readonly TftCatalog _cat = TftCatalog.Default;

        [Test]
        public void Roster_Has30Champions_WithCostSplit_8_7_6_5_4()
        {
            Assert.AreEqual(30, _cat.Champions.Count);
            var byCost = _cat.Champions.GroupBy(c => c.Cost).ToDictionary(g => g.Key, g => g.Count());
            CollectionAssert.AreEqual(new[] { 8, 7, 6, 5, 4 }, Enumerable.Range(1, 5).Select(c => byCost[c]).ToArray());
            Assert.AreEqual(30, _cat.Champions.Select(c => c.Id).Distinct().Count());
        }

        [Test]
        public void EveryTrait_HasExactlyFiveChampions_OneOriginOneClassEach()
        {
            Assert.AreEqual(12, _cat.Traits.Count);
            foreach (var t in _cat.Traits)
                Assert.AreEqual(5, _cat.Champions.Count(c => c.HasTrait(t.Id)), t.Id);
            foreach (var c in _cat.Champions)
            {
                Assert.AreEqual(TraitKind.Origin, _cat.FindTrait(c.TraitIds[0]).Kind, c.Id);
                Assert.AreEqual(TraitKind.Class, _cat.FindTrait(c.TraitIds[1]).Kind, c.Id);
            }
        }

        [Test]
        public void Items_EveryComponentPair_CombinesToOneUniqueItem()
        {
            var comps = _cat.Items.Where(i => i.IsComponent).ToList();
            Assert.AreEqual(5, comps.Count);
            Assert.AreEqual(20, _cat.Items.Count);
            var made = new HashSet<string>();
            for (int a = 0; a < comps.Count; a++)
                for (int b = a; b < comps.Count; b++)
                {
                    var item = _cat.Combine(comps[a], comps[b]);
                    Assert.IsNotNull(item, comps[a].Id + "+" + comps[b].Id);
                    Assert.AreSame(item, _cat.Combine(comps[b], comps[a]));
                    Assert.AreEqual(comps[a].Attack + comps[b].Attack, item.Attack);
                    made.Add(item.Id);
                }
            Assert.AreEqual(15, made.Count);
            Assert.IsNull(_cat.Combine(_cat.FindItem("greatblade"), comps[0]));
        }

        [Test]
        public void Rules_ShopOddsSumTo100_AndStarsScaleStats()
        {
            for (int level = 1; level <= TftRules.MaxLevel; level++)
                Assert.AreEqual(100, Enumerable.Range(1, 5).Sum(c => TftRules.ShopOdds(level, c)), "cấp " + level);
            Assert.AreEqual(0, TftRules.XpToNext(TftRules.MaxLevel));

            var knight = _cat.FindChampion("shield_knight");
            var two = new ChampionInstance(1, knight, star: 2);
            Assert.AreEqual(knight.MaxHp * 180 / 100, two.MaxHp);
            Assert.AreEqual(2, new TraitDef("x", TraitKind.Class, 2, 4).ActiveThreshold(3));
        }
    }
}
