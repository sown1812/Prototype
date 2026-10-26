using System;
using System.Collections.Generic;
using System.Text;
using Game.Logic.Tft;

namespace Game.Net
{
    /// <summary>
    /// Giao thức v2 (TFT, endpoint <c>/tft</c>). Cùng kiểu phong bì JSON với v1 nhưng tách lớp để client SAP cũ ở <c>/ws</c> không đổi.
    /// Vị trí tướng mã hoá một số nguyên (<see cref="TftNet.EncodeLoc"/>): 0..8 = ô hàng chờ, 100 + hàng × 10 + cột = ô trên sân.
    /// </summary>
    public static class TftMsgType
    {
        // Client → Server
        public const string Hello = "hello";            // name, token (vào lại trận cũ), profile (khoá hồ sơ rank)
        public const string QuickMatch = "quick_match";
        public const string CreateRoom = "create_room";  // nhận mã ở lobby.roomId
        public const string JoinRoom = "join_room";      // roomCode
        public const string StartRoom = "start_room";    // chủ phòng riêng bắt đầu sớm (bot lấp chỗ trống)
        public const string Leave = "leave";
        public const string Buy = "buy";                // a = ô cửa hàng
        public const string Sell = "sell";              // from
        public const string Move = "move";              // from → to (ô đích có tướng thì đổi chỗ)
        public const string Reroll = "reroll";
        public const string BuyXp = "buy_xp";
        public const string Lock = "lock";              // bật/tắt khoá cửa hàng
        public const string Equip = "equip";            // a = ô hàng trang bị, to = tướng
        public const string Ready = "ready";            // bật/tắt sẵn sàng (mọi người thật sẵn sàng → hết pha chuẩn bị)
        public const string CombatDone = "combat_done"; // client phát lại xong trận
        public const string Spectate = "spectate";      // targetId – người đã bị loại chọn xem trận của ai
        public const string GetProfile = "get_profile";
        public const string GetLeaderboard = "get_leaderboard";

        // Server → Client
        public const string Welcome = "welcome";        // playerId, token, catalogHash
        public const string Rejoined = "rejoined";      // playerId, roomCode; sau đó là lobby/state/combat như thường
        public const string Lobby = "lobby";            // lobby
        public const string State = "state";            // state
        public const string Combat = "combat";          // combat
        public const string GameOver = "game_over";     // result
        public const string Error = "error";            // message
        public const string Profile = "profile";        // profileInfo
        public const string Leaderboard = "leaderboard"; // leaderboard
    }

    [Serializable]
    public class TftMessage
    {
        public string type = "";
        public string name = "";
        public string token = "";
        public string profile = "";
        public string roomCode = "";
        public string targetId = "";
        public string playerId = "";
        public string catalogHash = "";
        public string message = "";
        public int a = -1;
        public int from = -1;
        public int to = -1;

        public TftLobbyDto lobby;
        public TftStateDto state;
        public TftCombatDto combat;
        public TftResultDto result;
        public ProfileDto profileInfo;
        public LeaderboardEntryDto[] leaderboard;

        public static TftMessage Of(string type) => new TftMessage { type = type };
        public static TftMessage Action(string type, int a = -1, int from = -1, int to = -1) =>
            new TftMessage { type = type, a = a, from = from, to = to };
        public static TftMessage Move(Location from, Location to) =>
            Action(TftMsgType.Move, from: TftNet.EncodeLoc(from), to: TftNet.EncodeLoc(to));
        public static TftMessage Sell(Location from) => Action(TftMsgType.Sell, from: TftNet.EncodeLoc(from));
        public static TftMessage Equip(int itemSlot, Location target) => Action(TftMsgType.Equip, itemSlot, to: TftNet.EncodeLoc(target));
    }

    /// <summary>Tướng sở hữu (sân / hàng chờ). loc theo <see cref="TftNet.EncodeLoc"/>.</summary>
    [Serializable]
    public class TftChampionDto
    {
        public int uid;
        public string id = "";
        public int star = 1;
        public string[] items = new string[0];
        public int loc = -1;
    }

