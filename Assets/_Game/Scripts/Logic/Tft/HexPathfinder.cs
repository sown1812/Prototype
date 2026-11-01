using System;

namespace Game.Logic.Tft
{
    /// <summary>
    /// Tìm bước đi kế tiếp trên bàn giao tranh 7×8. Mọi bước có cùng chi phí nên BFS cho đường ngắn nhất;
    /// thứ tự hướng cố định của <see cref="Cell.Neighbor"/> làm kết quả luôn tất định.
    /// Không an toàn đa luồng (dùng bộ đệm tĩnh) – mỗi luồng mô phỏng một trận là đủ.
    /// <para>
    /// Quan hệ với A*: trên lưới chi phí đều, A* với heuristic 0 **chính là** BFS, và mọi heuristic chấp nhận được
    /// (vd khoảng cách hex) cũng chỉ cho đúng độ dài đường ngắn nhất ấy – A* chỉ xét ít ô hơn. Bàn có 56 ô nên
    /// BFS đã quét hết trong vài µs, thêm hàng đợi ưu tiên của A* chỉ làm chậm và khó giữ tất định hơn.
    /// Tính chất "bước trả về nằm trên một đường ngắn nhất" được khoá bằng
    /// <c>TftHexTests.Pathfinder_StepLiesOnAShortestPath_SameAsAStar</c>, so trực tiếp với một A* tham chiếu.
    /// </para>
    /// </summary>
    public static class HexPathfinder
    {
        [ThreadStatic] private static int[] _parent;
        [ThreadStatic] private static int[] _queue;

        /// <summary>
        /// Ô kế tiếp trên đường ngắn nhất từ <paramref name="from"/> tới ô đích gần nhất.
        /// Đứng sẵn ở ô đích thì <paramref name="step"/> = from. Không có đường thì trả false.
        /// Ô bị chặn không được đi qua cũng không được làm đích (trừ ô xuất phát).
        /// <paramref name="dirOffset"/> xoay thứ tự hướng (phe B dùng 3) để hai phe đã quay 180° hoà điểm giống hệt nhau.
        /// </summary>
        public static bool TryNextStep(Cell from, Func<Cell, bool> isGoal, Func<Cell, bool> isBlocked, out Cell step, int dirOffset = 0)
        {
            step = from;
            if (!TftRules.InCombatBoard(from)) return false;
            if (isGoal(from)) return true;

            var parent = _parent ?? (_parent = new int[TftRules.CombatCells]);
            var queue = _queue ?? (_queue = new int[TftRules.CombatCells]);
            for (int i = 0; i < parent.Length; i++) parent[i] = -2;

            int start = TftRules.CombatIndex(from);
            parent[start] = -1;
            int head = 0, tail = 0;
            queue[tail++] = start;

            while (head < tail)
            {
                int cur = queue[head++];
                var cell = TftRules.CombatCell(cur);
                for (int d = 0; d < 6; d++)
                {
                    var n = cell.Neighbor((d + dirOffset) % 6);
                    if (!TftRules.InCombatBoard(n)) continue;
                    int ni = TftRules.CombatIndex(n);
                    if (parent[ni] != -2 || isBlocked(n)) continue;
                    parent[ni] = cur;
                    if (isGoal(n))
                    {
                        // Lần ngược tới ô ngay sau ô xuất phát.
                        int k = ni;
                        while (parent[k] != start) k = parent[k];
                        step = TftRules.CombatCell(k);
                        return true;
                    }
                    queue[tail++] = ni;
                }
            }
            return false;
        }
    }
}
