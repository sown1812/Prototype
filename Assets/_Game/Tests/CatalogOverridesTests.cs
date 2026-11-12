using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Game.Logic.Tft;
using NUnit.Framework;

namespace Game.Logic.Tests
{
    /// <summary>AB0: bảng số theo catalog của trận + ghi đè từ JSON (AUTO_BALANCE.md, adapter TFT).</summary>
    public class CatalogOverridesTests
    {
        private static readonly IUnitBrain L0 = new RuleBrain();

        private static readonly string[] Mixed =
            { "shield_knight", "werewolf", "treant", "panther", "royal_archer", "court_mage", "sprite", "bone_archer" };

        private static CombatSetup Team(TftCatalog cat, int uidBase, int star, params string[] ids)
        {
            var s = new CombatSetup();
            for (int i = 0; i < ids.Length; i++)
                s.Add(new ChampionInstance(uidBase + i, cat.FindChampion(ids[i]), star), new Cell(i % 7, 3 - i / 7));
            return s;
        }

        private static string Fight(TftCatalog cat, int seed)
        {
            var a = Team(cat, 1, 2, Mixed);
            var b = Team(cat, 100, 2, Mixed.Reverse().ToArray());
            var r = CombatSimulator.Run(a, b, L0, L0, new SeededRandom(seed), true, cat);
            return string.Join("|", r.Events.Select(e => e.ToString()));
        }

        private const string Buffed = @"{
            ""ability"": { ""court_mage"": { ""damage"": [400, 600, 900] }, ""sprite"": { ""heal"": 300 } },
            ""trait/kingdom/health_self"": [40, 50],
            ""item/greatblade/damage_dealt"": 35,
            ""champion/shield_knight/max_hp"": 900,
            ""item_stat/sword/attack"": 15,
            ""creep/slime/armor"": 0
        }";

        [Test]
        public void Parse_AcceptsFlatAndNested_AndRejectsBadInput()
        {
            var o = CatalogOverrides.Parse(Buffed);
            CollectionAssert.AreEqual(new[] { 400, 600, 900 }, o["ability/court_mage/damage"]);
            CollectionAssert.AreEqual(new[] { 300 }, o["ability/sprite/heal"]);
            CollectionAssert.AreEqual(new[] { 40, 50 }, o["trait/kingdom/health_self"]);
            Assert.AreEqual(7, o.Count);
            CollectionAssert.AreEqual(new[] { 12 }, CatalogOverrides.Parse("{\"champion/whelp/armor\": 12.0}")["champion/whelp/armor"]);

            Assert.Throws<FormatException>(() => CatalogOverrides.Parse("{\"champion/whelp/armor\": 1.5}"));
            Assert.Throws<FormatException>(() => CatalogOverrides.Parse("{\"a/b/c\": 1, \"a/b/c\": 2}"));
            Assert.Throws<FormatException>(() => CatalogOverrides.Parse("{\"a/b/c\": 1"));
        }

