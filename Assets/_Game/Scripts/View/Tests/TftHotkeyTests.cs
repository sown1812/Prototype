using System.Collections;
using Game.Logic;
using Game.Logic.Tft;
using Game.View.Tft;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Game.View.Tests
{
    /// <summary>Phím tắt kiểu TFT ở màn chuẩn bị: D đổi tướng, F mua EXP, E bán, W chuyển hàng chờ ↔ bàn.</summary>
    public sealed class TftHotkeyTests
    {
        private GameObject _camera, _canvas, _rig;
        private TftPrepController _prep;
        private TftPlayer _player;
        private TftShop _shop;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            yield return new EnterPlayMode();
            foreach (Camera other in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None)) { other.tag = "Untagged"; other.enabled = false; }
            _camera = new GameObject("HotkeyCamera", typeof(Camera)) { tag = "MainCamera" };
            var cam = _camera.GetComponent<Camera>();
            cam.orthographic = true; cam.orthographicSize = 6; cam.transform.position = new Vector3(0, 0, -10);
            _canvas = new GameObject("HotkeyCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            _canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            _rig = new GameObject("HotkeyRig", typeof(HexLayout), typeof(TftBoardView), typeof(TftPrepController), typeof(CombatPlayer));
            _prep = _rig.GetComponent<TftPrepController>();
            _player = new TftPlayer(0, "Player") { Gold = 50, Level = 3 };
            _shop = new TftShop(_player, new ChampionPool(TftCatalog.Default), new SeededRandom(11), TftCatalog.Default, new UidSource());
            _shop.StartRound(0);
            _prep.Bind(_player, _shop);
            _prep.SetVisible(true);
            CombatPlayer.SetPaused(false);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            TftPrepController.KeyOverride = null;
            TftPrepController.PointerOverride = null;
            CombatPlayer.SetPaused(false);
            foreach (var go in new[] { _rig, _canvas, _camera }) if (go != null) Object.Destroy(go);
            yield return new ExitPlayMode();
        }

        /// <summary>Giả lập bấm một phím đúng một khung hình.</summary>
        private static IEnumerator Press(Key key, bool expectRead = true)
        {
            bool fired = false;
            var asked = new System.Collections.Generic.List<Key>();
            TftPrepController.KeyOverride = k => { asked.Add(k); if (k != key || fired) return false; fired = true; return true; };
            // Play mode trong batchmode không chạy Update đều mỗi lần yield: chờ tới khi phím được đọc (hoặc,
            // với phím phải bị bỏ qua, chờ đủ lâu để chắc chắn Update đã chạy nhiều lần).
            float until = Time.realtimeSinceStartup + (expectRead ? 5f : 1f);
            while (Time.realtimeSinceStartup < until && !(expectRead && fired)) yield return null;
            yield return null; // để Handle/Refresh của lệnh vừa chạy xong trước khi kiểm
            TftPrepController.KeyOverride = null;
            Assert.AreEqual(expectRead, fired, "Update đọc phím " + key + " sai trạng thái; đã hỏi: " + string.Join(",", asked));
        }

        private Vector2 ScreenOf(Location location)
        {
            var layout = _rig.GetComponent<HexLayout>();
            Vector3 world = location.Kind == LocationKind.Bench ? layout.BenchToWorld(location.Index) : layout.CellToWorld(location.Cell);
            return Camera.main.WorldToScreenPoint(world);
        }

        [UnityTest]
        public IEnumerator D_RerollsAndF_BuysXp()
        {
            int gold = _player.Gold;
            yield return Press(Key.D);
            Assert.AreEqual(gold - TftRules.RerollCost, _player.Gold);
            int xp = _player.Xp, level = _player.Level;
            yield return Press(Key.F);
            Assert.AreEqual(gold - TftRules.RerollCost - TftRules.XpBuyCost, _player.Gold);
            Assert.IsTrue(_player.Xp != xp || _player.Level != level);
        }

        [UnityTest]
        public IEnumerator W_MovesHoveredChampionToBoardAndBack_E_SellsIt()
        {
            Assert.IsTrue(_shop.Buy(0).Ok);
            var bench = Location.Bench(0);
            ChampionInstance champion = _player.At(bench);
            Assert.IsNotNull(champion);
            TftPrepController.PointerOverride = () => ScreenOf(bench);
            yield return Press(Key.W);
            Assert.IsNull(_player.At(bench));
            Assert.AreEqual(1, _player.BoardCount);

            Location onBoard = default;
            foreach (var pair in _player.Board) onBoard = Location.Board(pair.Key);
            TftPrepController.PointerOverride = () => ScreenOf(onBoard);
            yield return Press(Key.W);
            Assert.AreEqual(0, _player.BoardCount);
            Assert.AreSame(champion, _player.At(Location.Bench(0)));

            int gold = _player.Gold;
            TftPrepController.PointerOverride = () => ScreenOf(Location.Bench(0));
            yield return Press(Key.E);
            Assert.IsNull(_player.At(Location.Bench(0)));
            Assert.Greater(_player.Gold, gold);
        }

        [UnityTest]
        public IEnumerator Hotkeys_IgnoredWhenPausedOrSpectating()
        {
            int gold = _player.Gold;
            CombatPlayer.SetPaused(true);
            yield return Press(Key.D, false);
            CombatPlayer.SetPaused(false);
            _prep.SetSpectating(true);
            yield return Press(Key.D, false);
            Assert.AreEqual(gold, _player.Gold);
            // Đối chứng: thôi xem hộ thì cùng phím đó phải có tác dụng – chứng tỏ Update có chạy suốt test.
            _prep.SetSpectating(false);
            yield return Press(Key.D);
            Assert.AreEqual(gold - TftRules.RerollCost, _player.Gold);
        }
    }
}
