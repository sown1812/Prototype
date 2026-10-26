using System.Collections.Generic;

namespace Game.Logic.Tft
{
    public enum BotDifficulty { Easy, Normal, Hard }

    /// <summary>Tham số hành vi của bot; mỗi mức khó là một bộ số (<see cref="For"/>). Đổi được để thử trong BalanceSim.</summary>
    public sealed class BotProfile
    {
        /// <summary>Số vòng lên cấp chậm hơn đường chuẩn.</summary>
        public int LevelDelay;
        /// <summary>Nhiễu tối đa (0..n−1) cộng vào điểm khi chọn mua.</summary>
        public int Noise;
        /// <summary>Từ vòng này giữ lãi, mỗi vòng thêm 10 vàng tới <see cref="EconCap"/>; 0 = không giữ.</summary>
        public int EconFromRound;
        public int EconCap = 50;
        /// <summary>Máu ≤ mức này thì tiêu hết vàng.</summary>
        public int AllInHp;
        /// <summary>Máu ≤ mức này thì đổi tướng phần vàng dư.</summary>
        public int RollHp;
        /// <summary>Vàng ≥ mức này thì đổi tướng phần vàng dư (0 = không).</summary>
        public int RollAboveGold;
        /// <summary>Điểm cộng cho tộc/hệ chính và khi chạm mốc tộc/hệ lúc chọn đội.</summary>
        public int TraitWeight;
        /// <summary>true: dồn trang bị cho chủ lực/tank chính; false: lắp ngẫu nhiên.</summary>
        public bool CarryItems;

        // Số chọn bằng thí nghiệm 4 ghế gốc vs 4 ghế biến thể (600 ván, 2026-10-26): lên cấp sớm hơn đường chuẩn trễ 3 vòng
        // là sai lầm lớn nhất (top-4 23% khi sớm 2 vòng); không giữ lãi, ít ưu tiên tộc/hệ, đồ lắp ngẫu nhiên, không đổi
        // tướng mỗi thứ mất 3–5% top-4. Easy gom đủ các điểm yếu đó.
        public static BotProfile For(BotDifficulty d) => d switch
        {
            BotDifficulty.Easy => new BotProfile { LevelDelay = 0, Noise = 7, AllInHp = 15, RollHp = 0, TraitWeight = 1 },
            BotDifficulty.Normal => new BotProfile { LevelDelay = 3, Noise = 3, EconFromRound = 5, AllInHp = 35, RollHp = 40, RollAboveGold = 70, TraitWeight = 4, CarryItems = true },
            _ => new BotProfile { LevelDelay = 4, EconFromRound = 5, AllInHp = 50, RollHp = 50, RollAboveGold = 60, TraitWeight = 6, CarryItems = true },
        };
    }

    /// <summary>
    /// Bot pha chuẩn bị (GAME_DESIGN_TFT.md mục 8), heuristic thuần: theo 2 tộc/hệ chính từ tướng đang có, lên cấp theo
    /// vòng, giữ lãi (tới 50 vàng), dồn trang bị cho tướng chủ lực, tank hàng trước / đánh xa hàng sau.
    /// Mức khó là bộ tham số <see cref="BotProfile"/>.
    /// </summary>
    public sealed class TftBot : ITftAgent
    {
        private const int FocusTraits = 2;
        private const int BenchSoftLimit = 7;

        private readonly IRandom _random;
        private readonly List<string> _focus = new List<string>();

        public BotDifficulty Difficulty { get; }
        public BotProfile Profile { get; }
        /// <summary>Tộc/hệ bot đang theo (cho View/debug).</summary>
        public IReadOnlyList<string> Focus => _focus;

        public TftBot(BotDifficulty difficulty, IRandom random, BotProfile profile = null)
        {
            Difficulty = difficulty;
            Profile = profile ?? BotProfile.For(difficulty);
            _random = random;
        }

        /// <summary>Gắn bot cho mọi người chơi IsBot trong ván, seed riêng từng bot.</summary>
        public static void AttachAll(TftMatch match, BotDifficulty difficulty, int seed)
        {
            foreach (var p in match.Players)
                if (p.IsBot) match.SetAgent(p.Id, new TftBot(difficulty, new SeededRandom(seed * 31 + p.Id)));
        }

