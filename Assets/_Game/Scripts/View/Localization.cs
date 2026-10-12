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
            { "unit.pig", new[] { "Heo", "Pig" } },
            { "unit.otter", new[] { "Rái cá", "Otter" } },
            { "unit.beaver", new[] { "Hải ly", "Beaver" } },
            { "unit.hedgehog", new[] { "Nhím", "Hedgehog" } },
            { "unit.dodo", new[] { "Dodo", "Dodo" } },
            { "unit.flamingo", new[] { "Hồng hạc", "Flamingo" } },
            { "unit.crocodile", new[] { "Cá sấu", "Crocodile" } },
            { "unit.turtle", new[] { "Rùa", "Turtle" } },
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
