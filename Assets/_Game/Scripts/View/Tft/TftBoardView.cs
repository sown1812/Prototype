using Game.Logic.Tft;
using UnityEngine;

namespace Game.View.Tft
{
    [RequireComponent(typeof(HexLayout))]
    public sealed class TftBoardView : MonoBehaviour
    {
        private const int BenchSize = 9;
        [SerializeField] private Sprite playerTile;
        [SerializeField] private Sprite enemyTile;
        [SerializeField] private Sprite benchSlot;
        [SerializeField] private Color playerFallback = new Color(0.25f, 0.55f, 0.48f, 1f);
        [SerializeField] private Color enemyFallback = new Color(0.25f, 0.33f, 0.48f, 1f);
        [SerializeField] private Color benchFallback = new Color(0.35f, 0.23f, 0.13f, 1f);

        private HexLayout _layout;
        private bool _visible;
        private TftScenery _scenery;

        private void Awake()
        {
            _layout = GetComponent<HexLayout>();
            BuildBoard();
            SetVisible(_visible);
        }

        public void SetVisible(bool visible) => SetVisible(visible, visible);

        /// <summary>
        /// Trong giao tranh thì bàn hiện nhưng hàng chờ phải ẩn: lúc đó không thao tác được,
        /// mà dải 9 ô vẫn chiếm chỗ dưới sân và lọt vào ảnh trận đấu.
        /// </summary>
        public void SetVisible(bool visible, bool showBench)
        {
            _visible = visible;
            Transform tiles = transform.Find("Tiles");
            Transform bench = transform.Find("Bench");
            if (tiles != null) tiles.gameObject.SetActive(visible);
            if (bench != null) bench.gameObject.SetActive(visible && showBench);
            if (_scenery != null) _scenery.gameObject.SetActive(visible);
        }

        private void BuildBoard()
        {
            if (transform.Find("Tiles") != null) return;
            _scenery = TftScenery.Create(transform, _layout);
            var tileRoot = new GameObject("Tiles").transform;
            tileRoot.SetParent(transform, false);
            for (int row = 0; row < HexLayout.Rows; row++)
            for (int col = 0; col < HexLayout.Columns; col++)
            {
                bool playerHalf = row < 4;
                CreateTile(tileRoot, $"Cell_{col}_{row}", _layout.CellToWorld(new Cell(col, row)),
                    playerHalf ? Pick(playerTile, "hex_tile") : Pick(enemyTile, "hex_tile_dark"), playerHalf ? playerFallback : enemyFallback, true);
            }

            var benchRoot = new GameObject("Bench").transform;
            benchRoot.SetParent(transform, false);
            for (int i = 0; i < BenchSize; i++)
                CreateTile(benchRoot, $"Bench_{i}", _layout.BenchToWorld(i), Pick(benchSlot, "bench_slot"), benchFallback, false);
        }

        private static Sprite Pick(Sprite serialized, string pixelName) => serialized != null ? serialized : TftArt.Ui(pixelName);

        private void CreateTile(Transform parent, string name, Vector3 position, Sprite sprite, Color fallback, bool hex)
        {
            var go = new GameObject(name, typeof(SpriteRenderer));
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            var renderer = go.GetComponent<SpriteRenderer>();
            int lastUnderscore = name.LastIndexOf('_');
            int index = lastUnderscore >= 0 ? int.Parse(name.Substring(lastUnderscore + 1)) : 0;
            bool player = hex && index < TftRules.HalfRows;
            renderer.sprite = sprite != null ? sprite : (hex ? TftPlaceholderArt.BoardHex(player) : TftPlaceholderArt.Bench(index));
            renderer.color = Color.white;
            renderer.sortingOrder = 0;
        }
    }
}
