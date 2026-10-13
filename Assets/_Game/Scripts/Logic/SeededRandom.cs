namespace Game.Logic
{
    /// <summary>
    /// RNG tất định tự cài (SplitMix64) – không dùng System.Random vì: (1) seed liên tiếp cho dãy số tương quan mạnh
    /// (seed 1, 2, 3… → Next(10) thứ hai là cấp số cộng), làm lệch mô phỏng và các ván dùng seed gần nhau;
    /// (2) thuật toán System.Random không được đảm bảo giống nhau giữa Unity (Mono) và .NET trên server.
    /// </summary>
    public sealed class SeededRandom : IRandom
    {
        private ulong _state;

        public int Seed { get; }

        public SeededRandom(int seed)
        {
            Seed = seed;
            // Trộn seed một lần để seed gần nhau cho trạng thái đầu xa nhau.
            _state = Mix((ulong)(uint)seed ^ 0x9E3779B97F4A7C15UL);
        }

        public int Next(int maxExclusive)
        {
            if (maxExclusive <= 0) return 0;
            // Lấy mẫu không lệch (Lemire): nhân 32-bit, loại phần dư lệch.
            ulong bound = (ulong)maxExclusive;
            ulong threshold = (0x100000000UL - bound) % bound;
            while (true)
            {
                ulong product = (NextUInt() & 0xFFFFFFFFUL) * bound;
                if ((product & 0xFFFFFFFFUL) >= threshold) return (int)(product >> 32);
            }
        }

        public int Range(int minInclusive, int maxExclusive) =>
            maxExclusive <= minInclusive ? minInclusive : minInclusive + Next(maxExclusive - minInclusive);

        private ulong NextUInt()
        {
            _state += 0x9E3779B97F4A7C15UL;
            return Mix(_state);
        }

        private static ulong Mix(ulong z)
        {
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return z ^ (z >> 31);
        }
    }
}
