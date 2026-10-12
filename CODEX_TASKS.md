# CODEX TASKS – làn VIEW + DATA (2026-10-12)

Đọc `AGENTS.md`. **Không sửa `Scripts/Logic/` và `Tests/`** (Claude giữ làn Logic). Logic đã xong & commit `fce71a2`, 91 test pass. Làm tuần tự T1→T7, mỗi task 1 commit (`VIEW: ...`), chạy test Unity như lần trước, cập nhật `ROADMAP.md` + ghi ngắn vào `HANDOFF.md`.

## API Logic mới (chỉ đọc)
- **Roster 32 UnitData** trong `Data/Units` (30 bán + 2 token tier 0). `UnitDef.IsZodiac` (bool), `UnitData.zodiac`. Tier 1–6 (`GameRules.MaxTier = 6`).
- `BattleEventType.Summon`: `TargetId` = id mới (≥200), `SourceId` = con vừa bị hạ, `Side`, `Index` (vị trí trong hàng **còn sống** bên đó, 0 = đầu), `Def`, `Attack`, `Health`. Token: `SummonDefs.ToadBaby` (`toad_baby`), `SummonDefs.PhoenixChick` (`phoenix_chick`) – tra sprite bằng `UnitDatabase.Find(def.Id)` như thường.
- Trigger mới: `OnHurt` (trong trận, đi qua `AbilityTrigger` event như cũ), `OnStartTurn` (chạy trong `ShopLogic.StartRound()`), `OnEndTurn` (chạy trong `GameLoop.EndTurn()` trước trận). Cả hai đều ghi `Shop.LastActivations` (abilityId, boardIndex).
- 30 ability id: `AbilityIds` (10 cũ) + `AbilityIds2` (20 mới) – mô tả tiếng Việt ở `Ability.Description`.

## T1 – Localization cho roster mới
- `Localization.cs`: xoá `unit.beaver/dodo/flamingo`; thêm `unit.<id>` cho bảng dưới; thêm chuỗi Việt/Anh cho 20 ability id mới (tiếng Việt lấy nguyên `Description`, tiếng Anh dịch sát nghĩa, giữ "(×cấp)" → "(×level)").
- Sửa test View đang giả định 10 quân → duyệt toàn bộ `UnitDatabase` (32), kiểm độ vừa chữ cho cả 30 mô tả.

| id | VI | EN | | id | VI | EN |
|---|---|---|---|---|---|---|
| ant | Kiến | Ant | | crocodile | Cá sấu | Crocodile |
| mosquito | Muỗi | Mosquito | | bear | Gấu | Bear |
| toad | Cóc | Toad | | pig | Lợn (Hợi) | Pig (Hợi) |
| duck | Vịt | Duck | | snake | Rắn (Tỵ) | Snake (Tỵ) |
| rat | Chuột (Tý) | Rat (Tý) | | horse | Ngựa (Ngọ) | Horse (Ngọ) |
| otter | Rái cá | Otter | | elephant | Voi | Elephant |
| hedgehog | Nhím | Hedgehog | | saola | Sao la | Saola |
| carp | Cá chép | Carp | | liondance | Lân | Lion Dancer |
| rooster | Gà (Dậu) | Rooster (Dậu) | | buffalo | Trâu (Sửu) | Buffalo (Sửu) |
| cat | Mèo (Mão) | Cat (Mão) | | tiger | Hổ (Dần) | Tiger (Dần) |
| crane | Hạc | Crane | | dragon | Rồng (Thìn) | Dragon (Thìn) |
| turtle | Rùa | Turtle | | phoenix | Phượng hoàng | Phoenix |
| dog | Chó (Tuất) | Dog (Tuất) | | goldenturtle | Kim Quy | Golden Turtle |
| goat | Dê (Mùi) | Goat (Mùi) | | lacbird | Chim Lạc | Lac Bird |
| monkey | Khỉ (Thân) | Monkey (Thân) | | jaderabbit | Thỏ Ngọc | Jade Rabbit |
| toad_baby | Cóc con | Toadlet | | phoenix_chick | Phượng non | Phoenix Chick |

## T2 – Hỗ trợ cơ chế mới trong View
- `BattleView`: xử lý `Summon` (tạo UnitView, chèn vào list sống đúng `Index`, relayout có tween).
- Thẻ quân: nhãn nhỏ "Con giáp" / "Zodiac" khi `Def.IsZodiac`; tier hiển thị tới 6.
- `PrepController.Show()`: hiện `Shop.LastActivations` (kỹ năng đầu lượt, vd Gà +vàng) như Buy/Sell đang làm.

