using Game.View.Tft;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    public static class TftPlaceholderArtValidation
    {
        [MenuItem("Game/TFT/Kiểm tra hình tạm C9.1")]
        public static void Validate()
        {
            if (!TftPlaceholderArt.ValidateCatalog(out string error)) throw new System.InvalidOperationException(error);
            Debug.Log("[TFT] C9.1 placeholder art: 30 champions, 20 items, 12 traits valid; champion initials unique per cost.");
        }
    }
}
