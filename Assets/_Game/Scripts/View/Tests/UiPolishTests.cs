using System;
using System.Collections;
using System.IO;
using System.Linq;
using Game.Data;
using Game.Net;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.TestTools;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Game.View.Tests
{
    public sealed class UiPolishTests
    {
        private GameObject _root;
        private UiSkin _skin;
        private GameLanguage _language;
        private bool? _layout;
        private string _clipboard;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _language = Localization.Language;
            _layout = ScreenLayout.Override;
            _clipboard = GUIUtility.systemCopyBuffer;
            yield return new EnterPlayMode();
            ScreenLayout.Override = false;
            _root = new GameObject("UI polish", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            _root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            ScreenLayout.ConfigureScaler(_root.GetComponent<CanvasScaler>(), false);
            _skin = AssetDatabase.LoadAssetAtPath<UiSkin>("Assets/_Game/Data/UiSkin.asset");
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Object.DestroyImmediate(_root);
            ScreenLayout.Override = _layout;
            Localization.SetLanguage(_language, false);
            GUIUtility.systemCopyBuffer = _clipboard;
            yield return new ExitPlayMode();
        }

        [Test]
        public void LeaderboardClearsStaleEntriesAndOffersRetryForFailures()
        {
            var view = LeaderboardView.Create((RectTransform)_root.transform, _skin);
            view.ShowLoading();
            Assert.That(Text(view, "Message").text, Is.EqualTo(Localization.Get("leaderboard_loading")));
            view.SetProfile(Profile());
            view.SetEntries(Entries());
            Assert.That(Text(view, "EntryRating9").text, Is.EqualTo("1030"));
            Assert.That(Text(view, "Place9").text, Is.EqualTo("#10"));
            view.ShowError();
            Assert.That(view.transform.Find("Panel/RankingTable/Entry0").gameObject.activeSelf, Is.False);
            Assert.That(Button(view, "RetryLeaderboard").gameObject.activeSelf, Is.True);
            int retries = 0;
            view.RetryRequested += () => retries++;
            Button(view, "RetryLeaderboard").onClick.Invoke();
            Assert.That(retries, Is.EqualTo(1));
            view.ShowLoading(); view.SetProfile(Profile()); view.SetEntries(Array.Empty<LeaderboardEntryDto>());
            Assert.That(Text(view, "Message").text, Is.EqualTo(Localization.Get("leaderboard_empty")));
            Assert.That(Button(view, "RetryLeaderboard").gameObject.activeSelf, Is.False);
            Assert.That(view.transform.Find("Panel/RankingTable/Entry9").gameObject.activeSelf, Is.False);
        }

        [Test]
        public void HelpInstructionsFitAndTheSettingsShortcutOpensTheSameModal()
        {
            var help = HelpView.Create((RectTransform)_root.transform, _skin);
            var menu = OnlineMenuView.Create((RectTransform)_root.transform, _skin);
            menu.HelpRequested += help.Show;
            Button(menu, "HowToPlay").onClick.Invoke();
            Assert.That(help.gameObject.activeSelf, Is.True);
            foreach (var language in new[] { GameLanguage.Vietnamese, GameLanguage.English })
            {
                Localization.SetLanguage(language, false);
                foreach (var body in help.GetComponentsInChildren<Text>().Where(t => t.name == "StepBody"))
                    Assert.That(body.preferredHeight, Is.LessThanOrEqualTo(body.rectTransform.rect.height), body.text);
            }
            Button(help, "CloseHelp").onClick.Invoke();
            Assert.That(help.gameObject.activeSelf, Is.False);
            var settings = AudioSettingsView.Create((RectTransform)_root.transform, _skin);
            settings.HelpRequested += help.Show;
            settings.Show(); Button(settings, "SettingsHelp").onClick.Invoke();
            Assert.That(help.gameObject.activeSelf, Is.True);
            Assert.That(settings.transform.Find("SettingsOverlay").gameObject.activeSelf, Is.True);
        }

        [Test]
        public void MutingRestoresTheChosenVolumeAndUpdatesPercentagesInBothLanguages()
        {
            var service = AudioService.Instance;
            float sfx = service.SfxVolume, music = service.MusicVolume;
            bool hadSfx = PlayerPrefs.HasKey("Audio.Sfx"), hadMusic = PlayerPrefs.HasKey("Audio.Music");
            try
            {
                var view = AudioSettingsView.Create((RectTransform)_root.transform, _skin);
                view.Show(); view.SfxSlider.value = 0.35f;
                Canvas.ForceUpdateCanvases();
                Assert.That(view.SfxSlider.handleRect.rect.height, Is.LessThanOrEqualTo(((RectTransform)view.SfxSlider.transform).rect.height));
                Assert.That(Text(view, "SfxPercentage").text, Is.EqualTo("35%"));
                Button(view, "MuteSfx").onClick.Invoke();
                Assert.That(service.SfxVolume, Is.Zero);
                Localization.SetLanguage(GameLanguage.English, false);
                Assert.That(Button(view, "MuteSfx").GetComponentInChildren<Text>().text, Is.EqualTo("Unmute"));
                Button(view, "MuteSfx").onClick.Invoke();
                Assert.That(service.SfxVolume, Is.EqualTo(0.35f));
                Assert.That(Text(view, "SfxPercentage").text, Is.EqualTo("35%"));
            }
            finally
            {
                service.SetSfxVolume(sfx); service.SetMusicVolume(music);
                if (!hadSfx) PlayerPrefs.DeleteKey("Audio.Sfx");
                if (!hadMusic) PlayerPrefs.DeleteKey("Audio.Music");
                PlayerPrefs.Save();
            }
        }

        [UnityTest]
        public IEnumerator CompletedScreensRenderInBothLanguagesOnDesktopAndCompactLayouts()
        {
            var configurations = new[] { new Vector2Int(1920, 1080), new Vector2Int(1024, 768), new Vector2Int(2340, 1080) };
            foreach (var size in configurations)
            {
                bool compact = size.x == 2340;
                ScreenLayout.Override = compact;
                var scaler = _root.GetComponent<CanvasScaler>();
                ScreenLayout.ConfigureScaler(scaler, compact);
                var canvas = _root.GetComponent<Canvas>();
                var cameraRoot = new GameObject("UI capture", typeof(Camera));
                var camera = cameraRoot.GetComponent<Camera>();
                camera.orthographic = true; camera.transform.position = new Vector3(0, 0, -10);
                camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = Ui.Dark;
                var target = new RenderTexture(size.x, size.y, 24);
                camera.targetTexture = target;
                canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 5;
                yield return null; Canvas.ForceUpdateCanvases();
                var parent = Ui.Rect("Screens", _root.transform).Stretch();
                var menu = OnlineMenuView.Create(parent, _skin);
                var help = HelpView.Create(parent, _skin);
                var ranking = LeaderboardView.Create(parent, _skin);
                var settings = AudioSettingsView.Create(parent, _skin);
                var result = GameOverView.Create(parent, _skin); result.Hide();
                var language = LanguageSelector.Create(parent, _skin);
                var status = StatusView.Create(parent, "ReconnectOverlay", "ReconnectMessage", "reconnect_hint", "CancelReconnect", () => { }, _skin);
                foreach (var lang in new[] { GameLanguage.Vietnamese, GameLanguage.English })
                {
                    Localization.SetLanguage(lang, false);
                    menu.ShowStart();
                    menu.NameInput.text = Localization.Get("default_player");
                    yield return Capture(camera, target, parent, "menu-" + lang, compact);
                    menu.SetBusy(true);
                    yield return Capture(camera, target, parent, "connecting-" + lang, compact);
                    menu.ShowStart("invalid_room");
                    yield return Capture(camera, target, parent, "menu-error-" + lang, compact);
                    help.Show();
                    yield return Capture(camera, target, parent, "help-" + lang, compact); help.Hide();
                    menu.ShowLobby(new LobbyDto { roomId = "ABC123", isPrivate = true, startsIn = -1, players = Players() }, "me", true);
                    Button(menu, "CopyRoom").onClick.Invoke();
                    yield return Capture(camera, target, parent, "lobby-" + lang, compact);
                    menu.ShowWaiting(true);
                    yield return Capture(camera, target, parent, "waiting-" + lang, compact);
                    ranking.ShowLoading();
                    yield return Capture(camera, target, parent, "ranking-loading-" + lang, compact);
                    ranking.SetProfile(Profile()); ranking.SetEntries(Entries());
                    yield return Capture(camera, target, parent, "ranking-" + lang, compact);
                    ranking.SetEntries(Array.Empty<LeaderboardEntryDto>());
                    yield return Capture(camera, target, parent, "ranking-empty-" + lang, compact);
                    ranking.ShowError();
                    yield return Capture(camera, target, parent, "ranking-error-" + lang, compact); ranking.Hide();
                    settings.Show();
                    yield return Capture(camera, target, parent, "settings-" + lang, compact); settings.Hide();
                    result.Show(new ResultDto { placement = 1, standings = Players(), ratingBefore = 1240, ratingAfter = 1270, tier = "platinum" }, "me");
                    yield return Capture(camera, target, parent, "result-" + lang, compact); result.Hide();
                    status.Message.text = Localization.Format("reconnecting", 2);
                    status.gameObject.SetActive(true);
                    yield return Capture(camera, target, parent, "reconnecting-" + lang, compact); status.gameObject.SetActive(false);
                }
                canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.worldCamera = null;
                camera.targetTexture = null; target.Release();
                Object.DestroyImmediate(target); Object.DestroyImmediate(cameraRoot); Object.DestroyImmediate(parent.gameObject);
            }
        }

        private IEnumerator Capture(Camera camera, RenderTexture target, RectTransform screens, string name, bool compact)
        {
            yield return new WaitForSecondsRealtime(0.2f);
            foreach (var text in screens.GetComponentsInChildren<Text>()) text.SetAllDirty();
            yield return null; Canvas.ForceUpdateCanvases();
            yield return null; Canvas.ForceUpdateCanvases(); camera.Render();
            foreach (var text in screens.GetComponentsInChildren<Text>().Where(t => t.isActiveAndEnabled && !string.IsNullOrWhiteSpace(t.text)))
            {
                var mesh = text.canvasRenderer.GetMesh();
                Assert.That(mesh, Is.Not.Null, name + ": " + text.name + " " + text.text);
                Assert.That(mesh.vertexCount, Is.GreaterThan(0), name + ": " + text.name + " " + text.text);
            }
            var previous = RenderTexture.active;
            RenderTexture.active = target;
            var texture = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0); texture.Apply();
            string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "../../ui-complete-previews"));
            Directory.CreateDirectory(folder);
            File.WriteAllBytes(Path.Combine(folder, name + "-" + (compact ? "compact-" : "") + target.width + "x" + target.height + ".png"), texture.EncodeToPNG());
            Object.DestroyImmediate(texture); RenderTexture.active = previous;
        }

        private static Button Button(Component root, string name) => root.GetComponentsInChildren<Button>(true).Single(b => b.name == name);
        private static Text Text(Component root, string name) => root.GetComponentsInChildren<Text>(true).Single(t => t.name == name);
        private static ProfileDto Profile() => new ProfileDto { id = "me", name = "Người chơi", rating = 1270, tier = "platinum", rank = 2,
            games = 25, firsts = 7, topTwo = 14, recent = new[] {
                new MatchHistoryDto { placement = 1, ratingBefore = 1240, ratingAfter = 1270, rounds = 13 },
                new MatchHistoryDto { placement = 3, ratingBefore = 1254, ratingAfter = 1240, rounds = 12 },
                new MatchHistoryDto { placement = 2, ratingBefore = 1241, ratingAfter = 1254, rounds = 14 },
                new MatchHistoryDto { placement = 4, ratingBefore = 1270, ratingAfter = 1241, rounds = 9 } } };
        private static LeaderboardEntryDto[] Entries() => Enumerable.Range(0, 10).Select(i => new LeaderboardEntryDto {
            id = i == 1 ? "me" : "p" + i, rank = i + 1, name = i == 1 ? "Người chơi" : "Đối thủ " + (i + 1),
            rating = 1300 - i * 30, tier = i < 2 ? "platinum" : i < 5 ? "gold" : "silver", games = i == 1 ? 25 : 50 - i, firsts = i == 1 ? 7 : 15 - i }).ToArray();
        private static PlayerSummaryDto[] Players() => new[] {
            new PlayerSummaryDto { id = "me", name = "Người chơi", hp = 8, wins = 6, placement = 1, connected = true },
            new PlayerSummaryDto { id = "p1", name = "Minh", hp = 0, wins = 4, placement = 2, connected = true, eliminated = true },
            new PlayerSummaryDto { id = "p2", name = "Bot Tý", hp = 0, wins = 3, placement = 3, isBot = true, eliminated = true },
            new PlayerSummaryDto { id = "p3", name = "Ngọc", hp = 0, wins = 2, placement = 4, connected = true, eliminated = true } };
    }
}
