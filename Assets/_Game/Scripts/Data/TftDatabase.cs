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
        [Tooltip("Sprite trong Art/Pixel/ui, board, fx, avatars – tra theo tên file (ArtAutoImporter tự gán).")]
        public List<Sprite> ui = new List<Sprite>();
        private Dictionary<string, Sprite> _uiByName;

        /// <summary>Sprite giao diện theo tên file không đuôi (vd "ui_panel", "icon_gold", "avatar_knight"); null nếu chưa có.</summary>
        public Sprite Ui(string name)
        {
            if (_uiByName == null || _uiByName.Count != ui.Count)
            {
                _uiByName = new Dictionary<string, Sprite>();
                foreach (Sprite sprite in ui)
                    if (sprite != null) _uiByName[sprite.name] = sprite;
            }
            return name != null && _uiByName.TryGetValue(name, out Sprite found) ? found : null;
        }

        private void OnValidate() => _uiByName = null;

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
