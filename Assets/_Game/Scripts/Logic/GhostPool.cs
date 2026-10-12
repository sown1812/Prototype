using System.Collections.Generic;

namespace Game.Logic
{
    /// <summary>
    /// Kho đội hình "bóng" theo vòng – đội mà người chơi khác từng mang vào trận ở vòng đó.
    /// SearchAgent đánh thử với các đội này để chấm phương án. Chỉ đọc khi đang chạy song song.
    /// </summary>
    public sealed class GhostPool
    {
        private readonly Dictionary<int, List<UnitInstance[]>> _byRound = new Dictionary<int, List<UnitInstance[]>>();

        public int Count { get; private set; }

        /// <summary>Lưu bản sao đội (bỏ qua đội rỗng).</summary>
        public void Add(int round, UnitInstance[] board)
        {
            if (board == null) return;
            var copy = new UnitInstance[GameRules.BoardSize];
            bool any = false;
            for (int i = 0; i < copy.Length && i < board.Length; i++)
            {
                copy[i] = board[i]?.Clone();
                any |= copy[i] != null;
            }
            if (!any) return;
            if (!_byRound.TryGetValue(round, out var list)) _byRound[round] = list = new List<UnitInstance[]>();
            list.Add(copy);
            Count++;
        }

        /// <summary>Lấy ngẫu nhiên tối đa n đội của vòng round (không có thì lấy vòng gần nhất có dữ liệu).</summary>
        public List<UnitInstance[]> Sample(int round, int n, IRandom random)
        {
            var result = new List<UnitInstance[]>();
            var list = Nearest(round);
            if (list == null || n <= 0) return result;
            for (int i = 0; i < n; i++) result.Add(list[random.Next(list.Count)]);
            return result;
        }

        private List<UnitInstance[]> Nearest(int round)
        {
            for (int d = 0; d < 64; d++)
            {
                if (_byRound.TryGetValue(round - d, out var a) && a.Count > 0) return a;
                if (_byRound.TryGetValue(round + d, out var b) && b.Count > 0) return b;
            }
            return null;
        }
    }
}
