using Game.Logic.Tft;
using UnityEngine;

namespace Game.Data
{
    [CreateAssetMenu(menuName = "Game/TFT/Creep Data", fileName = "Creep")]
    public sealed class CreepData : TftVisualData
    {
        public Sprite idle;
        public Sprite attack;
        public CreepDef Def => TftCatalog.Default.FindCreep(id);
    }
}
