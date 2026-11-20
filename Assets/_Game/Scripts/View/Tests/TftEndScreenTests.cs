using System.Collections;
using System.Linq;
using Game.Logic.Tft;
using Game.View.Tft;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Game.View.Tests
{
    /// <summary>Màn tổng kết ván (Chiến thắng / Top 4 / Bị loại), thông báo nổi và thống kê người chơi.</summary>
    public sealed class TftEndScreenTests
    {
        private GameLanguage _language;
        private int _games, _wins, _topFour, _best;
        private GameObject _root;

        // PlayMode: màn dựng bằng Destroy (không dùng được trong EditMode), và vào PlayMode làm nạp lại domain nên
        // trạng thái cần lưu phải đọc SAU khi vào PlayMode.
        [UnitySetUp]
        public IEnumerator SetUp()
        {
            yield return new EnterPlayMode();
            _language = Localization.Language;
            // Thống kê nằm trong PlayerPrefs của máy: lưu rồi trả lại để test không làm đổi thành tích người dùng.
            _games = PlayerPrefs.GetInt(TftProfileStats.GamesKey, 0); _wins = PlayerPrefs.GetInt(TftProfileStats.WinsKey, 0);
            _topFour = PlayerPrefs.GetInt(TftProfileStats.TopFourKey, 0); _best = PlayerPrefs.GetInt(TftProfileStats.BestKey, 0);
            TftProfileStats.Clear();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (_root != null) Object.DestroyImmediate(_root);
            Localization.SetLanguage(_language, false);
            PlayerPrefs.SetInt(TftProfileStats.GamesKey, _games); PlayerPrefs.SetInt(TftProfileStats.WinsKey, _wins);
            PlayerPrefs.SetInt(TftProfileStats.TopFourKey, _topFour); PlayerPrefs.SetInt(TftProfileStats.BestKey, _best);
            yield return new ExitPlayMode();
        }

        [Test]
        public void KindFor_SplitsPlacementsIntoVictoryTopFourAndDefeat()
        {
            Assert.That(TftEndScreen.KindFor(1), Is.EqualTo(TftEndScreen.Kind.Victory));
            foreach (int place in new[] { 2, 3, 4 }) Assert.That(TftEndScreen.KindFor(place), Is.EqualTo(TftEndScreen.Kind.Podium), "hạng " + place);
            foreach (int place in new[] { 5, 6, 7, 8 }) Assert.That(TftEndScreen.KindFor(place), Is.EqualTo(TftEndScreen.Kind.Defeat), "hạng " + place);
        }

        [Test]
        public void ProfileStats_RecordsGamesWinsTopFourAndBestPlacement()
        {
            Assert.That(TftProfileStats.Read().IsEmpty, Is.True);
            TftProfileStats.Record(6);
            TftProfileStats.Record(3);
            var after = TftProfileStats.Record(1);
            Assert.That(after.Games, Is.EqualTo(3));
            Assert.That(after.Wins, Is.EqualTo(1));
            Assert.That(after.TopFour, Is.EqualTo(2), "hạng 3 và hạng 1");
            Assert.That(after.Best, Is.EqualTo(1));
            Assert.That(TftProfileStats.Record(8).Best, Is.EqualTo(1), "hạng tệ hơn không kéo hạng tốt nhất xuống");
        }

        [Test]
        public void ProfileStats_IgnoresPlacementOutsideOneToEight()
        {
            TftProfileStats.Record(0);
            TftProfileStats.Record(9);
            Assert.That(TftProfileStats.Read().IsEmpty, Is.True);
        }

        [UnityTest]
        public IEnumerator EndScreen_ShowsEachKindAndOpensStandings()
        {
            foreach (GameLanguage language in new[] { GameLanguage.Vietnamese, GameLanguage.English })
            foreach (int place in new[] { 1, 3, 8 })
            {
                Localization.SetLanguage(language, false);
                _root = new GameObject("EndScreenTest", typeof(RectTransform));
                var viewport = (RectTransform)_root.transform; viewport.sizeDelta = new Vector2(1920, 1080);
                var match = new TftMatch(new TftMatchSettings { BotCount = 7 }, 20261101);
                match.PlayerById(0).Placement = place;

                var hud = _root.AddComponent<TftMatchHud>();
                hud.Build(viewport, () => { }, _ => { }, () => { }, () => { }, () => { }, () => { });
                hud.SetMode(true, false, true);
                hud.ShowResult(match, false);
                Canvas.ForceUpdateCanvases(); yield return null;

                Assert.That(hud.EndScreen.IsVisible, Is.True, $"hạng {place}: màn tổng kết hiện trước");
                Assert.That(hud.EndScreen.Current, Is.EqualTo(TftEndScreen.KindFor(place)));
                var title = viewport.GetComponentsInChildren<Text>(true).First(t => t.name == "Title" && t.GetComponentInParent<TftEndScreen>() != null);
                Assert.That(title.text, Is.Not.Empty);
                if (place == 1) Assert.That(title.text, Is.EqualTo(language == GameLanguage.Vietnamese ? "CHIẾN THẮNG" : "VICTORY"));
                // Hạng hiển thị đúng ở ô số liệu đầu tiên.
                Assert.That(viewport.GetComponentsInChildren<Text>(true).Any(t => t.text == "#" + place + "/8"), Is.True, "ô hạng #" + place);

                // Bấm "Bảng xếp hạng" → sang bảng 8 người, tắt màn tổng kết.
                Button(viewport, "EndStandings").onClick.Invoke();
                Assert.That(hud.EndScreen.IsVisible, Is.False);
                Assert.That(viewport.Find("TftMatchHud/ResultScreen").gameObject.activeSelf, Is.True);

                // Đổi ngôn ngữ khi đang xem bảng xếp hạng vẫn ở bảng xếp hạng, không nhảy ngược về màn tổng kết.
                Localization.SetLanguage(language == GameLanguage.Vietnamese ? GameLanguage.English : GameLanguage.Vietnamese, false);
                Assert.That(hud.EndScreen.IsVisible, Is.False);
                Assert.That(viewport.Find("TftMatchHud/ResultScreen").gameObject.activeSelf, Is.True);

                // Rời chế độ kết quả (chơi lại / về menu) thì màn tổng kết tắt hẳn.
                hud.SetMode(false, false, false);
                Assert.That(hud.EndScreen.IsVisible, Is.False);
                Object.DestroyImmediate(_root); _root = null;
            }
        }

        [UnityTest]
        public IEnumerator Toast_ShowsAndHidesWithoutBlockingInput()
        {
            _root = new GameObject("ToastTest", typeof(RectTransform));
            var viewport = (RectTransform)_root.transform; viewport.sizeDelta = new Vector2(1920, 1080);
            var hud = _root.AddComponent<TftMatchHud>();
            hud.Build(viewport, () => { }, _ => { }, () => { }, () => { }, () => { }, () => { });
            hud.SetMode(true, true, false);
            hud.Announce("GIAI ĐOẠN 2", "Vòng 2-1", TftToast.Tone.Info, "icon_pve", false);
            yield return null;
            var toast = _root.GetComponent<TftToast>();
            Assert.That(toast.IsVisible, Is.True);
            Assert.That(toast.Title, Is.EqualTo("GIAI ĐOẠN 2"));
            Assert.That(viewport.GetComponentsInChildren<Graphic>(true).Where(g => g.GetComponentInParent<TftToast>() != null && g.raycastTarget), Is.Empty,
                "thông báo không được chặn thao tác bên dưới");
            hud.SetMode(false, false, false); // rời trận: thông báo cũ không được treo lại ở màn khác
            Assert.That(toast.IsVisible, Is.False);
        }

        private static Button Button(Component root, string name) => root.GetComponentsInChildren<Button>(true).Single(b => b.name == name);
    }
}