        [Test]
        public void Apply_ChangesExactlyTheNamedNumbers_AndLeavesBaseUntouched()
        {
            var baseCat = TftCatalog.Default;
            var cat = CatalogOverrides.Apply(baseCat, Buffed);

            Assert.AreEqual(600, cat.AbilityNumbers.Get("court_mage", "damage", 2));
            Assert.AreEqual(300, cat.AbilityNumbers.Get("sprite", "heal", 3), "một số → áp mọi bậc");
            Assert.AreEqual(300, cat.AbilityNumbers.Get("sprite", "heal", 1));
            Assert.AreEqual(50, cat.TraitNumbers.Get("kingdom", "health_self", 2));
            Assert.AreEqual(35, cat.ItemNumbers.Value("greatblade", "damage_dealt"));
            Assert.AreEqual(900, cat.FindChampion("shield_knight").MaxHp);
            Assert.AreEqual(15, cat.FindItem("sword").Attack);
            Assert.AreEqual(0, cat.FindCreep("slime").Armor);
            Assert.AreEqual(ValueKind.Magic, cat.AbilityNumbers.Find("court_mage", "damage").Kind, "giữ nguyên loại số");

            // Phần không ghi đè vẫn là số gốc; bản gốc và bảng Default không đổi.
            Assert.AreEqual(baseCat.AbilityNumbers.Get("lich", "damage", 2), cat.AbilityNumbers.Get("lich", "damage", 2));
            Assert.AreSame(baseCat.FindChampion("gladiator"), cat.FindChampion("gladiator"));
            Assert.AreEqual(315, AbilityNumbers.Default.Get("court_mage", "damage", 2));
            Assert.AreEqual(150, AbilityNumbers.Default.Get("sprite", "heal", 1));
            Assert.AreEqual(20, TraitNumbers.Default.Get("kingdom", "health_self", 2));
            Assert.AreEqual(20, ItemNumbers.Default.Value("greatblade", "damage_dealt"));
            Assert.AreEqual(10, baseCat.FindItem("sword").Attack);
            Assert.AreSame(baseCat, CatalogOverrides.Apply(baseCat, "  "));
        }

        [Test]
        public void Apply_RejectsUnknownPathsAndWrongTierCounts()
        {
            var c = TftCatalog.Default;
            Assert.Throws<ArgumentException>(() => CatalogOverrides.Apply(c, "{\"ability/court_mage/dmg\": 1}"));
            Assert.Throws<ArgumentException>(() => CatalogOverrides.Apply(c, "{\"ability/nobody/damage\": 1}"));
            Assert.Throws<ArgumentException>(() => CatalogOverrides.Apply(c, "{\"ability/court_mage/damage\": [1, 2]}"));
            Assert.Throws<ArgumentException>(() => CatalogOverrides.Apply(c, "{\"champion/whelp/speed\": 1}"));
            Assert.Throws<ArgumentException>(() => CatalogOverrides.Apply(c, "{\"champion/whelp/armor\": [1, 2]}"));
            Assert.Throws<ArgumentException>(() => CatalogOverrides.Apply(c, "{\"weather/rain/amount\": 1}"));
            Assert.Throws<ArgumentException>(() => CatalogOverrides.Apply(c, "{\"ability/court_mage\": 1}"));
        }

        [Test]
        public void Enumerate_CoversEveryParameter_AndIdentityOverrideChangesNothing()
        {
            var baseCat = TftCatalog.Default;
            var all = CatalogOverrides.Enumerate(baseCat).ToDictionary(p => p.Key, p => p.Value);
            Assert.AreEqual(baseCat.Champions.Count * CatalogOverrides.ChampionStats.Length
                            + baseCat.Items.Count * CatalogOverrides.ItemStats.Length
                            + baseCat.Creeps.Count * CatalogOverrides.CreepStats.Length
                            + baseCat.AbilityNumbers.Ids.Sum(id => baseCat.AbilityNumbers.For(id).Count)
                            + baseCat.TraitNumbers.Ids.Sum(id => baseCat.TraitNumbers.For(id).Count)
                            + baseCat.ItemNumbers.Ids.Sum(id => baseCat.ItemNumbers.For(id).Count), all.Count);
            CollectionAssert.AreEqual(new[] { 210, 315, 500 }, all["ability/court_mage/damage"]);

            // Ghi đè bằng đúng số hiện tại → catalog mới cho nhật ký giống hệt.
            var same = CatalogOverrides.Apply(baseCat, all);
            Assert.AreNotSame(baseCat, same);
            for (int seed = 1; seed <= 5; seed++) Assert.AreEqual(Fight(baseCat, seed), Fight(same, seed));
        }

