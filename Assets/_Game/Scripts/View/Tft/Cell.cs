using System;

namespace Game.View.Tft
{
    /// <summary>
    /// Temporary C0 coordinate. Replace with Game.Logic.Tft.Cell when M1 lands.
    /// Rows use odd-r offset coordinates; row 0 is the player's back row.
    /// </summary>
    [Serializable]
    public readonly struct Cell : IEquatable<Cell>
    {
        public int Col { get; }
        public int Row { get; }

        public Cell(int col, int row)
        {
            Col = col;
            Row = row;
        }

        public bool Equals(Cell other) => Col == other.Col && Row == other.Row;
        public override bool Equals(object obj) => obj is Cell other && Equals(other);
        public override int GetHashCode() => (Col * 397) ^ Row;
        public override string ToString() => $"Cell({Col}, {Row})";
        public static bool operator ==(Cell left, Cell right) => left.Equals(right);
        public static bool operator !=(Cell left, Cell right) => !left.Equals(right);
    }
}
