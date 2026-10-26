using Game.Logic.Tft;
using UnityEngine;

namespace Game.Data
{
    [CreateAssetMenu(menuName = "Game/TFT/Trait Data", fileName = "Trait")]
    public sealed class TraitData : TftVisualData
    {
        public Sprite icon;
        public TraitDef Def => TftCatalog.Default.FindTrait(id);
    }
}
