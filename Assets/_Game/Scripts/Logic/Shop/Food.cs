using System.Collections.Generic;

namespace Game.Logic
{
    /// <summary>Đồ ăn trong shop – mua rồi cho một con trên bàn ăn.</summary>
    public sealed class FoodDef
    {
        public string Id { get; }
        public string Name { get; }
        public int Tier { get; }
        public string Description { get; }

        public FoodDef(string id, string name, int tier, string description)
        {
            Id = id;
            Name = name;
            Tier = tier;
            Description = description;
        }

        public override string ToString() => Name;
    }

    public static class FoodIds
    {
        public const string Apple = "apple";
        public const string Salad = "salad";
        public const string Chocolate = "chocolate";
        public const string Pear = "pear";
    }

    /// <summary>Danh sách đồ ăn và hiệu ứng.</summary>
    public static class FoodCatalog
    {
        public static readonly IReadOnlyList<FoodDef> All = new List<FoodDef>
        {
            new FoodDef(FoodIds.Apple, "Táo", 1, "+1/+1 cho con được cho ăn."),
            new FoodDef(FoodIds.Salad, "Salad", 2, "+1/+1 cho 2 con ngẫu nhiên trên bàn."),
            new FoodDef(FoodIds.Chocolate, "Sô-cô-la", 2, "+1 kinh nghiệm cho con được cho ăn."),
            new FoodDef(FoodIds.Pear, "Lê", 3, "+2/+2 cho con được cho ăn."),
        };

        /// <summary>Áp hiệu ứng lên target (đã nằm trên bàn). Trả true nếu target lên cấp.</summary>
        public static bool Apply(FoodDef food, PlayerState state, UnitInstance target, IRandom random)
        {
            switch (food.Id)
            {
                case FoodIds.Apple:
                    target.AddBuff(1, 1);
                    return false;
                case FoodIds.Pear:
                    target.AddBuff(2, 2);
                    return false;
                case FoodIds.Chocolate:
                    return target.AddExp(1);
                case FoodIds.Salad:
                    var pool = new List<UnitInstance>();
                    foreach (var u in state.Board) if (u != null) pool.Add(u);
                    for (int n = 0; n < 2 && pool.Count > 0; n++)
                    {
                        int i = random.Next(pool.Count);
                        pool[i].AddBuff(1, 1);
                        pool.RemoveAt(i);
                    }
                    return false;
                default:
                    return false;
            }
        }
    }
}