    [Serializable]
    public class TftPlayerDto
    {
        public string id = "";
        /// <summary>Id trong <c>TftMatch</c> (0..7); −1 khi còn ở sảnh.</summary>
        public int seat = -1;
        public string name = "";
        public bool isBot;
        public bool connected = true;
        public int hp;
        public int level;
        public int gold;
        public int streak;
        /// <summary>0 = còn sống.</summary>
        public int placement;
        public bool ready;
        public int rating;
        /// <summary>Sân + hàng chờ – công khai như TFT (bấm tên để xem bàn người khác).</summary>
        public TftChampionDto[] champions = new TftChampionDto[0];
    }

    [Serializable]
    public class TftLobbyDto
    {
        public string roomId = "";
        /// <summary>Giây tới lúc bắt đầu; &lt; 0 = phòng riêng chờ chủ phòng.</summary>
        public float startsIn;
        public int maxPlayers = TftRules.MaxPlayers;
        public bool isPrivate;
        public string hostId = "";
        public TftPlayerDto[] players = new TftPlayerDto[0];
    }

    [Serializable]
    public class TftStarUpDto
    {
        public int uid;
        public int newStar;
        public int loc = -1;
    }

    /// <summary>Toàn bộ trạng thái một người chơi được thấy. Gửi khi đổi pha và trả lời mỗi thao tác.</summary>
    [Serializable]
    public class TftStateDto
    {
        public string roomId = "";
        public int round;
        public int stage;
        public int stageRound;
        /// <summary>Tên <c>TftPhase</c>: Prep / Combat / Ended.</summary>
        public string phase = "";
        public bool isPve;
        /// <summary>Thời gian còn lại của pha (ms); −1 = không giới hạn.</summary>
        public int timeLeftMs = -1;
        public int seat = -1;
        public int hp;
        public int gold;
        public int level;
        public int xp;
        public int xpToNext;
        public int streak;
        public int placement;
        public bool shopLocked;
        public bool ready;
        public TftChampionDto[] champions = new TftChampionDto[0];
        /// <summary>Hàng trang bị, "" = ô trống.</summary>
        public string[] items = new string[0];
        /// <summary>Cửa hàng 5 ô, "" = đã mua.</summary>
        public string[] shop = new string[0];
        /// <summary>Thao tác vừa trả lời (type) + kết quả (<c>ShopError</c>, "None" = thành công); rỗng khi là cập nhật pha.</summary>
        public string lastAction = "";
        public string lastResult = "";
        public TftStarUpDto[] starUps = new TftStarUpDto[0];
        public string combinedItem = "";
        public int goldGained;
        public TftPlayerDto[] players = new TftPlayerDto[0];
    }

    /// <summary>Một đơn vị trong đội hình giao tranh: tướng (champion) hoặc quái (creep, Uid âm). Toạ độ là toạ độ sân của phe đó.</summary>
    [Serializable]
    public class TftUnitDto
    {
        public int uid;
        public string champion = "";
        public string creep = "";
        public int star = 1;
        public string[] items = new string[0];
        public int col;
        public int row;
    }

    [Serializable]
    public class TftLootDto
    {
        /// <summary>"" khi là vàng.</summary>
        public string item = "";
        public int gold;
    }

