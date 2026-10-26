using Game.Logic.Tft;
using UnityEngine;

namespace Game.Data
{
    [CreateAssetMenu(menuName = "Game/TFT/Item Data", fileName = "Item")]
    public sealed class ItemData : TftVisualData
    {
        public Sprite icon;
        public ItemDef Def => TftCatalog.Default.FindItem(id);
    }
}
