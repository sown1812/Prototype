using Game.Logic;
using UnityEngine;

namespace Game.Data
{
    /// <summary>Dữ liệu chỉnh trong editor cho một loại đơn vị. ToDef() chuyển sang Logic.</summary>
    [CreateAssetMenu(menuName = "Game/Unit Data", fileName = "Unit")]
    public sealed class UnitData : ScriptableObject
    {
        public string id;
        public string displayName;
        [Min(0)] public int attack = 1;
        [Min(1)] public int health = 1;
        [Tooltip("0 = chỉ xuất hiện do triệu hồi, không bán trong shop.")]
        [Range(0, GameRules.MaxTier)] public int tier = 1;
        [Tooltip("Xem Game.Logic.AbilityIds")]
        public string abilityId;
        [Tooltip("Thuộc 12 con giáp (cộng hưởng với kỹ năng con giáp).")]
        public bool zodiac;

        [Header("Hình ảnh")]
        [Tooltip("Để trống = dùng hình vuông màu tạm.")]
        public Sprite sprite;
        public Color color = Color.white;

        private UnitDef _def;

        /// <summary>UnitDef được cache để mọi chỗ trong ván dùng chung một instance.</summary>
        public UnitDef ToDef()
        {
            if (_def == null)
                _def = new UnitDef(string.IsNullOrEmpty(id) ? name : id, string.IsNullOrEmpty(displayName) ? name : displayName,
                    attack, health, tier, abilityId, zodiac);
            return _def;
        }

        private void OnValidate() => _def = null;
    }
}
