using System;
using System.Collections.Generic;
using Game.Logic;
using UnityEngine;

namespace Game.View
{
    public enum GameLanguage { Vietnamese, English }

    /// <summary>Presentation-only translations. Mechanics and amounts stay in Logic.</summary>
    public static class Localization
    {
        public const string PreferenceKey = "Game.Language";
        private static GameLanguage _language;
        public static GameLanguage Language => _language;
        public static event Action Changed;

        private static readonly Dictionary<string, string[]> Strings = new Dictionary<string, string[]>
        {
            { "online_title", new[] { "Đấu trường 4 người", "4-player arena" } },
            { "online_hint", new[] { "Đặt tên, kết nối server và tìm phòng cùng ba người chơi khác.", "Choose a name, connect to a server and join three other players." } },
            { "player_name", new[] { "Tên người chơi", "Player name" } },
            { "player_name_hint", new[] { "Tên của bạn (tối đa 16 ký tự)", "Your name (up to 16 characters)" } },
            { "server_address", new[] { "Địa chỉ server", "Server address" } },
            { "server_hint", new[] { "ws://localhost:5080/ws", "ws://localhost:5080/ws" } },
            { "find_match", new[] { "Tìm trận", "Find match" } },
            { "create_room", new[] { "Tạo phòng", "Create room" } },
            { "join_room", new[] { "Vào phòng", "Join room" } },
            { "join_code", new[] { "Vào phòng riêng bằng mã", "Join a private room with a code" } },
            { "room_hint", new[] { "Mã gồm 6 ký tự", "6-character room code" } },
            { "invalid_room", new[] { "Mã phòng gồm 6 chữ cái hoặc chữ số.", "Room codes contain 6 letters or numbers." } },
            { "copy_code", new[] { "Sao chép mã", "Copy code" } },
            { "start_room", new[] { "Bắt đầu", "Start match" } },
            { "private_lobby_hint", new[] { "Chia sẻ mã để bạn bè vào phòng. Chủ phòng bắt đầu khi đã sẵn sàng; bot lấp ghế trống.", "Share the code with friends. The host starts the match when ready; bots fill empty seats." } },
            { "waiting_host", new[] { "Chờ chủ phòng bắt đầu", "Waiting for the host to start" } },
            { "reconnecting", new[] { "Đang kết nối lại… (lần {0}/3)", "Reconnecting… (attempt {0}/3)" } },
            { "spectating", new[] { "Đang xem: {0}", "Watching: {0}" } },
            { "watch_player", new[] { "Bấm để xem", "Click to watch" } },
            { "settings", new[] { "Cài đặt", "Settings" } },
            { "sfx_volume", new[] { "Âm thanh hiệu ứng", "Sound effects" } },
            { "music_volume", new[] { "Nhạc nền", "Music" } },
            { "close", new[] { "Đóng", "Close" } },
            { "new_match", new[] { "Tìm trận mới", "Find another match" } },
            { "connecting", new[] { "Đang kết nối và tìm phòng…", "Connecting and finding a room…" } },
            { "default_player", new[] { "Người chơi", "Player" } },
            { "back", new[] { "Quay lại", "Back" } },
            { "invalid_server", new[] { "Nhập địa chỉ server hợp lệ bắt đầu bằng ws:// hoặc wss://.", "Enter a valid server address beginning with ws:// or wss://." } },
            { "connect_failed", new[] { "Không kết nối được server. Kiểm tra địa chỉ rồi thử lại.", "Could not connect. Check the server address and try again." } },
            { "server_error", new[] { "Server không thể hoàn tất yêu cầu. Vui lòng tìm trận lại.", "The server could not complete the request. Please find a match again." } },
            { "disconnected", new[] { "Đã mất kết nối với server. Bạn có thể tìm trận lại.", "Disconnected from the server. You can find another match." } },
            { "lobby_title", new[] { "Phòng chờ", "Waiting room" } },
            { "lobby_hint", new[] { "Đủ bốn người sẽ bắt đầu ngay. Hết thời gian, bot sẽ lấp các ghế trống.", "The match starts when four players join. Bots fill empty seats when time runs out." } },
            { "room_code", new[] { "Mã phòng · {0}", "Room · {0}" } },
            { "lobby_countdown", new[] { "Bắt đầu sau {0}s", "Starts in {0}s" } },
            { "seat_empty", new[] { "Ghế trống", "Empty seat" } },
            { "seat_waiting", new[] { "Đang chờ người chơi…", "Waiting for a player…" } },
            { "self_short", new[] { "Bạn", "You" } },
            { "player_stats", new[] { "{0} mạng · {1} cúp", "{0} lives · {1} wins" } },
            { "bot", new[] { "Bot", "Bot" } },
            { "playing", new[] { "Đang chơi", "Playing" } },
            { "ready", new[] { "Sẵn sàng", "Ready" } },
            { "cancel_ready", new[] { "Huỷ sẵn sàng", "Unready" } },
            { "eliminated", new[] { "Đã bị loại", "Eliminated" } },
            { "connection_lost", new[] { "Mất kết nối", "Disconnected" } },
            { "waiting_title", new[] { "Chờ lượt tiếp theo", "Waiting for the next round" } },
            { "waiting_hint", new[] { "Server đang chờ các trận còn lại kết thúc.", "The server is waiting for the other battles to finish." } },
            { "waiting_opponents", new[] { "Chờ các đối thủ kết thúc trận…", "Waiting for the other battles…" } },
            { "eliminated_title", new[] { "Bạn đã bị loại", "You have been eliminated" } },
            { "eliminated_hint", new[] { "Bấm người còn sống trên bảng để chọn trận muốn xem.", "Click a surviving player in the standings to choose who to watch." } },
            { "data_mismatch", new[] { "Phiên bản dữ liệu khác server", "Unit data version differs from the server" } },
            { "ghost", new[] { "(bóng)", "(ghost)" } },
            { "match_complete", new[] { "Trận đấu kết thúc", "Match complete" } },
            { "placement", new[] { "Hạng #{0}", "Rank #{0}" } },
            { "first_place", new[] { "Bạn đứng đầu phòng!", "You won the room!" } },
            { "standings_hint", new[] { "Bảng xếp hạng do server xác nhận.", "Final rankings confirmed by the server." } },
            { "zodiac", new[] { "Con giáp", "Zodiac" } },
            { "gold", new[] { "Vàng", "Gold" } },
            { "lives", new[] { "Mạng", "Lives" } },
            { "wins", new[] { "Chiến thắng", "Wins" } },
            { "round", new[] { "Vòng", "Round" } },
            { "time", new[] { "Thời gian", "Time left" } },
            { "language", new[] { "Ngôn ngữ", "Language" } },
            { "team", new[] { "Đội hình của bạn", "Your team" } },
            { "front", new[] { "Tiền tuyến →", "Front line →" } },
            { "shop", new[] { "Cửa hàng", "Shop" } },
            { "food", new[] { "Đồ ăn", "Food" } },
            { "feed_hint", new[] { "Chọn đồ ăn, rồi chọn quân để cho ăn.", "Select food, then choose a team unit to feed." } },
            { "cost", new[] { "{0} vàng / quân", "{0} gold / unit" } },
            { "food_cost", new[] { "{0} vàng", "{0} gold" } },
            { "reroll", new[] { "Đổi shop · {0} vàng", "Reroll · {0} gold" } },
            { "sell", new[] { "Bán · +{0} vàng", "Sell · +{0} gold" } },
            { "freeze", new[] { "Giữ quân", "Freeze" } },
            { "unfreeze", new[] { "Bỏ giữ", "Unfreeze" } },
            { "frozen", new[] { "Đã giữ", "Frozen" } },
            { "battle", new[] { "Vào trận", "Battle" } },
            { "phase", new[] { "Chuẩn bị", "Preparation" } },
            { "prep_hint", new[] { "Chọn quân ở shop, rồi chọn ô để mua hoặc gộp. Chọn hai quân trên bàn để đổi chỗ hoặc gộp.", "Select a shop unit, then a slot to buy or merge. Select two team units to swap or merge." } },
            { "selection", new[] { "Thông tin quân", "Unit details" } },
            { "select_hint", new[] { "Chọn một quân để xem kỹ năng", "Select a unit to view its ability" } },
            { "tier", new[] { "Bậc {0}", "Tier {0}" } },
            { "level", new[] { "Cấp {0}", "Lv {0}" } },
            { "level_up", new[] { "Lên cấp!", "Level up!" } },
            { "no_ability", new[] { "Không có kỹ năng.", "No ability." } },
            { "ability", new[] { "Kỹ năng kích hoạt", "Ability triggered" } },
            { "you", new[] { "Đội của bạn", "Your team" } },
            { "enemy", new[] { "Đối thủ", "Opponent" } },
            { "combat", new[] { "Đang giao chiến", "In battle" } },
            { "speed", new[] { "Tốc độ · ×{0}", "Speed · ×{0}" } },
            { "win", new[] { "Thắng trận", "Round won" } },
            { "loss", new[] { "Thua trận · −{0} mạng", "Round lost · −{0} lives" } },
            { "loss_one", new[] { "Thua trận · −{0} mạng", "Round lost · −{0} life" } },
            { "loss_plain", new[] { "Thua trận", "Round lost" } },
            { "draw", new[] { "Hòa trận", "Draw" } },
            { "victory", new[] { "Chiến thắng!", "Victory!" } },
            { "defeat", new[] { "Hẹn gặp ở ván sau!", "Better luck next time!" } },
            { "game_over", new[] { "Kết thúc ván", "Run complete" } },
            { "result", new[] { "Vòng {0}   ·   {1}/{2} chiến thắng   ·   {3} mạng", "Round {0}   ·   {1}/{2} wins   ·   {3} lives" } },
            { "restart", new[] { "Chơi lại", "Play again" } },
            { "empty", new[] { "Ô trống", "Empty slot" } },
            { "error_gold", new[] { "Bạn chưa đủ vàng cho thao tác này.", "You need more gold for this action." } },
            { "error_occupied", new[] { "Chọn ô trống hoặc quân cùng loại để gộp.", "Choose an empty slot or a matching unit to merge." } },
            { "error_board_empty", new[] { "Ô này chưa có quân.", "This slot is empty." } },
            { "error_shop_empty", new[] { "Ô cửa hàng này đã trống.", "This shop slot is empty." } },
            { "error_same_slot", new[] { "Chọn một ô khác để di chuyển.", "Choose another slot to move to." } },
            { "error_index", new[] { "Hãy chọn một ô hợp lệ.", "Please choose a valid slot." } },
            { "error_max_level", new[] { "Quân này đã đạt cấp tối đa.", "This unit is already at max level." } },
            { "error_different", new[] { "Chỉ gộp được hai quân cùng loại.", "Only matching units can be merged." } },
            { "unit.ant", new[] { "Kiến", "Ant" } },
            { "unit.mosquito", new[] { "Muỗi", "Mosquito" } },
            { "unit.toad", new[] { "Cóc", "Toad" } },
            { "unit.duck", new[] { "Vịt", "Duck" } },
            { "unit.rat", new[] { "Chuột (Tý)", "Rat (Tý)" } },
            { "unit.otter", new[] { "Rái cá", "Otter" } },
            { "unit.hedgehog", new[] { "Nhím", "Hedgehog" } },
            { "unit.carp", new[] { "Cá chép", "Carp" } },
            { "unit.rooster", new[] { "Gà (Dậu)", "Rooster (Dậu)" } },
            { "unit.cat", new[] { "Mèo (Mão)", "Cat (Mão)" } },
            { "unit.crane", new[] { "Hạc", "Crane" } },
            { "unit.turtle", new[] { "Rùa", "Turtle" } },
            { "unit.dog", new[] { "Chó (Tuất)", "Dog (Tuất)" } },
            { "unit.goat", new[] { "Dê (Mùi)", "Goat (Mùi)" } },
            { "unit.monkey", new[] { "Khỉ (Thân)", "Monkey (Thân)" } },
            { "unit.crocodile", new[] { "Cá sấu", "Crocodile" } },
            { "unit.bear", new[] { "Gấu", "Bear" } },
            { "unit.pig", new[] { "Lợn (Hợi)", "Pig (Hợi)" } },
            { "unit.snake", new[] { "Rắn (Tỵ)", "Snake (Tỵ)" } },
            { "unit.horse", new[] { "Ngựa (Ngọ)", "Horse (Ngọ)" } },
            { "unit.elephant", new[] { "Voi", "Elephant" } },
            { "unit.saola", new[] { "Sao la", "Saola" } },
            { "unit.liondance", new[] { "Lân", "Lion Dancer" } },
            { "unit.buffalo", new[] { "Trâu (Sửu)", "Buffalo (Sửu)" } },
            { "unit.tiger", new[] { "Hổ (Dần)", "Tiger (Dần)" } },
            { "unit.dragon", new[] { "Rồng (Thìn)", "Dragon (Thìn)" } },
            { "unit.phoenix", new[] { "Phượng hoàng", "Phoenix" } },
            { "unit.goldenturtle", new[] { "Kim Quy", "Golden Turtle" } },
            { "unit.lacbird", new[] { "Chim Lạc", "Lac Bird" } },
            { "unit.jaderabbit", new[] { "Thỏ Ngọc", "Jade Rabbit" } },
            { "unit.toad_baby", new[] { "Cóc con", "Toadlet" } },
            { "unit.phoenix_chick", new[] { "Phượng non", "Phoenix Chick" } },
            { "food.apple", new[] { "Táo", "Apple" } },
            { "food.salad", new[] { "Salad", "Salad" } },
            { "food.chocolate", new[] { "Sô-cô-la", "Chocolate" } },
            { "food.pear", new[] { "Lê", "Pear" } },
            { "food.apple.description", new[] { "Quân được cho ăn nhận vĩnh viễn +1 công / +1 máu.", "Permanently give the fed unit +1 attack / +1 health." } },
            { "food.salad.description", new[] { "Hai quân ngẫu nhiên nhận vĩnh viễn +1 công / +1 máu.", "Permanently give two random team units +1 attack / +1 health." } },
            { "food.chocolate.description", new[] { "Quân được cho ăn nhận +1 kinh nghiệm.", "Give the fed unit +1 experience." } },
            { "food.pear.description", new[] { "Quân được cho ăn nhận vĩnh viễn +2 công / +2 máu.", "Permanently give the fed unit +2 attack / +2 health." } },
            { AbilityIds.FaintAttackBehind, new[] { "Khi bị hạ: quân phía sau nhận +2 công × cấp.", "On faint: give the ally behind +2 attack × level." } },
            { AbilityIds.FaintHealthBehind, new[] { "Khi bị hạ: quân phía sau nhận +3 máu × cấp.", "On faint: give the ally behind +3 health × level." } },
            { AbilityIds.FaintBuffTwoBehind, new[] { "Khi bị hạ: hai quân phía sau nhận +1 công / +1 máu × cấp.", "On faint: give the two allies behind +1 attack / +1 health × level." } },
            { AbilityIds.FaintDamageAll, new[] { "Khi bị hạ: gây 2 sát thương × cấp lên mọi quân của cả hai bên.", "On faint: deal 2 damage × level to every unit on both teams." } },
            { AbilityIds.StartSnipeRandom, new[] { "Đầu trận: gây 1 sát thương lên số địch ngẫu nhiên bằng cấp của mình.", "Battle start: deal 1 damage to random enemies. Target count equals level." } },
            { AbilityIds.StartSnipeLast, new[] { "Đầu trận: gây 3 sát thương × cấp lên quân cuối hàng địch.", "Battle start: deal 3 damage × level to the last enemy." } },
            { AbilityIds.StartBuffAhead, new[] { "Đầu trận: tăng công cho quân phía trước bằng nửa công của mình (tối thiểu 1) × cấp.", "Battle start: give the ally ahead half your attack (minimum 1) × level." } },
            { AbilityIds.BuyBuffRandom, new[] { "Khi mua: một đồng đội ngẫu nhiên nhận vĩnh viễn +1 công / +1 máu × cấp.", "On buy: permanently give a random ally +1 attack / +1 health × level." } },
            { AbilityIds.SellGold, new[] { "Khi bán: nhận thêm 1 vàng × cấp.", "On sell: gain 1 extra gold × level." } },
            { AbilityIds.SellHealthTwo, new[] { "Khi bán: hai đồng đội ngẫu nhiên nhận vĩnh viễn +1 máu × cấp.", "On sell: permanently give two random allies +1 health × level." } },
            { AbilityIds2.FaintSummonToad, new[] { "Bị hạ: triệu hồi Cóc con 1/1 (×cấp).", "On faint: summon a 1/1 Toadlet (×level)." } },
            { AbilityIds2.FaintRebirth, new[] { "Bị hạ: tái sinh thành Phượng non 3/3 (×cấp).", "On faint: reborn as a 3/3 Phoenix Chick (×level)." } },
            { AbilityIds2.FaintStrikeFront, new[] { "Bị hạ: gây sát thương bằng công của mình lên địch đầu hàng.", "On faint: deal damage equal to your attack to the front enemy." } },
            { AbilityIds2.HurtAttackSelf, new[] { "Bị thương: +2 công cho bản thân (×cấp).", "On hurt: gain +2 attack (×level)." } },
            { AbilityIds2.HurtRetaliate, new[] { "Bị thương: 3 sát thương lên 1 địch ngẫu nhiên (×cấp).", "On hurt: deal 3 damage to one random enemy (×level)." } },
            { AbilityIds2.HurtBuffBehind, new[] { "Bị thương: +1/+1 cho con phía sau (×cấp).", "On hurt: give the ally behind +1/+1 (×level)." } },
            { AbilityIds2.StartZodiacGuard, new[] { "Bắt đầu trận: +2 máu cho mọi con giáp đồng đội (×cấp).", "Battle start: give all allied Zodiac units +2 health (×level)." } },
            { AbilityIds2.StartZodiacBlessing, new[] { "Bắt đầu trận: +2/+2 cho mọi con giáp đồng đội khác (×cấp).", "Battle start: give all other allied Zodiac units +2/+2 (×level)." } },
            { AbilityIds2.StartRally, new[] { "Bắt đầu trận: +1 công cho mọi đồng đội (×cấp).", "Battle start: give all allies +1 attack (×level)." } },
            { AbilityIds2.StartDamageFrontTwo, new[] { "Bắt đầu trận: 2 sát thương lên 2 địch đầu hàng (×cấp).", "Battle start: deal 2 damage to the first two enemies (×level)." } },
            { AbilityIds2.StartFortify, new[] { "Bắt đầu trận: +3 máu cho bản thân và con phía sau (×cấp).", "Battle start: give yourself and the ally behind +3 health (×level)." } },
            { AbilityIds2.StartShieldFront, new[] { "Bắt đầu trận: +4 máu cho 2 đồng đội đầu hàng (×cấp).", "Battle start: give the first two allies +4 health (×level)." } },
            { AbilityIds2.StartTurnGold, new[] { "Đầu lượt: +1 vàng (×cấp).", "Turn start: gain +1 gold (×level)." } },
            { AbilityIds2.EndTurnGrowSelf, new[] { "Cuối lượt: tự +1 máu (×cấp).", "Turn end: gain +1 health (×level)." } },
            { AbilityIds2.EndTurnHealthTwo, new[] { "Cuối lượt: +1 máu cho 2 đồng đội ngẫu nhiên (×cấp).", "Turn end: give two random allies +1 health (×level)." } },
            { AbilityIds2.EndTurnBuffFront, new[] { "Cuối lượt: +1/+1 cho đồng đội đứng đầu (×cấp).", "Turn end: give the front ally +1/+1 (×level)." } },
            { AbilityIds2.EndTurnBank, new[] { "Cuối lượt: +1/+1 cho bản thân mỗi 2 vàng chưa tiêu, tối đa 3 lần (×cấp).", "Turn end: gain +1/+1 per 2 unspent gold, up to 3 times (×level)." } },
            { AbilityIds2.EndTurnBuffAll, new[] { "Cuối lượt: +1/+1 cho mọi đồng đội khác (×cấp).", "Turn end: give all other allies +1/+1 (×level)." } },
            { AbilityIds2.BuyExpRandom, new[] { "Khi mua: +1 kinh nghiệm cho 1 đồng đội ngẫu nhiên (×cấp).", "On buy: give one random ally +1 experience (×level)." } },
            { AbilityIds2.BuyBuffAll, new[] { "Khi mua: +1/+1 cho mọi đồng đội (×cấp).", "On buy: give all allies +1/+1 (×level)." } },
        };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Changed = null;
            _language = GameLanguage.Vietnamese;
        }