## T3 – Animation pha chuẩn bị (dùng `View/Fx.cs`: Burst, Projectile, Hop, Shake, Punch)
- Idle: thân quân nhấp nhô nhẹ (sin, lệch pha ngẫu nhiên), không ảnh hưởng layout.
- Mua: quân rơi xuống ô + nảy (scale 0→1.15→1). Bán: Burst + chữ "+N vàng" bay lên.
- Reroll: thẻ shop lật (scaleX 1→0→1, so le 0.05s). Đóng băng: viền xanh băng fade-in.
- Chỉ số đổi: badge Công/Máu `Punch`. HUD vàng/mạng đổi: `Punch` con số.
- Lên cấp: Burst vàng + "Lên cấp!" (đã có chuỗi).

## T4 – Kéo thả
- Kéo quân shop → ô bàn (Buy, ô trùng loại = gộp), đồ ăn → quân (BuyFood), quân bàn → ô bàn (`MoveOrMerge`), quân bàn → nút Bán (Sell). Giữ nguyên thao tác bấm-bấm. Ô hợp lệ sáng lên khi đang kéo (dùng `Shop.CheckBuy`).

## T5 – Animation trận
- Mở trận: hai đội trượt vào từ hai mép (so le). Va chạm: hai con đầu `Hop` về giữa, rung + nháy đỏ khi trúng, rồi lùi về.
- Kỹ năng gây sát thương (event Damage có `SourceId` ≠ con đang va chạm): `Projectile` từ nguồn tới mục tiêu trước khi trừ máu.
- Bị hạ: xoay + bay lên + mờ; hàng sau `Hop` tiến lên. Buff: hạt xanh + Punch badge. Banner kết quả nảy vào.
- Tốc độ x1/x2 áp dụng cho mọi thời lượng.

## T6 – Cảnh 2.5D (vẫn uGUI/sprite 2D)
- Bóng elip mờ dưới mỗi quân (prep + battle), nền trận 2 lớp parallax nhẹ, sân đấu dạng mặt phẳng nghiêng (ảnh nền + hàng quân hơi chéo/xa nhỏ hơn 5–8%). Không đổi renderer, không thêm package.

## T7 – ART_ORDER.md
- Thêm mục mới cho 23 quân chưa có hình + 2 token + 4 đồ ăn, **tên file = `<id>.png`** (đồ ăn: `food_apple/salad/chocolate/pear.png`) để `ArtAutoImporter` tự gán. Cùng style prefix, quay mặt phải, 512×512. Con giáp: thêm chi tiết văn hoá Việt (khăn, chuông, hoa văn trống đồng) để khác thú thường. Đã có hình: ant, mosquito, otter, hedgehog, turtle, crocodile, pig.
- Xoá mục beaver/dodo/flamingo (đã gỡ khỏi game).

## T8 – ~~Chế độ chơi~~ (HUỶ – chỉ còn 1 chế độ online, Blitz/Daily đã xoá khỏi Logic)
- Vẫn làm: Localization cập nhật mô tả `end_turn_grow_self` (+1 máu) và `end_turn_buff_front` (+1/+1).

## T9 – Chế độ duy nhất: phòng online 4 người (ưu tiên cao nhất sau T5)
Server + giao thức + phiên client đã xong (commit `94c3382`). View chỉ cần nối UI. **Không sửa** `Scripts/Online`, `Scripts/Net`, `Server/` – cần đổi API thì ghi HANDOFF.

**API (`Game.Online.OnlineSession`, assembly `Game.Online` – thêm reference vào `Game.View.asmdef`):**
- `OnlineSession.Create(database)`; `Connect(url, name)`; sự kiện `Connected` → gọi `QuickMatch()`.
- Sự kiện (luồng chính): `LobbyChanged(LobbyDto)`, `StateChanged(StateDto)`, `BattleReceived(BattleDto, BattleResult)`, `GameOver(ResultDto)`, `Error(string)`, `Disconnected`.
- `Shop` : `IShopActions` (Logic) – có `State` (PlayerState), `CheckBuy/Buy/BuyFood/Sell/MoveOrMerge/Reroll/ToggleFreeze/ToggleFoodFreeze`, `LastActivations`, `LastLevelUpIndex`. Thao tác áp ngay tại chỗ rồi server ghi đè.
- `ToggleReady()` (thay nút Kết thúc lượt), `BattleDone()` (gọi khi BattleView phát xong), `Leave()`, `DefsMatch`, `LastState` (`timeLeft`, `phase` "Prep"/"Battle"/"Finished", `players[]` gồm name/hp/wins/ready/eliminated/isBot/connected/board).
- `BattleDto`: `selfIsA` (false → đảo hai phía khi hiển thị), `opponentName`, `ghost`, `outcome` "win"/"loss"/"draw", `hpLoss`.

