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
            Assert.That(view.Prep.GetComponentsInChildren<Text>().Any(t => t.text == "T6"), Is.True);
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
            fake.DefsMatch = false; yield return null;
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
            public readonly List<NetMessage> Messages = new List<NetMessage>();
            private readonly OnlineShop _shop;
            public IShopActions Shop => _shop;
            public string PlayerId => "self";
            public bool DefsMatch { get; set; } = true;
            public bool Disposed; public int QuickMatches, Readies, BattleDones;
            public FakeSession(UnitDatabase db) { _shop = new OnlineShop(NetUtil.DefsById(db.ToDefs()), AbilityRegistry.CreateDefault(), m => Messages.Add(m)); }
            public void Connect(string url, string name) => Connected?.Invoke();
            public void QuickMatch() => QuickMatches++;
            public void ToggleReady() => Readies++;
            public void BattleDone() => BattleDones++;
            public void Dispose() => Disposed = true;
            public void Emit(StateDto state) { _shop.Apply(state); StateChanged?.Invoke(state); }
            public void EmitLobby(LobbyDto lobby) => LobbyChanged?.Invoke(lobby);
            public void EmitBattle(BattleDto dto, BattleResult result) => BattleReceived?.Invoke(dto, result);
            public void EmitResult(ResultDto result) => GameOver?.Invoke(result);
            public void Drop() => Disconnected?.Invoke();
            public void Fail(string error) => Error?.Invoke(error);
        }
    }
}