        public static void Initialize()
        {
            SetLanguage(PlayerPrefs.GetInt(PreferenceKey, 0) == 1 ? GameLanguage.English : GameLanguage.Vietnamese, false);
        }

        public static void SetLanguage(GameLanguage language, bool persist = true)
        {
            if (language != GameLanguage.Vietnamese && language != GameLanguage.English) language = GameLanguage.Vietnamese;
            if (persist)
            {
                PlayerPrefs.SetInt(PreferenceKey, (int)language);
                PlayerPrefs.Save();
            }
            if (_language == language) return;
            _language = language;
            Changed?.Invoke();
        }

        public static string Get(string key) => key != null && Strings.TryGetValue(key, out var pair) ? pair[(int)_language] : key ?? "";
        public static string Format(string key, params object[] args) => string.Format(Get(key), args);
        public static string UnitName(UnitDef def) => def == null ? "" : Strings.ContainsKey("unit." + def.Id) ? Get("unit." + def.Id) : def.Name;
        public static string AbilityDescription(Ability ability) => ability == null ? Get("no_ability") : Strings.ContainsKey(ability.Id) ? Get(ability.Id) : ability.Description;
        public static string FoodName(FoodDef food) => food == null ? "" : Strings.ContainsKey("food." + food.Id) ? Get("food." + food.Id) : food.Name;
        public static string FoodDescription(FoodDef food) => food == null ? "" : Strings.ContainsKey("food." + food.Id + ".description") ? Get("food." + food.Id + ".description") : food.Description;
    }
}