        public void Prep(TftMatch match, TftShop shop)
        {
            var p = shop.Player;
            int round = match.Round;
            ChooseFocus(p, match.Catalog);

            Level(shop, round);
            Buy(shop, round);
            Roll(shop, round);
            CleanBench(shop);
            ArrangeBoard(shop);
            EquipItems(shop);
        }

        // ---------------- Kinh tế ----------------

        /// <summary>Cấp mục tiêu theo vòng (đường chuẩn trễ <see cref="BotProfile.LevelDelay"/> vòng).</summary>
        public int TargetLevel(int round)
        {
            int r = round - Profile.LevelDelay;
            return r >= 22 ? 9 : r >= 16 ? 8 : r >= 12 ? 7 : r >= 9 ? 6 : r >= 6 ? 5 : r >= 4 ? 4 : 1;
        }

        /// <summary>Số vàng giữ lại để ăn lãi; máu thấp thì dốc hết.</summary>
        private int Reserve(TftPlayer p, int round)
        {
            if (Profile.EconFromRound <= 0 || round < Profile.EconFromRound || p.Hp <= Profile.AllInHp) return 0;
            return System.Math.Min(Profile.EconCap, (round - Profile.EconFromRound + 1) * TftRules.InterestPer);
        }

        private void Level(TftShop shop, int round)
        {
            var p = shop.Player;
            // Lên cấp đúng mốc được phép tụt dưới mức giữ lãi một bậc.
            int floor = System.Math.Max(0, Reserve(p, round) - TftRules.InterestPer);
            while (p.Level < TargetLevel(round) && p.Gold - TftRules.XpBuyCost >= floor)
                if (!shop.BuyXp().Ok) break;
        }

        private void Roll(TftShop shop, int round)
        {
            var p = shop.Player;
            bool wants = p.Hp <= Profile.RollHp || Profile.RollAboveGold > 0 && p.Gold >= Profile.RollAboveGold;
            if (!wants) return;
            int reserve = Reserve(p, round);
            for (int i = 0; i < 10 && p.Gold - TftRules.RerollCost >= reserve; i++)
            {
                if (!shop.Reroll().Ok) break;
                Buy(shop, round);
            }
        }

        // ---------------- Mua bán ----------------

        private void ChooseFocus(TftPlayer p, TftCatalog catalog)
        {
            var score = new Dictionary<string, int>();
            var seen = new HashSet<string>();
            foreach (var (_, c) in p.AllChampions())
            {
                if (!seen.Add(c.Def.Id)) continue;
                foreach (var t in c.Def.TraitIds)
                    score[t] = (score.TryGetValue(t, out int s) ? s : 0) + 2 + c.Def.Cost + c.Star;
            }
            _focus.Clear();
            // Điểm cao nhất trước, hoà thì theo thứ tự catalog – tất định.
            for (int k = 0; k < FocusTraits; k++)
            {
                TraitDef best = null;
                foreach (var t in catalog.Traits)
                    if (!_focus.Contains(t.Id) && Score(t) > 0 && (best == null || Score(t) > Score(best))) best = t;
                if (best == null) break;
                _focus.Add(best.Id);
            }

            int Score(TraitDef t) => score.TryGetValue(t.Id, out int s) ? s : 0;
        }

        /// <summary>Điểm muốn có một bản <paramref name="def"/>: gần gộp sao, hợp tộc/hệ chính, đắt.</summary>
        private int Want(TftPlayer p, ChampionDef def)
        {
            int copies = 0;
            foreach (var (_, c) in p.AllChampions()) if (c.Def.Id == def.Id) copies += ChampionPool.CopiesFor(c.Star);
            int s = def.Cost + (copies % 3) * 3 + (copies > 0 ? 2 : 0);
            foreach (var t in def.TraitIds) if (_focus.Contains(t)) s += Profile.TraitWeight;
            return s + Noise();
        }

        private int Noise() => Profile.Noise > 1 ? _random.Next(Profile.Noise) : 0;

