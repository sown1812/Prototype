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
    }
}
