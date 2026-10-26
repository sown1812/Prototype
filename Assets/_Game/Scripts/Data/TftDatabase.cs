using System.Collections.Generic;
using UnityEngine;

namespace Game.Data
{
    [CreateAssetMenu(menuName = "Game/TFT/Database", fileName = "TftDatabase")]
    public sealed class TftDatabase : ScriptableObject
    {
        public List<ChampionData> champions = new List<ChampionData>();
        public List<TraitData> traits = new List<TraitData>();
        public List<ItemData> items = new List<ItemData>();
        public List<CreepData> creeps = new List<CreepData>();

        public ChampionData FindChampion(string id) => Find(champions, id);
        public TraitData FindTrait(string id) => Find(traits, id);
        public ItemData FindItem(string id) => Find(items, id);
        public CreepData FindCreep(string id) => Find(creeps, id);
        public Sprite ChampionSprite(string id) => FindChampion(id)?.idle;
        public Sprite AttackSprite(string id) => FindChampion(id)?.attack;
        public Sprite TraitIcon(string id) => FindTrait(id)?.icon;
        public Sprite ItemIcon(string id) => FindItem(id)?.icon;
        public Sprite CreepSprite(string id) => FindCreep(id)?.idle;
        public Sprite CreepAttackSprite(string id) => FindCreep(id)?.attack;

        private static T Find<T>(IReadOnlyList<T> values, string id) where T : TftVisualData
        {
            if (id == null) return null;
            for (int i = 0; i < values.Count; i++)
                if (values[i] != null && values[i].id == id) return values[i];
            return null;
        }
    }
}