        private void Buy(TftShop shop, int round)
        {
            var p = shop.Player;
            int threshold = round <= 3 ? 0 : 5;
            int reserve = Reserve(p, round);
            for (int slot = 0; slot < p.Shop.Length; slot++)
            {
                var def = p.Shop[slot];
                if (def == null) continue;
                int want = Want(p, def);
                if (want < threshold) continue;
                // Bản tạo gộp sao (đang có 2) thì mua cả khi phải tụt mốc lãi.
                bool pair = want >= def.Cost + 6;
                if (p.Gold - def.Cost < (pair ? 0 : reserve)) continue;
                if (p.FirstFreeBench() < 0) SellWorst(shop, def.Id);
                shop.Buy(slot);
            }
        }

        /// <summary>Giữ hàng chờ còn chỗ: bán tướng hàng chờ ít giá trị nhất khi quá ngưỡng.</summary>
        private void CleanBench(TftShop shop)
        {
            var p = shop.Player;
            int count = 0;
            foreach (var c in p.Bench) if (c != null) count++;
            while (count-- > BenchSoftLimit) if (!SellWorst(shop, null)) break;
        }

        private bool SellWorst(TftShop shop, string keepId)
        {
            var p = shop.Player;
            int worst = -1, worstScore = int.MaxValue;
            for (int i = 0; i < p.Bench.Length; i++)
            {
                var c = p.Bench[i];
                if (c == null || c.Def.Id == keepId) continue;
                int s = Keep(p, c);
                if (s < worstScore) { worst = i; worstScore = s; }
            }
            return worst >= 0 && shop.Sell(Location.Bench(worst)).Ok;
        }

        private int Keep(TftPlayer p, ChampionInstance c)
        {
            int s = ChampionPool.CopiesFor(c.Star) * c.Def.Cost * 2 + c.Items.Count * 10;
            foreach (var t in c.Def.TraitIds) if (_focus.Contains(t)) s += 4;
            int same = 0;
            foreach (var (_, o) in p.AllChampions()) if (o != c && o.Def.Id == c.Def.Id && o.Star == c.Star) same++;
            return s + same * 5;
        }

        // ---------------- Đội hình ----------------

        /// <summary>Chọn tướng mạnh nhất cho đủ giới hạn, rồi xếp: tank hàng 3, sát thủ hàng 2, còn lại hàng 0–1.</summary>
        private void ArrangeBoard(TftShop shop)
        {
            var p = shop.Player;
            var all = new List<(Location Where, ChampionInstance Champion)>(p.AllChampions());
            var picked = PickTeam(p, all);
            var pickedSet = new HashSet<ChampionInstance>(picked);

            // Đưa tướng được chọn từ hàng chờ lên, đổi chỗ với tướng không được chọn nếu sân đã đầy.
            foreach (var c in picked)
            {
                var where = Find(p, c);
                if (where.Kind == LocationKind.Board) continue;
                Location? to = null;
                foreach (var (at, o) in p.AllChampions())
                    if (at.Kind == LocationKind.Board && !pickedSet.Contains(o)) { to = at; break; }
                if (to == null && p.BoardCount < p.BoardLimit)
                {
                    var free = TftMatch.FreeCell(p, true);
                    if (free != null) to = Location.Board(free.Value);
                }
                if (to != null) shop.Move(where, to.Value);
            }

            var cells = Layout(picked);
            for (int i = 0; i < picked.Count; i++)
            {
                var where = Find(p, picked[i]);
                if (where.Kind == LocationKind.Board && where.Cell != cells[i])
                    shop.Move(where, Location.Board(cells[i]));
            }
        }

        private List<ChampionInstance> PickTeam(TftPlayer p, List<(Location Where, ChampionInstance Champion)> all)
        {
            var pool = new List<ChampionInstance>();
            foreach (var e in all) pool.Add(e.Champion);
            var team = new List<ChampionInstance>();
            var ids = new HashSet<string>();
            while (team.Count < p.BoardLimit && pool.Count > 0)
            {
                int best = -1, bestScore = int.MinValue;
                for (int i = 0; i < pool.Count; i++)
                {
                    int s = Power(pool[i], team, ids);
                    if (s > bestScore) { best = i; bestScore = s; }
                }
                team.Add(pool[best]);
                ids.Add(pool[best].Def.Id);
                pool.RemoveAt(best);
            }
            return team;
        }

