using System;

namespace Game.Logic.Tft
{
    /// <summary>
    /// Ô trên lưới lục giác đỉnh nhọn, toạ độ offset "odd-r" (hàng lẻ lệch phải nửa ô).
    /// Sân mỗi người: Row 0..3, 0 = hàng sau. Trong giao tranh phe B quay 180° sang (6 − Col, 7 − Row) – xem <see cref="ForSide"/>.
    /// </summary>
    public readonly struct Cell : IEquatable<Cell>
    {
        // Thứ tự hướng cố định để tìm đường và chọn ô hoà điểm luôn tất định.
        private static readonly int[] DirQ = { 1, 1, 0, -1, -1, 0 };
        private static readonly int[] DirR = { 0, -1, -1, 0, 1, 1 };

        public int Col { get; }
        public int Row { get; }

        public Cell(int col, int row)
        {
            Col = col;
            Row = row;
        }

        /// <summary>Toạ độ axial q (r = Row).</summary>
        public int Q => Col - (Row - (Row & 1)) / 2;

        public static Cell FromAxial(int q, int r) => new Cell(q + (r - (r & 1)) / 2, r);

        public static int Distance(Cell a, Cell b)
        {
            int dq = a.Q - b.Q, dr = a.Row - b.Row;
            return (Math.Abs(dq) + Math.Abs(dr) + Math.Abs(dq + dr)) / 2;
        }

        /// <summary>Láng giềng theo hướng 0..5 (có thể nằm ngoài bàn – kiểm tra bằng <see cref="TftRules.InCombatBoard"/>).</summary>
        public Cell Neighbor(int dir) => FromAxial(Q + DirQ[dir], Row + DirR[dir]);

        /// <summary>
        /// Đổi ô trên sân của một người sang toạ độ giao tranh (side 0 = phe A giữ nguyên, 1 = phe B quay 180°).
        /// Trên lưới odd-r 7×8, phép quay này là đối xứng tâm chính xác nên hai phe công bằng về hình học.
        /// Gọi lần nữa để đổi ngược.
        /// </summary>
        public Cell ForSide(int side) =>
            side == 0 ? this : new Cell(TftRules.BoardCols - 1 - Col, TftRules.CombatRows - 1 - Row);

        public bool Equals(Cell other) => Col == other.Col && Row == other.Row;
        public override bool Equals(object obj) => obj is Cell other && Equals(other);
        public override int GetHashCode() => (Col * 397) ^ Row;
        public override string ToString() => $"Cell({Col}, {Row})";
        public static bool operator ==(Cell left, Cell right) => left.Equals(right);
        public static bool operator !=(Cell left, Cell right) => !left.Equals(right);
    }
}
