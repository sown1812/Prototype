using System.Collections.Generic;

namespace Game.Logic.Tft
{
    /// <summary>Một tướng người chơi sở hữu (trên sân hoặc hàng chờ).</summary>
    public sealed class ChampionInstance
    {
        private readonly List<ItemDef> _items = new List<ItemDef>(TftRules.MaxItemsPerChampion);

        /// <summary>Duy nhất trong một ván; View dùng để nối với sự kiện giao tranh.</summary>
        public int Uid { get; }
        public ChampionDef Def { get; }
        public int Star { get; internal set; }
        public IReadOnlyList<ItemDef> Items => _items;

        public ChampionInstance(int uid, ChampionDef def, int star = 1)
        {
            Uid = uid;
            Def = def;
            Star = star;
        }

        /// <summary>Dựng lại tướng từ bản chụp (nhận qua mạng) – không kiểm tra luật ghép đồ.</summary>
        public static ChampionInstance Restore(int uid, ChampionDef def, int star, IEnumerable<ItemDef> items)
        {
            var c = new ChampionInstance(uid, def, star);
            if (items != null)
                foreach (var i in items)
                    if (i != null && !c.ItemsFull) c._items.Add(i);
            return c;
        }

        public bool ItemsFull => _items.Count >= TftRules.MaxItemsPerChampion;

        // Chỉ số hiển thị = gốc × sao + trang bị. Thưởng tộc/hệ chỉ áp khi vào giao tranh.
        public int MaxHp => Def.MaxHp * TftRules.StarStatPct(Star) / 100;
        public int Attack => Def.Attack * TftRules.StarStatPct(Star) / 100 + Sum(i => i.Attack);
        public int AbilityPower => Def.AbilityPower + Sum(i => i.AbilityPower);
        public int AttackSpeed => Def.AttackSpeed * (100 + Sum(i => i.AttackSpeedPct)) / 100;
        public int Armor => Def.Armor + Sum(i => i.Armor);
        public int MagicResist => Def.MagicResist + Sum(i => i.MagicResist);
        public int ManaStart => Def.ManaStart + Sum(i => i.ManaStart);

        internal void AddItem(ItemDef item) => _items.Add(item);
        internal void ReplaceItem(int index, ItemDef item) => _items[index] = item;
        internal void ClearItems() => _items.Clear();

        private int Sum(System.Func<ItemDef, int> f)
        {
            int s = 0;
            foreach (var i in _items) s += f(i);
            return s;
        }

        public override string ToString() => $"{Def.Id}#{Uid} {Star}*";
    }

    public enum LocationKind { Bench, Board }

    /// <summary>Vị trí của tướng: ô hàng chờ (Index) hoặc ô trên sân (Cell, toạ độ sân của mình).</summary>
    public readonly struct Location : System.IEquatable<Location>
    {
        public LocationKind Kind { get; }
        public int Index { get; }
        public Cell Cell { get; }

        private Location(LocationKind kind, int index, Cell cell)
        {
            Kind = kind;
            Index = index;
            Cell = cell;
        }

        public static Location Bench(int index) => new Location(LocationKind.Bench, index, default);
        public static Location Board(Cell cell) => new Location(LocationKind.Board, -1, cell);

        public bool Equals(Location o) => Kind == o.Kind && (Kind == LocationKind.Bench ? Index == o.Index : Cell == o.Cell);
        public override bool Equals(object obj) => obj is Location o && Equals(o);
        public override int GetHashCode() => Kind == LocationKind.Bench ? Index : 1000 + Cell.GetHashCode();
        public override string ToString() => Kind == LocationKind.Bench ? $"Bench({Index})" : $"Board{Cell}";
    }

    /// <summary>
    /// Trạng thái một người chơi trong ván. Chỉ <c>TftShop</c>/<c>TftMatch</c> được đổi trạng thái;
    /// các hàm Put/Take ở đây là thao tác thô, không kiểm tra luật.
    /// </summary>
    public sealed class TftPlayer
    {
        private readonly Dictionary<Cell, ChampionInstance> _board = new Dictionary<Cell, ChampionInstance>();

        public int Id { get; }
        public string Name { get; }
        public bool IsBot { get; }
        /// <summary>Một trong <see cref="TftRules.Avatars"/> (ảnh <c>avatars/avatar_&lt;id&gt;</c>); rỗng = chưa chọn.</summary>
        public string AvatarId { get; set; } = "";

        public int Hp { get; set; } = TftRules.StartHp;
        public int Gold { get; set; }
        public int Level { get; set; } = 1;
        public int Xp { get; set; }
        public int XpToNext => TftRules.XpToNext(Level);
        /// <summary>Dương = chuỗi thắng, âm = chuỗi thua.</summary>
        public int Streak { get; set; }
        /// <summary>0 = còn sống; 1..8 = hạng khi bị loại hoặc kết thúc.</summary>
        public int Placement { get; set; }
        public bool ShopLocked { get; set; }

        public IReadOnlyDictionary<Cell, ChampionInstance> Board => _board;
        public ChampionInstance[] Bench { get; } = new ChampionInstance[TftRules.BenchSize];
        public ItemDef[] ItemBench { get; } = new ItemDef[TftRules.ItemBenchSize];
        /// <summary>null = ô đã mua.</summary>
        public ChampionDef[] Shop { get; } = new ChampionDef[TftRules.ShopSize];

        public TftPlayer(int id, string name, bool isBot = false)
        {
            Id = id;
            Name = name;
            IsBot = isBot;
        }

        public bool IsAlive => Hp > 0;
        public int BoardLimit => Level;
        public int BoardCount => _board.Count;

        public ChampionInstance At(Location loc)
        {
            if (loc.Kind == LocationKind.Bench)
                return loc.Index >= 0 && loc.Index < Bench.Length ? Bench[loc.Index] : null;
            return _board.TryGetValue(loc.Cell, out var c) ? c : null;
        }

        /// <summary>Đặt (hoặc xoá khi null) tướng tại vị trí, không kiểm tra luật.</summary>
        public void Put(Location loc, ChampionInstance champion)
        {
            if (loc.Kind == LocationKind.Bench) { Bench[loc.Index] = champion; return; }
            if (champion == null) _board.Remove(loc.Cell);
            else _board[loc.Cell] = champion;
        }

        public int FirstFreeBench()
        {
            for (int i = 0; i < Bench.Length; i++) if (Bench[i] == null) return i;
            return -1;
        }

        public int FirstFreeItemSlot()
        {
            for (int i = 0; i < ItemBench.Length; i++) if (ItemBench[i] == null) return i;
            return -1;
        }

        /// <summary>Mọi tướng đang sở hữu kèm vị trí: sân trước (theo hàng rồi cột), sau đó hàng chờ – thứ tự cố định.</summary>
        public IEnumerable<(Location Where, ChampionInstance Champion)> AllChampions()
        {
            for (int r = 0; r < TftRules.HalfRows; r++)
                for (int c = 0; c < TftRules.BoardCols; c++)
                {
                    var cell = new Cell(c, r);
                    if (_board.TryGetValue(cell, out var ch)) yield return (Location.Board(cell), ch);
                }
            for (int i = 0; i < Bench.Length; i++)
                if (Bench[i] != null) yield return (Location.Bench(i), Bench[i]);
        }
    }
}