    /// <summary>
    /// Trận của người nhận (hoặc trận đang xem nếu đã bị loại). Server đã mô phỏng; client chỉ phát lại nhật ký
    /// (<see cref="TftNet.ToResult"/>, <see cref="TftNet.ToSetup"/>) – không cần cùng brain hay seed.
    /// </summary>
    [Serializable]
    public class TftCombatDto
    {
        public int round;
        public bool isPve;
        public bool isGhost;
        /// <summary>Phe của người nhận (hoặc người đang được xem): 0 = A, 1 = B.</summary>
        public int selfSide;
        public string opponentId = "";
        public string opponentName = "";
        public bool spectating;
        public string subjectId = "";
        public string subjectName = "";
        public TftUnitDto[] setupA = new TftUnitDto[0];
        public TftUnitDto[] setupB = new TftUnitDto[0];
        /// <summary>Nhật ký phẳng, mỗi sự kiện <see cref="TftNet.EventStride"/> số – xem <see cref="TftNet.ToResult"/>.</summary>
        public int[] events = new int[0];
        /// <summary>Bảng tra AbilityId cho cột abilityIndex của sự kiện.</summary>
        public string[] abilityIds = new string[0];
        public int winner;
        public int durationMs;
        public int survivorsA;
        public int survivorsB;
        public int survivorStarsA;
        public int survivorStarsB;
        public int damageToA;
        public int damageToB;
        /// <summary>Đồ PvE người nhận sẽ được khi xong vòng (để thả orb lúc phát lại).</summary>
        public TftLootDto[] loot = new TftLootDto[0];

        /// <summary>Như <c>CombatRecord.DamageToLoser</c> – số trên băng-rôn kết quả (hoà: phần lớn hơn).</summary>
        public int DamageToLoser() => winner == 0 ? damageToB : winner == 1 ? damageToA : Math.Max(damageToA, damageToB);
    }

    [Serializable]
    public class TftResultDto
    {
        public int placement;
        public int rounds;
        public TftPlayerDto[] standings = new TftPlayerDto[0];
        public int ratingBefore;
        public int ratingAfter;
        /// <summary>Id bậc rank (Rating.Tiers) – View tra "rank_" + id; rỗng nếu không tính rank.</summary>
        public string tier = "";
    }

    /// <summary>Chuyển đổi Logic ↔ DTO, dùng chung cho server và client Unity.</summary>
    public static class TftNet
    {
        public const int ProtocolVersion = 2;
        public const int BoardLocBase = 100;
        /// <summary>
        /// Số trường mỗi sự kiện trong <see cref="TftCombatDto.events"/>: TimeMs, Type, Source, Target, From.Col, From.Row,
        /// To.Col, To.Row, Amount, Hp, DamageType, IsCrit (0/1), Status, DurationMs, abilityIndex (−1 = không có), Projectile.
        /// </summary>
        public const int EventStride = 16;

        public static int EncodeLoc(Location loc) =>
            loc.Kind == LocationKind.Bench ? loc.Index : BoardLocBase + loc.Cell.Row * 10 + loc.Cell.Col;

        /// <summary>False khi mã nằm ngoài hàng chờ / nửa sân của mình.</summary>
        public static bool TryDecodeLoc(int code, out Location loc)
        {
            loc = default;
            if (code >= 0 && code < TftRules.BenchSize)
            {
                loc = Location.Bench(code);
                return true;
            }
            int v = code - BoardLocBase, row = v / 10, col = v % 10;
            if (v < 0 || row >= TftRules.HalfRows || col >= TftRules.BoardCols) return false;
            loc = Location.Board(new Cell(col, row));
            return true;
        }

        // ---------------- Người chơi ----------------

        public static TftChampionDto Champion(ChampionInstance c, Location where) => new TftChampionDto
        {
            uid = c.Uid,
            id = c.Def.Id,
            star = c.Star,
            items = ItemIds(c.Items),
            loc = EncodeLoc(where),
        };

        public static TftChampionDto[] Champions(TftPlayer p)
        {
            var list = new List<TftChampionDto>();
            foreach (var (where, c) in p.AllChampions()) list.Add(Champion(c, where));
            return list.ToArray();
        }

