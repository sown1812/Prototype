using Game.Logic.Tft;
using UnityEngine;

namespace Game.View.Tft
{
    /// <summary>Pointy-top, odd-r display mapping for the 7x8 TFT combat board.</summary>
    public sealed class HexLayout : MonoBehaviour
    {
        public const int Columns = 7;
        public const int Rows = 8;
        public const float CellWidth = 1f;
        public const float CellHeight = 56f / 48f;
        public const float RowSpacing = 0.875f;

        [SerializeField] private Vector3 origin = new Vector3(-4.85f, -2.7125f, 0f);

        public Vector3 Origin
        {
            get => origin;
            set => origin = value;
        }

        public Vector3 CellToWorld(Cell cell)
        {
            float oddRowOffset = (cell.Row & 1) == 1 ? CellWidth * 0.5f : 0f;
            return origin + new Vector3(cell.Col * CellWidth + oddRowOffset, cell.Row * RowSpacing, 0f);
        }

        public bool TryWorldToCell(Vector3 point, out Cell cell)
        {
            float bestDistance = float.PositiveInfinity;
            Cell best = default;
            for (int row = 0; row < Rows; row++)
            {
                for (int col = 0; col < Columns; col++)
                {
                    var candidate = new Cell(col, row);
                    Vector3 center = CellToWorld(candidate);
                    float distance = (new Vector2(point.x, point.y) - new Vector2(center.x, center.y)).sqrMagnitude;
                    if (distance < bestDistance)
                    {
                        bestDistance = distance;
                        best = candidate;
                    }
                }
            }

            Vector3 delta = point - CellToWorld(best);
            float x = Mathf.Abs(delta.x);
            float y = Mathf.Abs(delta.y);
            float halfWidth = CellWidth * 0.5f;
            float halfHeight = CellHeight * 0.5f;
            bool inside = x <= halfWidth && y <= halfHeight &&
                          (y <= CellHeight * 0.25f || x <= 2f * CellWidth * (halfHeight - y) / CellHeight);
            cell = inside ? best : default;
            return inside;
        }

        public bool IsOnBoard(Cell cell) => cell.Col >= 0 && cell.Col < Columns && cell.Row >= 0 && cell.Row < Rows;

        public Vector3 BenchToWorld(int index)
        {
            const float benchYGap = 1.05f;
            float boardCenterX = origin.x + 3.25f;
            return new Vector3(boardCenterX + (index - 4) * CellWidth, origin.y - benchYGap, origin.z);
        }
    }
}
