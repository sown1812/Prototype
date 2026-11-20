using UnityEngine;

namespace Game.View.Tft
{
    /// <summary>
    /// Thành tích của người chơi trên máy này (số ván, số lần hạng nhất, top 4, hạng tốt nhất), lưu bằng
    /// PlayerPrefs. Chỉ để hiển thị trên trang chủ và màn tổng kết – không ảnh hưởng luật, không gửi đi đâu.
    /// </summary>
    public static class TftProfileStats
    {
        public const string GamesKey = "Tft.Stats.Games", WinsKey = "Tft.Stats.Wins", TopFourKey = "Tft.Stats.TopFour", BestKey = "Tft.Stats.Best";

        /// <summary>Hạng nhất thì thắng; hạng 1–4 tính là top 4 (TFT tính điểm theo mốc này).</summary>
        public const int TopFourCutoff = 4;

        public readonly struct Snapshot
        {
            public readonly int Games, Wins, TopFour, Best;
            public Snapshot(int games, int wins, int topFour, int best) { Games = games; Wins = wins; TopFour = topFour; Best = best; }
            /// <summary>Chưa chơi ván nào.</summary>
            public bool IsEmpty => Games <= 0;
        }

        public static Snapshot Read()
            => new Snapshot(PlayerPrefs.GetInt(GamesKey, 0), PlayerPrefs.GetInt(WinsKey, 0),
                PlayerPrefs.GetInt(TopFourKey, 0), PlayerPrefs.GetInt(BestKey, 0));

        /// <summary>Ghi một ván đã kết thúc. <paramref name="placement"/> ngoài 1–8 (lỗi dữ liệu) thì bỏ qua, không làm hỏng thống kê.</summary>
        public static Snapshot Record(int placement)
        {
            Snapshot before = Read();
            if (placement < 1 || placement > 8) return before;
            int best = before.Best <= 0 ? placement : Mathf.Min(before.Best, placement);
            PlayerPrefs.SetInt(GamesKey, before.Games + 1);
            PlayerPrefs.SetInt(WinsKey, before.Wins + (placement == 1 ? 1 : 0));
            PlayerPrefs.SetInt(TopFourKey, before.TopFour + (placement <= TopFourCutoff ? 1 : 0));
            PlayerPrefs.SetInt(BestKey, best);
            PlayerPrefs.Save();
            return Read();
        }

        public static void Clear()
        {
            PlayerPrefs.DeleteKey(GamesKey); PlayerPrefs.DeleteKey(WinsKey);
            PlayerPrefs.DeleteKey(TopFourKey); PlayerPrefs.DeleteKey(BestKey);
        }
    }
}
