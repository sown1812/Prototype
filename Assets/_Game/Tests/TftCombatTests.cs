using System.Collections.Generic;
using System.Linq;
using Game.Logic.Tft;
using NUnit.Framework;

namespace Game.Logic.Tests
{
    public class TftCombatTests
    {
        private readonly TftCatalog _cat = TftCatalog.Default;
        private readonly UidSource _uids = new UidSource();
        private static readonly IUnitBrain L0 = new RuleBrain();

        /// <summary>Đội hình: tướng thứ i đứng ở ô (i % 7, 3 − i / 7) – hàng đầu trước.</summary>
        private CombatSetup Team(int star, params string[] ids)
        {
            var s = new CombatSetup();
            for (int i = 0; i < ids.Length; i++)
                s.Add(new ChampionInstance(_uids.Next(), _cat.FindChampion(ids[i]), star), new Cell(i % 7, 3 - i / 7));
            return s;
        }

        private static readonly string[] Mixed =
            { "shield_knight", "werewolf", "treant", "panther", "royal_archer", "court_mage", "sprite", "bone_archer" };

        private static string Log(CombatResult r) => string.Join("|", r.Events.Select(e => e.ToString()));

        [Test]
        public void EffectNumbers_CoverCatalog_AndScaleWithStatsForUi()
        {
            foreach (var c in _cat.Champions) Assert.IsNotEmpty(AbilityNumbers.Default.For(c.AbilityId), c.Id);
            foreach (var t in _cat.Traits) Assert.IsNotEmpty(TraitNumbers.Default.For(t.Id), t.Id);
            foreach (var i in _cat.Items)
                if (!i.IsComponent && i.Id != "origin_gem") Assert.IsNotEmpty(ItemNumbers.Default.For(i.Id), i.Id);

            var dmg = AbilityNumbers.Default.Find("court_mage", "damage");
            Assert.AreEqual(315, dmg.At(2));
            Assert.AreEqual(472, dmg.Effective(2, abilityPower: 150, attack: 0)); // phép × AP/100
            Assert.AreEqual(0, TraitNumbers.Default.Tier("undead", "shred_enemy", 0)); // chưa kích hoạt
        }

        [Test]
        public void SameSeed_GivesIdenticalLog()
        {
            var a = Team(1, Mixed);
            var b = Team(1, Mixed.Reverse().ToArray());
            var r1 = CombatSimulator.Run(a, b, L0, L0, new SeededRandom(42));
            var r2 = CombatSimulator.Run(a, b, L0, L0, new SeededRandom(42));
            Assert.AreEqual(Log(r1), Log(r2));
            Assert.Greater(r1.Events.Count, 50);
        }

        [Test]
        public void Battle_Ends_AndUnitsNeverShareACell()
        {
            for (int seed = 1; seed <= 20; seed++)
            {
                var r = CombatSimulator.Run(Team(1, Mixed), Team(1, Mixed), L0, L0, new SeededRandom(seed));
                Assert.LessOrEqual(r.DurationMs, CombatSimulator.TimeLimitMs);
                Assert.AreEqual(CombatEventType.End, r.Events.Last().Type);

                var pos = new Dictionary<int, Cell>();
                foreach (var e in r.Events)
                {
                    if (e.Type == CombatEventType.Spawn || e.Type == CombatEventType.Move)
                    {
                        pos[e.Source] = e.To;
                        Assert.AreEqual(1, pos.Values.Count(c => c == e.To), $"seed {seed}: chồng ô tại {e.To} lúc {e.TimeMs}");
                    }
                    if (e.Type == CombatEventType.Death) pos.Remove(e.Target);
                }
            }
        }

        [Test]
        public void ThreeStarTeam_BeatsSameTeamAtOneStar()
        {
            int wins = 0;
            for (int seed = 1; seed <= 10; seed++)
            {
                var r = CombatSimulator.Run(Team(3, Mixed), Team(1, Mixed), L0, L0, new SeededRandom(seed), recordEvents: false);
                if (r.Winner == 0) wins++;
                Assert.AreEqual(0, r.SurvivorsB == 0 ? 0 : 1, "đội 1★ không được sống sót khi thua");
            }
            Assert.AreEqual(10, wins);
        }

