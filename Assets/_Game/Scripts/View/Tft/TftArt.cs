using Game.Data;
using UnityEngine;

namespace Game.View.Tft
{
    /// <summary>Tra pixel art (Art/Pixel) qua TftDatabase của scene; trả null khi ảnh chưa có để View dùng hình tạm.</summary>
    public static class TftArt
    {
        private static TftDatabase _database;

        public static TftDatabase Database
        {
            get
            {
                // Awake giữa các component cùng GameObject không có thứ tự: tự tìm database đã serialize trên TftPrepController.
                if (_database == null)
                {
                    var prep = Object.FindFirstObjectByType<TftPrepController>(FindObjectsInactive.Include);
                    if (prep != null) _database = prep.Database;
                }
                return _database;
            }
            set => _database = value;
        }

        public static Sprite Ui(string name)
        {
            TftDatabase db = Database;
            return db != null ? db.Ui(name) : null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() => _database = null;
    }
}
