namespace Game.Logic
{
    public sealed class SeededRandom : IRandom
    {
        private readonly System.Random _rng;

        public int Seed { get; }

        public SeededRandom(int seed)
        {
            Seed = seed;
            _rng = new System.Random(seed);
        }

        public int Next(int maxExclusive) => maxExclusive <= 0 ? 0 : _rng.Next(maxExclusive);

        public int Range(int minInclusive, int maxExclusive) =>
            maxExclusive <= minInclusive ? minInclusive : _rng.Next(minInclusive, maxExclusive);
    }
}