        [Test]
        public void Traits_DwarfShieldAndKingdomHealth_ApplyAtStart()
        {
            var dwarves = Team(1, "dwarf_guard", "saboteur");
            var kingdom = Team(1, "shield_knight", "royal_archer");
            var r = CombatSimulator.Run(dwarves, kingdom, L0, L0, new SeededRandom(1));

            var guardUid = dwarves.Entries[0].Uid;
            Assert.IsTrue(r.Events.Any(e => e.TimeMs == 0 && e.Type == CombatEventType.Shield && e.Target == guardUid && e.Amount == TraitNumbers.Default.Get("dwarf", "shield_self", 1)));

            var knight = kingdom.Entries[0];
            var spawn = r.Events.First(e => e.Type == CombatEventType.Spawn && e.Source == knight.Uid);
            Assert.AreEqual(knight.Champion.MaxHp * (100 + TraitNumbers.Default.Get("kingdom", "health_self", 1)) / 100, spawn.Amount, "Vương Quốc 2: +máu");
        }

        [Test]
        public void Items_AmuletGivesShieldAndCcImmunity()
        {
            var knight = new ChampionInstance(_uids.Next(), _cat.FindChampion("shield_knight"));
            var p = new TftPlayer(0, "a");
            p.Put(Location.Bench(0), knight);
            p.ItemBench[0] = _cat.FindItem("amulet");
            new TftShop(p, new ChampionPool(_cat), new SeededRandom(1), _cat, _uids).Equip(0, Location.Bench(0));

            var a = new CombatSetup().Add(knight, new Cell(3, 3));
            var r = CombatSimulator.Run(a, Team(1, "gladiator"), L0, L0, new SeededRandom(1));
            Assert.IsTrue(r.Events.Any(e => e.Type == CombatEventType.Shield && e.Target == knight.Uid && e.Amount == 300));
            Assert.IsTrue(r.Events.Any(e => e.Type == CombatEventType.StatusOn && e.Target == knight.Uid && e.Status == StatusKind.CcImmune));
            Assert.IsFalse(r.Events.Any(e => e.Type == CombatEventType.StatusOn && e.Target == knight.Uid && e.Status == StatusKind.Stun && e.TimeMs < 4000));
        }

        [Test]
        public void EveryChampion_CastsItsAbility()
        {
            foreach (var def in _cat.Champions)
            {
                var me = new CombatSetup().Add(new ChampionInstance(_uids.Next(), def, 2), new Cell(3, 2));
                var golems = new CombatSetup();
                foreach (var col in new[] { 1, 3, 5 }) golems.Add(_cat.FindCreep("stone_golem"), new Cell(col, 3));
                var r = CombatSimulator.Run(me, golems, L0, L0, new SeededRandom(5));
                Assert.IsTrue(r.Events.Any(e => e.Type == CombatEventType.Cast && e.AbilityId == def.AbilityId), def.Id + " không dùng kỹ năng");
            }
        }

        [Test]
        public void Creeps_HaveNegativeUids_AndNoMana()
        {
            var creeps = new CombatSetup().Add(_cat.FindCreep("slime"), new Cell(2, 3)).Add(_cat.FindCreep("dire_wolf"), new Cell(4, 3));
            CollectionAssert.AreEqual(new[] { -1, -2 }, creeps.Entries.Select(e => e.Uid).ToArray());
            var r = CombatSimulator.Run(Team(2, "shield_knight", "royal_archer"), creeps, L0, L0, new SeededRandom(2));
            Assert.AreEqual(0, r.Winner);
            Assert.IsFalse(r.Events.Any(e => e.Type == CombatEventType.Mana && e.Source < 0));
        }
    }
}
