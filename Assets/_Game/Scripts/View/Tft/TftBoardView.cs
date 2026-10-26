using Game.Logic.Tft;
using UnityEngine;
using UnityEngine.InputSystem;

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
        private Sprite _fallbackHex;
        private Sprite _fallbackBench;

        private void Awake()
        {
            _layout = GetComponent<HexLayout>();
            BuildBoard();
        }

        private void OnDestroy()
        {
            DestroyGeneratedSprite(_fallbackHex);
            DestroyGeneratedSprite(_fallbackBench);
        }

        private void Update()
        {
            var pointer = Pointer.current;
            Camera camera = Camera.main;
            if (pointer == null || camera == null || !pointer.press.wasPressedThisFrame) return;
            Vector2 screen = pointer.position.ReadValue();
            Vector3 world = camera.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -camera.transform.position.z));
            if (_layout.TryWorldToCell(world, out Cell cell)) Debug.Log("[TFT] " + cell);
        }

        private void BuildBoard()
        {
            if (transform.Find("Tiles") != null) return;
            var tileRoot = new GameObject("Tiles").transform;
            tileRoot.SetParent(transform, false);
            for (int row = 0; row < HexLayout.Rows; row++)
            for (int col = 0; col < HexLayout.Columns; col++)
            {
                bool playerHalf = row < 4;
                CreateTile(tileRoot, $"Cell_{col}_{row}", _layout.CellToWorld(new Cell(col, row)),
                    playerHalf ? playerTile : enemyTile, playerHalf ? playerFallback : enemyFallback, true);
            }

            var benchRoot = new GameObject("Bench").transform;
            benchRoot.SetParent(transform, false);
            for (int i = 0; i < BenchSize; i++)
                CreateTile(benchRoot, $"Bench_{i}", _layout.BenchToWorld(i), benchSlot, benchFallback, false);
        }

        private void CreateTile(Transform parent, string name, Vector3 position, Sprite sprite, Color fallback, bool hex)
        {
            var go = new GameObject(name, typeof(SpriteRenderer));
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            var renderer = go.GetComponent<SpriteRenderer>();
            renderer.sprite = sprite != null ? sprite : GetFallback(hex);
            renderer.color = sprite != null ? Color.white : fallback;
            renderer.sortingOrder = 0;
        }

        private Sprite GetFallback(bool hex)
        {
            if (hex && _fallbackHex == null) _fallbackHex = CreateFlatSprite(true);
            if (!hex && _fallbackBench == null) _fallbackBench = CreateFlatSprite(false);
            return hex ? _fallbackHex : _fallbackBench;
        }

        private static Sprite CreateFlatSprite(bool hex)
        {
            int width = 48;
            int height = hex ? 56 : 48;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = hex ? "C0 fallback hex" : "C0 fallback bench",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                bool filled = !hex || IsHexPixel(x, y, width, height);
                bool edge = filled && (x == 0 || y == 0 || x == width - 1 || y == height - 1 ||
                                       !IsHexPixel(x - 1, y, width, height) || !IsHexPixel(x + 1, y, width, height) ||
                                       !IsHexPixel(x, y - 1, width, height) || !IsHexPixel(x, y + 1, width, height));
                pixels[y * width + x] = filled
                    ? (edge ? new Color32(255, 255, 255, 210) : new Color32(255, 255, 255, 150))
                    : new Color32(0, 0, 0, 0);
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 48f);
        }

        private static bool IsHexPixel(int x, int y, int width, int height)
        {
            if (x < 0 || y < 0 || x >= width || y >= height) return false;
            float nx = Mathf.Abs((x + 0.5f) / width - 0.5f) * 2f;
            float ny = Mathf.Abs((y + 0.5f) / height - 0.5f) * 2f;
            return ny <= 0.5f || nx + 2f * (ny - 0.5f) <= 1f;
        }

        private static void DestroyGeneratedSprite(Sprite sprite)
        {
            if (sprite == null) return;
            Texture texture = sprite.texture;
            Destroy(sprite);
            Destroy(texture);
        }
    }
}