**Việc cần làm:**
1. Màn bắt đầu: nhập tên + địa chỉ server (mặc định `OnlineSession.DefaultUrl`, lưu PlayerPrefs) + nút "Tìm trận". Bỏ luồng offline `GameLoop` khỏi GameBootstrap.
2. Phòng chờ: mã phòng, 4 ghế (tên / bot / trống), đếm ngược `startsIn` (đủ 4 người hoặc hết giờ → server thêm bot).
3. `PrepController` dùng `IShopActions` thay `ShopLogic` (đổi kiểu trường, gần như không đổi logic UI); vẽ lại khi `StateChanged`; đồng hồ đếm từ `state.timeLeft`; nút "Sẵn sàng / Huỷ sẵn sàng".
4. Bảng 4 người chơi (tên, mạng, cúp, sẵn sàng, bị loại, bot, mất kết nối) – luôn hiện ở cả prep và battle.
5. `BattleReceived` → `BattleView.Play(result, outcome, hpLoss)` + đảo phía nếu `!selfIsA`, nhãn đối thủ = `opponentName` (+ "(bóng)" nếu ghost) → xong gọi `BattleDone()` → chờ `StateChanged` phase Prep.
6. `GameOver`: hạng #1–#4 + bảng xếp hạng; nút "Tìm trận mới". `Error`/`Disconnected`: thông báo + về màn bắt đầu. `!DefsMatch`: dải cảnh báo "Phiên bản dữ liệu khác server".
7. Chuỗi Việt/Anh cho mọi màn mới.
8. Sửa `ReplayTests` (chạy trên bản copy Unity sạch: 3 fail – 2 do log lỗi URP `AutodeskInteractive.shadergraph` khi import lần đầu → dùng `LogAssert.ignoreFailingMessages = true` trong SetUp; 1 NullReference ở `FullGameThroughView...` – GameLoop giờ mặc định đối thủ bot) hoặc thay bằng test luồng online với session giả.

**Chạy thử:** `dotnet run --project Server/GameServer` (cổng 5080, xem `Server/README.md`), mở 2 client (Editor + bản build) cùng "Tìm trận". Kiểm tra tự động server: `dotnet run --project Server/TestClient -- ws://localhost:5080/ws 4`.

## T10 – UI cho phòng riêng / kết nối lại / xem trận (sau T9)
API mới trong `OnlineSession` (commit kèm file này): `CreateRoom()`, `JoinRoom(code)`, `StartRoom()`, `IsHost`, `RoomCode`, `Spectate(playerId)`; sự kiện `Reconnecting(int lần)`, `Rejoined`. Token kết nối lại tự lưu PlayerPrefs, tự thử lại 3 lần khi rớt mạng giữa trận – View chỉ hiển thị.
- Màn bắt đầu: thêm "Tạo phòng" và ô nhập mã + "Vào phòng".
- Phòng chờ riêng (`lobby.isPrivate`): hiện mã to + nút sao chép; `startsIn < 0` = chờ chủ phòng; chủ phòng (`IsHost`) thấy nút "Bắt đầu" (bot lấp chỗ trống).
- `Reconnecting`: lớp phủ "Đang kết nối lại… (lần n/3)"; `Rejoined`: ẩn lớp phủ (state/battle tới ngay sau).
- Trận có `battle.spectating`: tiêu đề "Đang xem: <subjectName>", không trừ mạng; bảng 4 người cho phép bấm tên người còn sống để `Spectate`.
- Nút cài đặt: thanh trượt `AudioService.Instance.SetSfxVolume/SetMusicVolume`. Gọi `Feel.MatchFound()` khi phòng bắt đầu, `Feel.Tick()` mỗi giây trong 5 giây cuối.

## T11 – Lỗi hiển thị (từ lần chạy thử bản build 2026-10-13)
- Trận: thẻ quân bị vỡ – ô tên và nhãn "T1" trắng lơ lửng phía trên con vật, không có nền thẻ phía sau.
- Trận: hai con đầu va nhau ở giữa thì tên chồng lên nhau ("Muỗi Muỗi", "Vịt Vịt") – tách khoảng cách hoặc ẩn tên khi va chạm.
- HUD: ô chiến thắng hiện "0 / 10" trong trận nhưng chỉ "0" ở pha chuẩn bị – thống nhất một kiểu.

## Xong khi
Compile sạch, toàn bộ test Logic + View pass, chơi được 1 ván tới vòng ≥ 11 thấy quân tier 6, Summon hiển thị đúng, cả hai ngôn ngữ không lỗi chữ.
