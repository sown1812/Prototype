using System.Collections.Generic;
using Game.Logic;
using UnityEngine;

namespace Game.Data
{
    [CreateAssetMenu(menuName = "Game/Unit Database", fileName = "UnitDatabase")]
    public sealed class UnitDatabase : ScriptableObject
    {
        public List<UnitData> units = new List<UnitData>();

        public List<UnitDef> ToDefs()
        {
            var list = new List<UnitDef>();
            foreach (var u in units)
                if (u != null) list.Add(u.ToDef());
            return list;
        }

        /// <summary>Tìm UnitData theo id của UnitDef (để lấy sprite/màu).</summary>
        public UnitData Find(string unitId)
        {
            foreach (var u in units)
                if (u != null && u.ToDef().Id == unitId) return u;
            return null;
        }
    }
}