        /// <summary>Sức mạnh ước lượng khi thêm vào đội: giá × bản, trang bị, tộc/hệ chính, mốc tộc/hệ vừa chạm; trùng tướng thì kém.</summary>
        private int Power(ChampionInstance c, List<ChampionInstance> team, HashSet<string> ids)
        {
            int s = ChampionPool.CopiesFor(c.Star) * c.Def.Cost * 3 + c.Items.Count * 4;
            if (ids.Contains(c.Def.Id)) return s - 20;
            foreach (var t in c.Def.TraitIds)
            {
                if (_focus.Contains(t)) s += Profile.TraitWeight;
                int have = 0;
                foreach (var o in team) if (o.Def.HasTrait(t)) have++;
                if (have + 1 == 2 || have + 1 == 4) s += Profile.TraitWeight;
            }
            // Cần ít nhất 1 tank ở đầu đội.
            if (c.Def.Role == Role.Tank && !team.Exists(o => o.Def.Role == Role.Tank)) s += 4;
            return s;
        }

        /// <summary>Ô đứng cho từng tướng theo vai trò: tank hàng 3, sát thủ hàng 2, còn lại hàng 0–1; cột từ giữa ra.</summary>
        public static List<Cell> Layout(IReadOnlyList<ChampionInstance> team)
        {
            int[] cols = { 3, 2, 4, 1, 5, 0, 6 };
            var used = new HashSet<Cell>();
            var result = new List<Cell>();
            foreach (var c in team)
            {
                int[] rows = c.Def.Role == Role.Tank ? new[] { 3, 2, 1, 0 }
                    : c.Def.Role == Role.Assassin ? new[] { 2, 3, 1, 0 }
                    : new[] { 0, 1, 2, 3 };
                Cell pick = default;
                bool found = false;
                foreach (int r in rows)
                {
                    foreach (int col in cols)
                    {
                        var cell = new Cell(col, r);
                        if (used.Contains(cell)) continue;
                        pick = cell;
                        found = true;
                        break;
                    }
                    if (found) break;
                }
                used.Add(pick);
                result.Add(pick);
            }
            return result;
        }

        private static Location Find(TftPlayer p, ChampionInstance c)
        {
            foreach (var (where, o) in p.AllChampions()) if (o == c) return where;
            return Location.Bench(-1);
        }

        // ---------------- Trang bị ----------------

        /// <summary>Thành phần dồn cho chủ lực (tướng đánh xa/sát thủ giá trị nhất), giáp/bình cho tank chính; Easy lắp ngẫu nhiên.</summary>
        private void EquipItems(TftShop shop)
        {
            var p = shop.Player;
            if (p.BoardCount == 0) return;
            var board = new List<ChampionInstance>(p.Board.Values);
            board.Sort((a, b) => Value(b).CompareTo(Value(a)) != 0 ? Value(b).CompareTo(Value(a)) : a.Uid.CompareTo(b.Uid));
            var carry = board.Find(c => c.Def.Role == Role.Ranged || c.Def.Role == Role.Assassin) ?? board[0];
            var tank = board.Find(c => c.Def.Role == Role.Tank && c != carry);

            for (int i = 0; i < p.ItemBench.Length; i++)
            {
                var item = p.ItemBench[i];
                if (item == null) continue;
                ChampionInstance target;
                if (!Profile.CarryItems) target = board[_random.Next(board.Count)];
                else
                {
                    bool defensive = item.Id == "vest";
                    target = defensive && tank != null && CanTake(tank) ? tank : CanTake(carry) ? carry : tank ?? carry;
                }
                if (!CanTake(target)) target = board.Find(CanTake);
                if (target == null) return;
                shop.Equip(i, Find(p, target));
            }
        }

        private static int Value(ChampionInstance c) => ChampionPool.CopiesFor(c.Star) * c.Def.Cost * 10 + c.Def.Range;

        /// <summary>Còn ô trống hoặc đang cầm một thành phần lẻ (lắp vào sẽ ghép).</summary>
        private static bool CanTake(ChampionInstance c)
        {
            if (c == null) return false;
            if (!c.ItemsFull) return true;
            foreach (var i in c.Items) if (i.IsComponent) return true;
            return false;
        }
    }
}
