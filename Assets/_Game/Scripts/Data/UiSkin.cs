using UnityEngine;

namespace Game.Data
{
    /// <summary>
    /// Sprite giao diện (tạo bằng AI, xem ART_ORDER.md). Ô nào để trống thì View dùng màu phẳng tạm.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/UI Skin", fileName = "UiSkin")]
    public sealed class UiSkin : ScriptableObject
    {
        [Header("Nền")]
        public Sprite prepBackground;
        public Sprite battleBackground;

        [Header("Khung")]
        public Sprite boardSlot;
        public Sprite shopSlot;
        public Sprite panel;
        public Sprite button;

        [Header("Icon")]
        public Sprite iconGold;
        public Sprite iconHeart;
        public Sprite iconTrophy;
        public Sprite iconAttack;
        public Sprite iconHealth;
        public Sprite iconTimer;

        [Header("Đồ ăn")]
        public Sprite foodApple;
        public Sprite foodSalad;
        public Sprite foodChocolate;
        public Sprite foodPear;

        /// <summary>Sprite đồ ăn theo FoodDef.Id (null nếu chưa có art).</summary>
        public Sprite FoodSprite(string foodId)
        {
            switch (foodId)
            {
                case "apple": return foodApple;
                case "salad": return foodSalad;
                case "chocolate": return foodChocolate;
                case "pear": return foodPear;
                default: return null;
            }
        }
    }
}