        public static TftPlayerDto Player(TftPlayer p, string id, bool connected, bool ready, int rating) => new TftPlayerDto
        {
            id = id,
            seat = p.Id,
            name = p.Name,
            isBot = p.IsBot,
            connected = connected,
            hp = Math.Max(0, p.Hp),
            level = p.Level,
            gold = p.Gold,
            streak = p.Streak,
            placement = p.Placement,
            ready = ready,
            rating = rating,
            champions = Champions(p),
        };

        /// <summary>Phần riêng của người nhận; roomId/phase/players do phòng điền.</summary>
        public static TftStateDto State(TftMatch match, TftPlayer p, ShopResult result, string action)
        {
            var dto = new TftStateDto
            {
                round = match.Round,
                stage = match.Stage,
                stageRound = match.StageRound,
                phase = match.Phase.ToString(),
                isPve = match.IsPveRound,
                seat = p.Id,
                hp = Math.Max(0, p.Hp),
                gold = p.Gold,
                level = p.Level,
                xp = p.Xp,
                xpToNext = p.XpToNext,
                streak = p.Streak,
                placement = p.Placement,
                shopLocked = p.ShopLocked,
                champions = Champions(p),
                items = new string[p.ItemBench.Length],
                shop = new string[p.Shop.Length],
                lastAction = action ?? "",
            };
            for (int i = 0; i < dto.items.Length; i++) dto.items[i] = p.ItemBench[i]?.Id ?? "";
            for (int i = 0; i < dto.shop.Length; i++) dto.shop[i] = p.Shop[i]?.Id ?? "";
            if (result != null)
            {
                dto.lastResult = result.Error.ToString();
                dto.combinedItem = result.CombinedItem?.Id ?? "";
                dto.goldGained = result.GoldGained;
                var ups = new TftStarUpDto[result.StarUps.Count];
                for (int i = 0; i < ups.Length; i++)
                {
                    var s = result.StarUps[i];
                    ups[i] = new TftStarUpDto { uid = s.Uid, newStar = s.NewStar, loc = EncodeLoc(s.Location) };
                }
                dto.starUps = ups;
            }
            return dto;
        }

        /// <summary>
        /// Dựng bản sao <see cref="TftPlayer"/> từ trạng thái server để View dùng lại màn chuẩn bị offline
        /// (vẽ sân/hàng chờ/cửa hàng, đếm tộc/hệ). Không dùng để thao tác – thao tác gửi lên server.
        /// </summary>
        public static TftPlayer ToPlayer(TftStateDto s, string name, TftCatalog catalog = null)
        {
            catalog = catalog ?? TftCatalog.Default;
            var p = new TftPlayer(s.seat, name)
            {
                Hp = s.hp,
                Gold = s.gold,
                Level = s.level,
                Xp = s.xp,
                Streak = s.streak,
                Placement = s.placement,
                ShopLocked = s.shopLocked,
            };
            PutChampions(p, s.champions, catalog);
            for (int i = 0; i < p.ItemBench.Length && s.items != null && i < s.items.Length; i++) p.ItemBench[i] = catalog.FindItem(s.items[i]);
            for (int i = 0; i < p.Shop.Length && s.shop != null && i < s.shop.Length; i++) p.Shop[i] = catalog.FindChampion(s.shop[i]);
            return p;
        }

        /// <summary>Bàn của người khác (chỉ sân + hàng chờ + máu/cấp) để xem khi bấm tên.</summary>
        public static TftPlayer ToPlayer(TftPlayerDto d, TftCatalog catalog = null)
        {
            catalog = catalog ?? TftCatalog.Default;
            var p = new TftPlayer(d.seat, d.name, d.isBot) { Hp = d.hp, Level = Math.Max(1, d.level), Gold = d.gold, Streak = d.streak, Placement = d.placement };
            PutChampions(p, d.champions, catalog);
            return p;
        }

        private static void PutChampions(TftPlayer p, TftChampionDto[] list, TftCatalog catalog)
        {
            if (list == null) return;
            foreach (var c in list)
            {
                var def = catalog.FindChampion(c.id);
                if (def == null || !TryDecodeLoc(c.loc, out var loc)) continue;
                p.Put(loc, ChampionInstance.Restore(c.uid, def, c.star, Items(c.items, catalog)));
            }
        }

