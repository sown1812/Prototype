namespace Game.Logic
{
    /// <summary>Mọi ngẫu nhiên trong Logic đi qua interface này để kết quả tất định theo seed.</summary>
    public interface IRandom
    {
        /// <summary>Số nguyên trong [0, maxExclusive). Trả 0 nếu maxExclusive &lt;= 0.</summary>
        int Next(int maxExclusive);

        /// <summary>Số nguyên trong [minInclusive, maxExclusive).</summary>
        int Range(int minInclusive, int maxExclusive);
    }
}
