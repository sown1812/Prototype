using System.Collections.Generic;

namespace Game.Logic.Tests
{
    /// <summary>IRandom trả về theo dãy định sẵn (lặp lại), kẹp vào [0, max).</summary>
    public sealed class FixedRandom : IRandom
    {
        private readonly int[] _values;
        private int _i;

        public FixedRandom(params int[] values)
        {
            _values = values.Length == 0 ? new[] { 0 } : values;
        }

        public int Next(int maxExclusive)
        {
            if (maxExclusive <= 0) return 0;
            int v = _values[_i++ % _values.Length];
            return v < maxExclusive ? v : maxExclusive - 1;
        }

        public int Range(int minInclusive, int maxExclusive) =>
            maxExclusive <= minInclusive ? minInclusive : minInclusive + Next(maxExclusive - minInclusive);
    }

    public static class T
    {
        public static UnitDef Def(string id, int atk, int hp, int tier = 1, string ability = "") =>
            new UnitDef(id, id, atk, hp, tier, ability);

        public static UnitInstance Unit(int atk, int hp, string ability = "", string id = "u") =>
            new UnitInstance(Def(id, atk, hp, 1, ability));

        public static UnitInstance[] Board(params UnitInstance[] units)
        {
            var board = new UnitInstance[GameRules.BoardSize];
            for (int i = 0; i < units.Length && i < board.Length; i++) board[i] = units[i];
            return board;
        }

        public static List<UnitDef> Pool() => new List<UnitDef>
        {
            Def("t1a", 2, 2, 1),
            Def("t1b", 1, 3, 1),
            Def("t2a", 3, 3, 2),
            Def("t3a", 5, 5, 3),
        };

        public static int Count(List<BattleEvent> events, BattleEventType type)
        {
            int n = 0;
            foreach (var e in events) if (e.Type == type) n++;
            return n;
        }
    }
}