        // ---------------- Giao tranh ----------------

        public static TftCombatDto Combat(CombatRecord c, int selfSide)
        {
            var r = c.Result;
            var dto = new TftCombatDto
            {
                isPve = c.IsPve,
                isGhost = c.IsGhost,
                selfSide = selfSide,
                setupA = Setup(c.SetupA),
                setupB = Setup(c.SetupB),
                winner = r.Winner,
                durationMs = r.DurationMs,
                survivorsA = r.SurvivorsA,
                survivorsB = r.SurvivorsB,
                survivorStarsA = r.SurvivorStarsA,
                survivorStarsB = r.SurvivorStarsB,
                damageToA = c.DamageToA,
                damageToB = c.DamageToB,
            };
            var abilities = new List<string>();
            var flat = new int[r.Events.Count * EventStride];
            for (int i = 0; i < r.Events.Count; i++)
            {
                var e = r.Events[i];
                int ability = -1;
                if (!string.IsNullOrEmpty(e.AbilityId))
                {
                    ability = abilities.IndexOf(e.AbilityId);
                    if (ability < 0)
                    {
                        ability = abilities.Count;
                        abilities.Add(e.AbilityId);
                    }
                }
                int k = i * EventStride;
                flat[k] = e.TimeMs;
                flat[k + 1] = (int)e.Type;
                flat[k + 2] = e.Source;
                flat[k + 3] = e.Target;
                flat[k + 4] = e.From.Col;
                flat[k + 5] = e.From.Row;
                flat[k + 6] = e.To.Col;
                flat[k + 7] = e.To.Row;
                flat[k + 8] = e.Amount;
                flat[k + 9] = e.Hp;
                flat[k + 10] = (int)e.DamageType;
                flat[k + 11] = e.IsCrit ? 1 : 0;
                flat[k + 12] = (int)e.Status;
                flat[k + 13] = e.DurationMs;
                flat[k + 14] = ability;
                flat[k + 15] = (int)e.Projectile;
            }
            dto.events = flat;
            dto.abilityIds = abilities.ToArray();
            return dto;
        }

        public static TftUnitDto[] Setup(CombatSetup setup)
        {
            var arr = new TftUnitDto[setup.Entries.Count];
            for (int i = 0; i < arr.Length; i++)
            {
                var e = setup.Entries[i];
                arr[i] = new TftUnitDto
                {
                    uid = e.Uid,
                    champion = e.Champion?.Def.Id ?? "",
                    creep = e.Creep?.Id ?? "",
                    star = e.Champion?.Star ?? 1,
                    items = e.Champion != null ? ItemIds(e.Champion.Items) : new string[0],
                    col = e.Cell.Col,
                    row = e.Cell.Row,
                };
            }
            return arr;
        }

        /// <summary>Đội hình để View tra Uid trong nhật ký ra tướng/quái – dùng như <c>CombatRecord.SetupA/SetupB</c>.</summary>
        public static CombatSetup ToSetup(TftUnitDto[] units, TftCatalog catalog = null)
        {
            catalog = catalog ?? TftCatalog.Default;
            var s = new CombatSetup();
            if (units == null) return s;
            foreach (var u in units)
            {
                var cell = new Cell(u.col, u.row);
                var def = catalog.FindChampion(u.champion);
                if (def != null) s.Add(ChampionInstance.Restore(u.uid, def, u.star, Items(u.items, catalog)), cell);
                else if (catalog.FindCreep(u.creep) is CreepDef creep) s.Add(creep, cell);
            }
            return s;
        }