        [Test]
        public void DefaultCatalog_GivesSameLogAsOmittingIt()
        {
            var a = Team(TftCatalog.Default, 1, 1, Mixed);
            var b = Team(TftCatalog.Default, 100, 1, Mixed);
            for (int seed = 1; seed <= 5; seed++)
            {
                var r1 = CombatSimulator.Run(a, b, L0, L0, new SeededRandom(seed));
                var r2 = CombatSimulator.Run(a, b, L0, L0, new SeededRandom(seed), true, TftCatalog.Default);
                Assert.AreEqual(string.Join("|", r1.Events.Select(e => e.ToString())), string.Join("|", r2.Events.Select(e => e.ToString())));
            }
        }

        [Test]
        public void Override_ChangesCombat_ThroughTheMatchCatalog()
        {
            var cat = CatalogOverrides.Apply(TftCatalog.Default, Buffed);
            Assert.AreNotEqual(Fight(TftCatalog.Default, 3), Fight(cat, 3));

            // Kỹ năng đọc số của catalog trận: tắt sát thương Pháp Sư Triều Đình → không còn đòn phép nào của nó gây sát thương.
            var silent = CatalogOverrides.Apply(TftCatalog.Default, "{\"ability/court_mage/damage\": 0}");
            var mage = new CombatSetup().Add(new ChampionInstance(1, silent.FindChampion("court_mage"), 2), new Cell(3, 0));
            var dummy = new CombatSetup().Add(silent.FindCreep("stone_golem"), new Cell(3, 3));
            var r = CombatSimulator.Run(mage, dummy, L0, L0, new SeededRandom(1), true, silent);
            Assert.IsTrue(r.Events.Any(e => e.Type == CombatEventType.Cast && e.Source == 1), "phải có lần niệm phép");
            Assert.IsFalse(r.Events.Any(e => e.Type == CombatEventType.Damage && e.Target < 0 && e.Amount > 0 && e.DamageType == DamageType.Magic));
            var normal = CombatSimulator.Run(mage, dummy, L0, L0, new SeededRandom(1), true, TftCatalog.Default);
            Assert.IsTrue(normal.Events.Any(e => e.Type == CombatEventType.Damage && e.Target < 0 && e.Amount > 0 && e.DamageType == DamageType.Magic),
                "đối chứng: số mặc định thì phép có gây sát thương");
        }

        [Test]
        public void TwoCatalogs_RunInParallel_WithoutLeaking()
        {
            var a = TftCatalog.Default;
            var b = CatalogOverrides.Apply(a, Buffed);
            var expectA = Enumerable.Range(1, 6).Select(s => Fight(a, s)).ToArray();
            var expectB = Enumerable.Range(1, 6).Select(s => Fight(b, s)).ToArray();

            var got = new string[24];
            Parallel.For(0, got.Length, i => got[i] = Fight(i % 2 == 0 ? a : b, 1 + (i / 2) % 6));
            for (int i = 0; i < got.Length; i++)
                Assert.AreEqual(i % 2 == 0 ? expectA[(i / 2) % 6] : expectB[(i / 2) % 6], got[i], "trận " + i);

            // Cả ván 8 bot: ván dùng catalog ghi đè vẫn tất định và khác ván mặc định.
            Assert.AreEqual(PlayMatch(b, 5), PlayMatch(b, 5));
            Assert.AreNotEqual(PlayMatch(a, 5), PlayMatch(b, 5));
        }

        private static string PlayMatch(TftCatalog cat, int seed)
        {
            var match = new TftMatch(new TftMatchSettings { BotCount = TftRules.MaxPlayers, Catalog = cat }, seed);
            for (int i = 0; i < match.Players.Count; i++)
                match.SetAgent(i, new TftBot(BotDifficulty.Normal, new SeededRandom(seed * 31 + i)));
            var log = new List<string>();
            while (match.Phase != TftPhase.Ended && match.Round <= 12)
            {
                foreach (var c in match.EndPrep())
                    log.Add(c.PlayerA + ">" + c.Result.Winner + ":" + c.Result.DurationMs);
                match.FinishRound();
            }
            return string.Join(",", log);
        }
    }
}
