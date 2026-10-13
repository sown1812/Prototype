using NUnit.Framework;

namespace Game.Logic.Tests
{
    public class RatingTests
    {
        [Test]
        public void Update_EqualRatings_WinnerGainsLoserLosesZeroSum()
        {
            var after = Rating.Update(new[] { 1000, 1000, 1000, 1000 }, new[] { 1, 2, 3, 4 });
            Assert.Greater(after[0], after[1]);
            Assert.Greater(after[1], after[2]);
            Assert.Greater(after[2], after[3]);
            Assert.AreEqual(4000, after[0] + after[1] + after[2] + after[3]);
            Assert.AreEqual(1020, after[0]);
            Assert.AreEqual(980, after[3]);
        }

        [Test]
        public void Update_UpsetGivesMorePoints_AndTiersAndFloorHold()
        {
            var upset = Rating.Update(new[] { 800, 1400 }, new[] { 1, 2 });
            var expected = Rating.Update(new[] { 1400, 800 }, new[] { 1, 2 });
            Assert.Greater(upset[0] - 800, expected[0] - 1400);
            Assert.AreEqual(0, Rating.Update(new[] { 0, 0 }, new[] { 2, 1 })[0]);
            Assert.AreEqual(1000, Rating.Update(new[] { 1000, 1000 }, new[] { 1, 1 })[0]);
            Assert.AreEqual("bronze", Rating.TierFor(899).Id);
            Assert.AreEqual("silver", Rating.TierFor(Rating.Start).Id);
            Assert.AreEqual("master", Rating.TierFor(2500).Id);
        }
    }
}