        /// <summary>Nhật ký + kết quả để phát lại bằng <c>CombatPlayer.Play</c> y như trận offline.</summary>
        public static CombatResult ToResult(TftCombatDto dto)
        {
            var flat = dto.events ?? new int[0];
            var events = new CombatEvent[flat.Length / EventStride];
            for (int i = 0; i < events.Length; i++)
            {
                int k = i * EventStride, ability = flat[k + 14];
                events[i] = new CombatEvent
                {
                    TimeMs = flat[k],
                    Type = (CombatEventType)flat[k + 1],
                    Source = flat[k + 2],
                    Target = flat[k + 3],
                    From = new Cell(flat[k + 4], flat[k + 5]),
                    To = new Cell(flat[k + 6], flat[k + 7]),
                    Amount = flat[k + 8],
                    Hp = flat[k + 9],
                    DamageType = (DamageType)flat[k + 10],
                    IsCrit = flat[k + 11] != 0,
                    Status = (StatusKind)flat[k + 12],
                    DurationMs = flat[k + 13],
                    AbilityId = ability >= 0 && dto.abilityIds != null && ability < dto.abilityIds.Length ? dto.abilityIds[ability] : null,
                    Projectile = (ProjectileKind)flat[k + 15],
                };
            }
            return new CombatResult(events, dto.winner, dto.durationMs, dto.survivorsA, dto.survivorsB, dto.survivorStarsA, dto.survivorStarsB);
        }

        // ---------------- Tiện ích ----------------

        private static string[] ItemIds(IReadOnlyList<ItemDef> items)
        {
            var ids = new string[items.Count];
            for (int i = 0; i < ids.Length; i++) ids[i] = items[i].Id;
            return ids;
        }

        private static IEnumerable<ItemDef> Items(string[] ids, TftCatalog catalog)
        {
            if (ids == null) yield break;
            foreach (var id in ids)
                if (catalog.FindItem(id) is ItemDef item) yield return item;
        }

        /// <summary>Băm số liệu danh mục – client so với welcome.catalogHash để phát hiện bản build lệch dữ liệu.</summary>
        public static string CatalogHash(TftCatalog catalog = null)
        {
            catalog = catalog ?? TftCatalog.Default;
            var sb = new StringBuilder().Append(ProtocolVersion);
            foreach (var c in catalog.Champions)
                sb.Append('|').Append(c.Id).Append(':').Append(c.Cost).Append(':').Append(c.TraitIds[0]).Append(':').Append(c.TraitIds[1])
                  .Append(':').Append(c.MaxHp).Append(':').Append(c.Attack).Append(':').Append(c.AbilityPower).Append(':').Append(c.AttackSpeed)
                  .Append(':').Append(c.Armor).Append(':').Append(c.MagicResist).Append(':').Append(c.Range).Append(':').Append(c.ManaStart)
                  .Append(':').Append(c.ManaMax).Append(':').Append(c.AbilityId).Append(':').Append((int)c.Role);
            foreach (var t in catalog.Traits) sb.Append('|').Append(t.Id).Append(':').Append(string.Join(",", t.Thresholds));
            foreach (var i in catalog.Items)
                sb.Append('|').Append(i.Id).Append(':').Append(i.RecipeA).Append('+').Append(i.RecipeB).Append(':').Append(i.Attack)
                  .Append(':').Append(i.AbilityPower).Append(':').Append(i.AttackSpeedPct).Append(':').Append(i.Armor)
                  .Append(':').Append(i.MagicResist).Append(':').Append(i.ManaStart);
            foreach (var c in catalog.Creeps)
                sb.Append('|').Append(c.Id).Append(':').Append(c.MaxHp).Append(':').Append(c.Attack).Append(':').Append(c.AttackSpeed)
                  .Append(':').Append(c.Armor).Append(':').Append(c.MagicResist).Append(':').Append(c.Range);
            ulong h = 14695981039346656037UL;
            foreach (byte b in Encoding.UTF8.GetBytes(sb.ToString()))
            {
                h ^= b;
                h *= 1099511628211UL;
            }
            return h.ToString("x16");
        }
    }
}
