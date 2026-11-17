using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Game.Data;
using Game.Logic;
using Game.Net;
using Game.Online;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.TestTools;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Game.View.Tests
{
    public sealed class OnlineFlowTests
    {
        private GameObject _root;
        private UnitDatabase _db;
        private UiSkin _skin;
        private string _savedName, _savedServer;
        private bool _hadName, _hadServer;
        private float _oldScale;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _savedName = PlayerPrefs.GetString(OnlineMenuView.NamePreference);
            _savedServer = PlayerPrefs.GetString(OnlineMenuView.ServerPreference);
            _hadName = PlayerPrefs.HasKey(OnlineMenuView.NamePreference);
            _hadServer = PlayerPrefs.HasKey(OnlineMenuView.ServerPreference);
            yield return new EnterPlayMode();
            Localization.SetLanguage(GameLanguage.Vietnamese, false);
            _oldScale = Time.timeScale;
            _root = new GameObject("Online test", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            _root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            _root.GetComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            _root.GetComponent<CanvasScaler>().referenceResolution = new Vector2(1920, 1080);
            _root.GetComponent<CanvasScaler>().screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            _db = AssetDatabase.LoadAssetAtPath<UnitDatabase>("Assets/_Game/Data/UnitDatabase.asset");
            _skin = AssetDatabase.LoadAssetAtPath<UiSkin>("Assets/_Game/Data/UiSkin.asset");
        }
        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = _oldScale;
            Object.DestroyImmediate(_root);
            if (_hadName) PlayerPrefs.SetString(OnlineMenuView.NamePreference, _savedName); else PlayerPrefs.DeleteKey(OnlineMenuView.NamePreference);
            if (_hadServer) PlayerPrefs.SetString(OnlineMenuView.ServerPreference, _savedServer); else PlayerPrefs.DeleteKey(OnlineMenuView.ServerPreference);
            PlayerPrefs.Save();
            Localization.SetLanguage(GameLanguage.Vietnamese, false);
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator OnlineFlowWaitsForServerAndReplaysFromTheReceiversSide()
        {
            var fake = new FakeSession(_db);
            var view = OnlineGameController.Create((RectTransform)_root.transform, _db, _skin, () => fake);
            LanguageSelector.Create((RectTransform)_root.transform, _skin);
            view.Menu.NameInput.text = "Kiểm thử";
            view.Menu.ServerInput.text = "ws://localhost:5080/ws";
            Button(view.Menu, "FindMatch").onClick.Invoke();
            Assert.That(fake.QuickMatches, Is.EqualTo(1));
            Assert.That(PlayerPrefs.GetString(OnlineMenuView.NamePreference), Is.EqualTo("Kiểm thử"));
            var players = Players();
            fake.EmitLobby(new LobbyDto {roomId = "ABC123", startsIn = 12, players = players.Take(2).ToArray()});
            Assert.That(view.Menu.GetComponentsInChildren<Text>().Count(t => t.name == "PlayerName"), Is.EqualTo(4));
            Assert.That(Text(view.Menu, "RoomCode").text, Does.Contain("ABC123"));
            yield return Capture("online-lobby-Vietnamese");
            fake.Emit(State("Prep", 11, players));
            Assert.That(view.Prep.gameObject.activeSelf, Is.True);
            Assert.That(view.Players.gameObject.activeSelf, Is.True);
            Assert.That(view.Prep.GetComponentsInChildren<Text>().Any(t => t.name == "Tier" && t.text == "6"), Is.True);
            // Buy is predicted at once, then an authoritative rejection corrects the board and gold.
            Button(view.Prep, "Shop0").onClick.Invoke(); Button(view.Prep, "Board0").onClick.Invoke();
            Assert.That(fake.Messages.Last().type, Is.EqualTo(MsgType.Buy));
            Assert.That(fake.Shop.State.Board[0].Def.Id, Is.EqualTo("dragon"));
            var rejected = State("Prep", 11, players); rejected.lastResult = ShopResult.NotEnoughGold.ToString();
            fake.Emit(rejected);
            Assert.That(fake.Shop.State.Board[0], Is.Null);
            Assert.That(Text(view.Prep, "Message").text, Is.EqualTo(Localization.Get("error_gold")));
            Button(view.Prep, "Ready").onClick.Invoke();
            Assert.That(fake.Readies, Is.EqualTo(1));
            Assert.That(Button(view.Prep, "Ready").interactable, Is.False);
            var ready = State("Prep", 11, players); ready.ready = true; ready.players[0].ready = true; fake.Emit(ready);
            Assert.That(Button(view.Prep, "Ready").GetComponentInChildren<Text>().text, Is.EqualTo("Huỷ sẵn sàng"));
            Localization.SetLanguage(GameLanguage.English, false);
            Assert.That(Button(view.Prep, "Ready").GetComponentInChildren<Text>().text, Is.EqualTo("Unready"));
            Button(view.Prep, "Ready").onClick.Invoke();
            Assert.That(fake.Readies, Is.EqualTo(2));
            // EditMode không chạy MonoBehaviour.Update; cảnh báo lệch dữ liệu cũng được cập nhật mỗi khi nhận state mới,
            // nên đẩy một state (giữ trạng thái đã sẵn sàng) thay vì chờ một frame Update.
            fake.DefsMatch = false;
            var mismatched = State("Prep", 11, players); mismatched.ready = true; mismatched.players[0].ready = true; fake.Emit(mismatched);
            yield return null;
            Assert.That(view.GetComponentsInChildren<Text>().Any(t => t.text == Localization.Get("data_mismatch")), Is.True);
            yield return Capture("online-prep-English");
            var a = new BattleUnit(0, BattleSide.A, _db.Find("ant").ToDef(), 2, 2);
            var b = new BattleUnit(100, BattleSide.B, _db.Find("phoenix").ToDef(), 6, 7);
            var token = new BattleUnit(200, BattleSide.B, SummonDefs.PhoenixChick, 3, 3);
            var replay = new BattleResult(new List<BattleEvent> {BattleEvent.SummonEvent(100, token, 1), BattleEvent.EndEvent(BattleOutcome.SideBWins)}, BattleOutcome.SideBWins, 0, new[] {new BattleUnitSnapshot(a)}, new[] {new BattleUnitSnapshot(b)});
            var dto = new BattleDto {round = 11, selfIsA = false, opponentName = "Đối thủ", ghost = true, outcome = "win", hpLoss = 0};
            fake.EmitBattle(dto, replay);
            fake.Emit(State("Battle", 11, players));
            Assert.That(view.Prep.gameObject.activeSelf, Is.False);
            Assert.That(view.Players.gameObject.activeSelf, Is.True);
            Assert.That(Text(view.Battle, "Enemy").text, Is.EqualTo("Đối thủ (ghost)"));
            float deadline = Time.realtimeSinceStartup + 12;
            while (fake.BattleDones == 0 && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(fake.BattleDones, Is.EqualTo(1));
            Assert.That(view.Prep.gameObject.activeSelf, Is.False, "Replay completion must not start the next round locally.");
            var units = view.Battle.GetComponentsInChildren<UnitView>();
            Assert.That(units.Single(u => u.BattleId == 100).Rect.anchoredPosition.x, Is.LessThan(0));
            Assert.That(units.Single(u => u.BattleId == 0).Rect.anchoredPosition.x, Is.GreaterThan(0));
            Assert.That(units.Single(u => u.BattleId == 200).Rect.anchoredPosition.x, Is.LessThan(units.Single(u => u.BattleId == 100).Rect.anchoredPosition.x));
            Assert.That(units.Single(u => u.BattleId == 200).transform.Find("Body").localScale.x, Is.GreaterThan(0));
            yield return Capture("online-battle-English");
            fake.EmitBattle(dto, replay); yield return null;
            Assert.That(fake.BattleDones, Is.EqualTo(1), "Duplicate battle must not replay or acknowledge twice.");
            fake.Emit(State("Prep", 12, players));
            Assert.That(view.Prep.gameObject.activeSelf, Is.True);
            players[0].eliminated = true; players[0].hp = 0; players[0].placement = 3;
            fake.Emit(State("Prep", 13, players));
            Assert.That(view.Prep.gameObject.activeSelf, Is.False);
            Assert.That(view.Players.gameObject.activeSelf, Is.True);
            Assert.That(Text(view.Menu, "MenuTitle").text, Is.EqualTo(Localization.Get("eliminated_title")));
            players[1].placement = 1; players[2].placement = 2; players[3].placement = 4;
            fake.EmitResult(new ResultDto {placement = 3, standings = players.OrderBy(p => p.placement).ToArray()});
            Assert.That(Text(view.Result, "Title").text, Is.EqualTo("Rank #3"));
            Assert.That(view.Result.GetComponentsInChildren<Text>().Count(t => t.name == "PlayerName"), Is.EqualTo(4));
            yield return Capture("online-result-English");
            Localization.SetLanguage(GameLanguage.Vietnamese, false);
            Assert.That(Text(view.Result, "Title").text, Is.EqualTo("Hạng #3"));
            yield return Capture("online-result-Vietnamese");
        }

        [Test]
        public void ValidationDisconnectAndNewMatchDoNotLeaveOldSubscriptions()
        {
            var created = new List<FakeSession>();
            var view = OnlineGameController.Create((RectTransform)_root.transform, _db, _skin, () => { var s = new FakeSession(_db); created.Add(s); return s; });
            view.Menu.ServerInput.text = "https://example.invalid";
            Button(view.Menu, "FindMatch").onClick.Invoke();
            Assert.That(created, Is.Empty);
            Assert.That(Text(view.Menu, "MenuMessage").text, Is.EqualTo(Localization.Get("invalid_server")));
            view.Menu.ServerInput.text = "ws://localhost:5080/ws";
            view.FindMatch();
            created[0].Drop();
            Assert.That(created[0].Disposed, Is.True);
            Assert.That(Text(view.Menu, "MenuMessage").text, Is.EqualTo(Localization.Get("disconnected")));
            Localization.SetLanguage(GameLanguage.English, false);
            Assert.That(Text(view.Menu, "MenuMessage").text, Is.EqualTo(Localization.Get("disconnected")));
            view.FindMatch();
            created[0].EmitLobby(new LobbyDto {roomId = "OLD"});
            Assert.That(Text(view.Menu, "MenuTitle").text, Is.EqualTo(Localization.Get("online_title")));
            created[1].EmitResult(new ResultDto {placement = 1, standings = Players()});
            Button(view.Result, "Restart").onClick.Invoke();
            Assert.That(created.Count, Is.EqualTo(3));
            Assert.That(created[1].Disposed, Is.True);
            created[2].Fail("server error");
            Assert.That(Text(view.Menu, "MenuMessage").text, Is.EqualTo(Localization.Get("server_error")));
        }

        [UnityTest]
        public IEnumerator ServerClockOnlyChangesTheDisplayWhenItExpires()
        {
            var fake = new FakeSession(_db);
            var view = OnlineGameController.Create((RectTransform)_root.transform, _db, _skin, () => fake);
            view.Menu.ServerInput.text = "ws://localhost:5080/ws"; view.FindMatch();
            var state = State("Prep", 1, Players()); state.timeLeft = 0.05f; fake.Emit(state);
            yield return new WaitForSecondsRealtime(0.15f);
            Assert.That(fake.Readies, Is.EqualTo(0));
            Assert.That(view.Prep.gameObject.activeSelf, Is.True);
            Assert.That(view.GetComponentsInChildren<Text>().Any(t => t.name == "Value" && t.text == "0s"), Is.True);
        }

        [UnityTest]
        public IEnumerator PrivateLobbyOnlyLetsTheHostStartAndCopiesTheRoomCode()
        {
            var fake = new FakeSession(_db);
            var view = OnlineGameController.Create((RectTransform)_root.transform, _db, _skin, () => fake);
            view.Menu.ServerInput.text = "ws://localhost:5080/ws";
            yield return Capture("private-menu-Vietnamese");
            Localization.SetLanguage(GameLanguage.English, false);
            yield return Capture("private-menu-English");
            Button(view.Menu, "CreateRoom").onClick.Invoke();
            Assert.That(fake.CreatedRooms, Is.EqualTo(1)); Assert.That(fake.QuickMatches, Is.Zero);
            var lobby = new LobbyDto { roomId = "ABC123", isPrivate = true, startsIn = -1, players = Players().Take(2).ToArray() };
            fake.EmitLobby(lobby);
            Assert.That(Button(view.Menu, "StartRoom").gameObject.activeSelf, Is.False);
            Assert.That(Text(view.Menu, "LobbyCountdown").text, Is.EqualTo(Localization.Get("waiting_host")));
            fake.IsHost = true; fake.EmitLobby(lobby);
            Assert.That(Button(view.Menu, "StartRoom").gameObject.activeSelf, Is.True);
            Button(view.Menu, "StartRoom").onClick.Invoke(); Assert.That(fake.RoomStarts, Is.EqualTo(1));
            string clipboard = GUIUtility.systemCopyBuffer;
            try { Button(view.Menu, "CopyRoom").onClick.Invoke(); Assert.That(GUIUtility.systemCopyBuffer, Is.EqualTo("ABC123")); }
            finally { GUIUtility.systemCopyBuffer = clipboard; }
            yield return Capture("private-lobby-English");
            Localization.SetLanguage(GameLanguage.Vietnamese, false);
            Assert.That(Text(view.Menu, "LobbyCountdown").text, Is.EqualTo("Chờ chủ phòng bắt đầu"));
            yield return Capture("private-lobby-Vietnamese");
        }

        [Test]
        public void JoiningValidatesAndNormalizesTheCodeBeforeConnecting()
        {
            var fake = new FakeSession(_db);
            var view = OnlineGameController.Create((RectTransform)_root.transform, _db, _skin, () => fake);
            view.Menu.ServerInput.text = "ws://localhost:5080/ws";
            view.Menu.RoomInput.text = "ABC"; Button(view.Menu, "JoinRoom").onClick.Invoke();
            Assert.That(view.Session, Is.Null); Assert.That(Text(view.Menu, "MenuMessage").text, Is.EqualTo(Localization.Get("invalid_room")));
            view.Menu.RoomInput.text = "a!c123"; Button(view.Menu, "JoinRoom").onClick.Invoke(); Assert.That(view.Session, Is.Null);
            view.Menu.RoomInput.text = "abc123"; Button(view.Menu, "JoinRoom").onClick.Invoke();
            Assert.That(fake.JoinedCode, Is.EqualTo("ABC123")); Assert.That(fake.QuickMatches, Is.Zero);
        }

        [UnityTest]
        public IEnumerator RejoinRestartsAnInterruptedReplayAndKeepsActionsBlockedUntilServerState()
        {
            var fake = new FakeSession(_db);
            var view = OnlineGameController.Create((RectTransform)_root.transform, _db, _skin, () => fake);
            view.Menu.ServerInput.text = "ws://localhost:5080/ws"; view.FindMatch();
            fake.Emit(State("Prep", 2, Players()));
            var replay = EmptyReplay(BattleOutcome.Draw);
            var dto = new BattleDto { round = 2, selfIsA = true, outcome = "draw" };
            fake.EmitBattle(dto, replay);
            fake.EmitReconnect(1); fake.EmitReconnect(2);
            Assert.That(view.transform.Find("ReconnectOverlay").gameObject.activeSelf, Is.True);
            Assert.That(view.Battle.gameObject.activeSelf, Is.False);
            Assert.That(Button(view.Prep, "Ready").interactable, Is.False);
            Localization.SetLanguage(GameLanguage.English, false);
            Assert.That(Text(view, "ReconnectMessage").text, Is.EqualTo("Reconnecting… (attempt 2/3)"));
            yield return Capture("reconnecting-English");
            fake.EmitRejoined();
            Assert.That(view.transform.Find("ReconnectOverlay").gameObject.activeSelf, Is.False);
            fake.Emit(State("Battle", 2, Players())); fake.EmitBattle(dto, replay); fake.EmitBattle(dto, replay);
            Assert.That(view.Battle.gameObject.activeSelf, Is.True);
            float deadline = Time.realtimeSinceStartup + 10;
            while (fake.BattleDones == 0 && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(fake.BattleDones, Is.EqualTo(1)); Assert.That(fake.QuickMatches, Is.EqualTo(1));
            fake.EmitReconnect(3); fake.Drop();
            Assert.That(view.transform.Find("ReconnectOverlay").gameObject.activeSelf, Is.False);
            Assert.That(fake.Disposed, Is.True);
            fake.EmitReconnect(1);
            Assert.That(view.transform.Find("ReconnectOverlay").gameObject.activeSelf, Is.False, "Disposed sessions must be unsubscribed.");
        }

        [UnityTest]
        public IEnumerator EliminatedPlayersChooseASubjectAndCanSwitchReplayInTheSameRound()
        {
            var fake = new FakeSession(_db);
            var view = OnlineGameController.Create((RectTransform)_root.transform, _db, _skin, () => fake);
            view.Menu.ServerInput.text = "ws://localhost:5080/ws"; view.FindMatch();
            var players = Players(); players[0].eliminated = true; players[0].hp = 0;
            var state = State("Battle", 4, players); state.hp = 0; fake.Emit(state);
            Assert.That(Button(view.Players, "Player0").interactable, Is.False);
            Button(view.Players, "Player0").onClick.Invoke(); Assert.That(fake.WatchedPlayers, Is.Empty);
            Button(view.Players, "Player1").onClick.Invoke(); Assert.That(fake.WatchedPlayers, Is.EqualTo(new[] { "other" }));
            var dto = new BattleDto { round = 4, spectating = true, subjectId = "other", subjectName = "Đối thủ", opponentName = "Bot", outcome = "loss", hpLoss = 3 };
            fake.EmitBattle(dto, EmptyReplay(BattleOutcome.SideAWins));
            Assert.That(Text(view.Battle, "You").text, Is.EqualTo("Đang xem: Đối thủ"));
            dto.subjectId = "bot"; dto.subjectName = "Bot Tý";
            fake.EmitBattle(dto, EmptyReplay(BattleOutcome.SideAWins));
            Assert.That(Text(view.Battle, "You").text, Is.EqualTo("Đang xem: Bot Tý"));
            Localization.SetLanguage(GameLanguage.English, false);
            Assert.That(Text(view.Battle, "You").text, Is.EqualTo("Watching: Bot Tý"));
            float deadline = Time.realtimeSinceStartup + 10;
            while (fake.BattleDones == 0 && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(Text(view.Battle, "Banner").text, Is.EqualTo(Localization.Get("loss_plain")));
            Assert.That(fake.Shop.State.Hp, Is.Zero); Assert.That(fake.BattleDones, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator LeaderboardShowsServerRankingAndResultShowsRatingChange()
        {
            var fake = new FakeSession(_db);
            var view = OnlineGameController.Create((RectTransform)_root.transform, _db, _skin, () => fake);
            view.Menu.ServerInput.text = "ws://localhost:5080/ws";
            Button(view.Menu, "OpenLeaderboard").onClick.Invoke();
            Assert.That(fake.ProfileRequests, Is.EqualTo(1)); Assert.That(fake.LeaderboardRequests, Is.EqualTo(1)); Assert.That(fake.QuickMatches, Is.Zero);
            Assert.That(view.Leaderboard.gameObject.activeSelf, Is.True);
            Assert.That(Text(view.Leaderboard, "Message").text, Is.EqualTo(Localization.Get("leaderboard_loading")));
            fake.EmitProfile(new ProfileDto { id = "me", name = "Kiểm thử", rating = 1120, tier = "gold", rank = 2, games = 5, firsts = 2, topTwo = 3,
                recent = new[] { new MatchHistoryDto { placement = 1, ratingBefore = 1100, ratingAfter = 1120, rounds = 13 } } });
            fake.EmitLeaderboard(new[] {
                new LeaderboardEntryDto { rank = 1, id = "top", name = "Minh", rating = 1310, tier = "platinum", games = 9, firsts = 5 },
                new LeaderboardEntryDto { rank = 2, id = "me", name = "Kiểm thử", rating = 1120, tier = "gold", games = 5, firsts = 2 } });
            Assert.That(Text(view.Leaderboard, "Profile").text, Is.EqualTo("Bạn: 1120 điểm · Vàng · hạng #2"));
            Assert.That(Text(view.Leaderboard, "Row0").text, Does.Contain("Minh"));
            Assert.That(Text(view.Leaderboard, "EntryTier0").text, Is.EqualTo("Bạch kim"));
            Assert.That(Text(view.Leaderboard, "Recent0").text, Does.Contain("1100 → 1120"));
            Assert.That(Text(view.Leaderboard, "Message").text, Is.Empty);
            yield return Capture("leaderboard-Vietnamese");
            Localization.SetLanguage(GameLanguage.English, false);
            Assert.That(Text(view.Leaderboard, "Profile").text, Is.EqualTo("You: 1120 pts · Gold · rank #2"));
            yield return Capture("leaderboard-English");
            Button(view.Leaderboard, "CloseLeaderboard").onClick.Invoke();
            Assert.That(view.Leaderboard.gameObject.activeSelf, Is.False); Assert.That(fake.Disposed, Is.True);

            var second = new FakeSession(_db);
            view = OnlineGameController.Create((RectTransform)_root.transform, _db, _skin, () => second);
            view.Menu.ServerInput.text = "ws://localhost:5080/ws"; view.FindMatch();
            second.EmitResult(new ResultDto { placement = 2, standings = Players(), ratingBefore = 1000, ratingAfter = 1007, tier = "silver" });
            Assert.That(Text(view.Result, "Detail").text, Does.Contain("Rating 1000 → 1007 (+7) · Silver"));
        }

        [Test]
        public void LeaderboardFailureKeepsAnActionableRetryAndReconnectsWithFreshSubscriptions()
        {
            var first = new FakeSession(_db);
            var second = new FakeSession(_db);
            int connections = 0;
            var view = OnlineGameController.Create((RectTransform)_root.transform, _db, _skin, () => connections++ == 0 ? first : second);
            view.Menu.ServerInput.text = "ws://localhost:5080/ws";
            view.OpenLeaderboard(); first.Fail("failed");
            Assert.That(first.Disposed, Is.True);
            Assert.That(view.Leaderboard.gameObject.activeSelf, Is.True);
            Assert.That(Button(view.Leaderboard, "RetryLeaderboard").gameObject.activeSelf, Is.True);
            Button(view.Leaderboard, "RetryLeaderboard").onClick.Invoke();
            Assert.That(second.ProfileRequests, Is.EqualTo(1));
            Assert.That(second.LeaderboardRequests, Is.EqualTo(1));
            first.EmitLeaderboard(new[] { new LeaderboardEntryDto { name = "Stale data" } });
            Assert.That(Text(view.Leaderboard, "Message").text, Is.EqualTo(Localization.Get("leaderboard_loading")));
            second.EmitProfile(new ProfileDto { name = "Fresh", tier = "gold" });
            second.EmitLeaderboard(Array.Empty<LeaderboardEntryDto>());
            Assert.That(Text(view.Leaderboard, "Message").text, Is.EqualTo(Localization.Get("leaderboard_empty")));
            Button(view.Leaderboard, "RankingPlay").onClick.Invoke();
            Assert.That(second.QuickMatches, Is.EqualTo(1));
            Assert.That(view.Leaderboard.gameObject.activeSelf, Is.False);
        }

        [Test]
        public void PendingReadyHasFeedbackAndDoesNotSendRepeatedRequests()
        {
            var fake = new FakeSession(_db);
            var view = OnlineGameController.Create((RectTransform)_root.transform, _db, _skin, () => fake);
            view.Menu.ServerInput.text = "ws://localhost:5080/ws"; view.FindMatch();
            fake.Emit(State("Prep", 11, Players()));
            Button(view.Prep, "Ready").onClick.Invoke(); Button(view.Prep, "Ready").onClick.Invoke();
            Assert.That(fake.Readies, Is.EqualTo(1));
            Assert.That(Button(view.Prep, "Ready").GetComponentInChildren<Text>().text, Is.EqualTo(Localization.Get("sending_ready")));
            var ready = State("Prep", 11, Players()); ready.ready = true; fake.Emit(ready);
            Assert.That(Button(view.Prep, "Ready").GetComponentInChildren<Text>().text, Is.EqualTo(Localization.Get("cancel_ready")));
            Button(view.Prep, "Ready").onClick.Invoke();
            Assert.That(fake.Readies, Is.EqualTo(2));
        }

        [UnityTest]
        public IEnumerator AudioSettingsSlidersUpdateServiceAndRefreshInBothLanguages()
        {
            var service = AudioService.Instance; float sfx = service.SfxVolume, music = service.MusicVolume;
            bool hadSfx = PlayerPrefs.HasKey("Audio.Sfx"), hadMusic = PlayerPrefs.HasKey("Audio.Music");
            try
            {
                var settings = AudioSettingsView.Create((RectTransform)_root.transform, _skin);
                Button(settings, "Settings").onClick.Invoke();
                Assert.That(settings.SfxSlider.value, Is.EqualTo(sfx)); Assert.That(settings.MusicSlider.value, Is.EqualTo(music));
                settings.SfxSlider.value = 0.2f; settings.MusicSlider.value = 0.1f;
                Assert.That(service.SfxVolume, Is.EqualTo(0.2f)); Assert.That(service.MusicVolume, Is.EqualTo(0.1f));
                Localization.SetLanguage(GameLanguage.English, false);
                Assert.That(Text(settings, "SfxVolumeCaption").text, Is.EqualTo("Sound effects"));
                yield return Capture("settings-English");
                Button(settings, "CloseSettings").onClick.Invoke();
                Assert.That(settings.transform.Find("SettingsOverlay").gameObject.activeSelf, Is.False);
            }
            finally
            {
                service.SetSfxVolume(sfx); service.SetMusicVolume(music);
                if (!hadSfx) PlayerPrefs.DeleteKey("Audio.Sfx"); if (!hadMusic) PlayerPrefs.DeleteKey("Audio.Music");
                PlayerPrefs.Save();
            }
        }

        private static BattleResult EmptyReplay(BattleOutcome outcome) => new BattleResult(new List<BattleEvent> { BattleEvent.EndEvent(outcome) }, outcome, 0, new BattleUnitSnapshot[0], new BattleUnitSnapshot[0]);

        private static PlayerSummaryDto[] Players() => new[] {
            new PlayerSummaryDto {id = "self", name = "Kiểm thử", hp = 10, wins = 2},
            new PlayerSummaryDto {id = "other", name = "Đối thủ", hp = 8, wins = 1, ready = true},
            new PlayerSummaryDto {id = "bot", name = "Bot Tý", hp = 9, isBot = true},
            new PlayerSummaryDto {id = "gone", name = "Mất mạng", hp = 5, connected = false}
        };
        private static StateDto State(string phase, int round, PlayerSummaryDto[] players) => new StateDto {
            roomId = "ABC123", phase = phase, round = round, timeLeft = 30, gold = 10, hp = 10, wins = 2,
            shop = new[] {"dragon", "phoenix", "ant", "rat", "carp"}, food = new[] {"apple", "pear"}, players = players
        };
        private static Button Button(Component root, string name) => root.GetComponentsInChildren<Button>(true).Single(b => b.name == name);
        private static Text Text(Component root, string name) => root.GetComponentsInChildren<Text>(true).Single(t => t.name == name);

        private IEnumerator Capture(string name)
        {
            var canvas = _root.GetComponent<Canvas>(); var scaler = _root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize; scaler.scaleFactor = 1; canvas.scaleFactor = 1;
            var cameraRoot = new GameObject("Capture", typeof(Camera));
            var camera = cameraRoot.GetComponent<Camera>(); camera.orthographic = true; camera.transform.position = new Vector3(0, 0, -10);
            var target = new RenderTexture(1920, 1080, 24); var previous = RenderTexture.active;
            camera.targetTexture = target; canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 5;
            try {
                foreach (var t in _root.GetComponentsInChildren<Text>()) t.SetAllDirty();
                yield return null; Canvas.ForceUpdateCanvases(); yield return null; Canvas.ForceUpdateCanvases(); camera.Render();
                RenderTexture.active = target;
                var texture = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
                texture.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); texture.Apply();
                var folder = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "../.utmp/previews"));
                System.IO.Directory.CreateDirectory(folder); System.IO.File.WriteAllBytes(System.IO.Path.Combine(folder, name + ".png"), texture.EncodeToPNG()); Object.DestroyImmediate(texture);
            } finally { RenderTexture.active = previous; canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.worldCamera = null; scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; camera.targetTexture = null; target.Release(); Object.DestroyImmediate(target); Object.DestroyImmediate(cameraRoot); }
        }

        private sealed class FakeSession : IOnlineGameSession
        {
            public event Action Connected; public event Action<LobbyDto> LobbyChanged; public event Action<StateDto> StateChanged;
            public event Action<BattleDto, BattleResult> BattleReceived; public event Action<ResultDto> GameOver; public event Action<string> Error; public event Action Disconnected;
            public event Action<int> Reconnecting; public event Action Rejoined;
            public event Action<ProfileDto> ProfileReceived; public event Action<LeaderboardEntryDto[]> LeaderboardReceived;
            public int ProfileRequests, LeaderboardRequests;
            public readonly List<NetMessage> Messages = new List<NetMessage>();
            private readonly OnlineShop _shop;
            public IShopActions Shop => _shop;
            public AbilityRegistry Abilities => null;
            public string PlayerId => "self";
            public bool DefsMatch { get; set; } = true;
            public bool IsHost { get; set; }
            public string RoomCode { get; private set; }
            public int CreatedRooms, RoomStarts;
            public string JoinedCode;
            public readonly List<string> WatchedPlayers = new List<string>();
            public bool Disposed; public int QuickMatches, Readies, BattleDones;
            public FakeSession(UnitDatabase db) { _shop = new OnlineShop(NetUtil.DefsById(db.ToDefs()), AbilityRegistry.CreateDefault(), m => Messages.Add(m)); }
            public void Connect(string url, string name) => Connected?.Invoke();
            public void QuickMatch() => QuickMatches++;
            public void CreateRoom() => CreatedRooms++;
            public void JoinRoom(string code) => JoinedCode = code;
            public void StartRoom() => RoomStarts++;
            public void Spectate(string playerId) => WatchedPlayers.Add(playerId);
            public void ToggleReady() => Readies++;
            public void BattleDone() => BattleDones++;
            public void RequestProfile() => ProfileRequests++;
            public void RequestLeaderboard() => LeaderboardRequests++;
            public void EmitProfile(ProfileDto p) => ProfileReceived?.Invoke(p);
            public void EmitLeaderboard(LeaderboardEntryDto[] e) => LeaderboardReceived?.Invoke(e);
            public void Dispose() => Disposed = true;
            public void Emit(StateDto state) { _shop.Apply(state); StateChanged?.Invoke(state); }
            public void EmitLobby(LobbyDto lobby) { RoomCode = lobby.roomId; LobbyChanged?.Invoke(lobby); }
            public void EmitBattle(BattleDto dto, BattleResult result) => BattleReceived?.Invoke(dto, result);
            public void EmitResult(ResultDto result) => GameOver?.Invoke(result);
            public void Drop() => Disconnected?.Invoke();
            public void Fail(string error) => Error?.Invoke(error);
            public void EmitReconnect(int attempt) => Reconnecting?.Invoke(attempt);
            public void EmitRejoined() => Rejoined?.Invoke();
        }
    }
}
