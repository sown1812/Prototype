using Game.Logic.Tft;
using UnityEngine;

namespace Game.Data
{
    [CreateAssetMenu(menuName = "Game/TFT/Champion Data", fileName = "Champion")]
    public sealed class ChampionData : TftVisualData
    {
        public Sprite idle;
        public Sprite attack;
        public ChampionDef Def => TftCatalog.Default.FindChampion(id);
    }
}
