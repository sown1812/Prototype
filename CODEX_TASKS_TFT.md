# CODEX TASKS – làn VIEW + DATA, bản TFT pixel 2D (2026-10-25)

Codex đọc file này từ đầu đến cuối trước khi làm. Bản cũ `CODEX_TASKS.md` (kiểu Super Auto Pets, T1–T11) đã xong, chỉ để tham khảo cách làm.

## 0. Đọc trước (theo thứ tự)
1. `AGENTS.md` – phân làn và quy tắc chung.
2. `GAME_DESIGN_TFT.md` – luật, số liệu, 30 tướng, 12 tộc/hệ, 20 trang bị, 3 quái, mục 10 "Hiển thị".
3. `ROADMAP_TFT.md` – lịch theo tuần; task [VIEW]/[DATA] trong đó chính là các task C* bên dưới.
4. `ART_PROMPTS_PIXEL.md` – tên file ảnh, kích thước pixel, thư mục `Assets/_Game/Art/Pixel/<nhóm>/`.
5. `HANDOFF.md` – API Logic mới nhất. **Nếu HANDOFF khác mục 3 của file này thì theo HANDOFF.**

## 1. Phạm vi của Codex
- Được sửa: `Assets/_Game/Scripts/View/`, `Assets/_Game/Scripts/Data/`, `Assets/_Game/Scripts/Editor/`, `Assets/_Game/Data/`, `Assets/_Game/Prefabs/`, `Assets/_Game/Scenes/`, `Assets/_Game/Art/` (chỉ cấu hình import, không vẽ ảnh), `Assets/Settings/` (renderer URP, chỉ khi task ghi rõ).
- **Không sửa:** `Assets/_Game/Scripts/Logic/`, `Assets/_Game/Tests/`, `Scripts/Net/`, `Scripts/Online/`, `Server/`, `Tools/` (làn LOGIC – Claude). Cần đổi API thì ghi đề xuất vào `HANDOFF.md`.
- Không sửa `ProjectSettings/`, `Packages/manifest.json` trừ khi task ghi rõ.
- Làm trên nhánh `tft`. Mỗi task một commit, message `VIEW: C2 shop bar + drag and drop` hoặc `DATA: C1 champion assets`. Luôn commit kèm `.meta`.
- Test: không bắt buộc viết test View. Bắt buộc: compile sạch, không lỗi Console khi Play, test cũ còn liên quan vẫn pass (test của màn kiểu SAP cũ được phép xoá khi màn đó bị thay).
- Xong task: tick checkbox tương ứng trong `ROADMAP_TFT.md`, ghi 2–4 dòng vào đầu `HANDOFF.md` (làm gì, class mới, điều làn LOGIC cần biết).
- Màn kiểu SAP cũ (`Game.unity`, `PrepController`, `BattleView`…) **giữ nguyên** cho tới khi C5 chạy được; không sửa chúng trừ khi task yêu cầu. Code mới để trong `Scripts/View/Tft/`, namespace `Game.View.Tft`.

## 2. Thứ tự và phụ thuộc

| Task | Nội dung | Làm khi | Tuần mục tiêu |
|---|---|---|---|
| C0 | Nền móng: import pixel, scene, camera, lưới lục giác, UI kit, chuỗi Việt/Anh | **ngay** | 6 |
| C1 | DATA: ScriptableObject + 30 tướng, 12 tộc/hệ, 20 trang bị, 3 quái | LOGIC xong M1 | 6–7 |
| C2 | Màn chuẩn bị: bàn cờ, hàng chờ, cửa hàng, kéo thả | LOGIC xong M2 | 8 |
| C3 | Bảng tộc/hệ, trang bị, bảng thông tin | LOGIC xong M3 | 8–9 |
| C4 | Phát lại giao tranh từ nhật ký sự kiện | LOGIC xong M4 | 9–10 |
| C5 | Luồng ván 8 người chơi với máy, menu, kết quả | LOGIC xong M5 | 10 |
| C6 | Lớp phủ debug AI (đường nhắm, chế độ) | LOGIC xong M7 (UtilityBrain) | 11 |
| C7 | Luồng online 8 người | LOGIC xong M8 | 11–12 |
| C8 | Build Android APK | sau C5 | 12 |

"LOGIC xong Mx" = có ghi chú tương ứng ở đầu `HANDOFF.md`. Chưa có thì làm task C0 hoặc dùng dữ liệu giả cho phần hiển thị, đừng tự viết luật chơi.

## 3. Hợp đồng API Logic v2 (namespace `Game.Logic.Tft`)

Làn LOGIC sẽ làm đúng các tên dưới đây; thay đổi nào cũng ghi vào `HANDOFF.md`. View **không tự tính luật** (giá bán, gộp sao, tộc/hệ, sát thương…), chỉ đọc kết quả.

### Toạ độ
- `Cell(int Col, int Row)` – ô offset trên lưới lục giác **đỉnh nhọn (pointy-top), hàng lẻ lệch phải nửa ô (odd-r)**.
- `TftRules.BoardCols = 7`, `TftRules.HalfRows = 4`, `TftRules.CombatRows = 8`, `TftRules.BenchSize = 9`, `TftRules.ItemBenchSize = 10`, `TftRules.MaxItemsPerChampion = 3`.
- Sân của mỗi người: `Row` 0..3, **0 = hàng sau** (xa địch), 3 = hàng đầu.
- Trong giao tranh, phe A giữ nguyên `(c, r)`; phe B **quay 180°** sang `(6 − c, 7 − r)` = `cell.ForSide(1)` (đổi 2026-10-26: phép quay này là đối xứng tâm chính xác của lưới odd-r, còn lật dọc thì lệch nửa ô). View vẽ **mình ở dưới**: nếu mình là phe B thì gọi `ForSide(1)` lần nữa khi vẽ.

### Định nghĩa (bất biến)
- `ChampionDef`: `Id, Cost (1–5), TraitIds (string[2]: tộc, hệ), MaxHp, Attack, AbilityPower, AttackSpeed (đòn/giây ×100), Armor, MagicResist, Range (ô), ManaStart, ManaMax, AbilityId, Role (Tank | Ranged | Assassin | Support)`.
- `TraitDef`: `Id, Kind (Origin | Class), Thresholds (int[])`.
- `ItemDef`: `Id, IsComponent, RecipeA, RecipeB (id thành phần, rỗng nếu là thành phần), Attack, AbilityPower, AttackSpeedPct, Armor, MagicResist, ManaStart`.
- `CreepDef`: `Id, MaxHp, Attack, AttackSpeed, Armor, MagicResist, Range`.

### Trạng thái người chơi
- `ChampionInstance`: `Uid (int, duy nhất trong ván), Def, Star (1–3), Items (IReadOnlyList<ItemDef>)`.
- `TftPlayer`: `Id, Name, IsBot, Hp, Gold, Level, Xp, XpToNext, Board (IReadOnlyDictionary<Cell, ChampionInstance>), Bench (ChampionInstance[9], null = trống), ItemBench (ItemDef[10]), Shop (ChampionDef[5], null = đã mua), ShopLocked, Streak (dương = chuỗi thắng, âm = chuỗi thua), Placement (0 = còn sống)`, `BoardLimit` (= Level).
- `Location`: `Location.Bench(int index)` hoặc `Location.Board(Cell cell)`.

### Thao tác (mọi hàm trả `ShopResult`, không throw)
- `TftShop.Buy(int shopSlot)`, `Sell(Location from)`, `Reroll()`, `BuyXp()`, `ToggleLock()`, `Move(Location from, Location to)` (ô đích có tướng thì đổi chỗ), `Equip(int itemBenchIndex, Location target)`.
- `ShopResult`: `Ok`, `Error` (`None, NotEnoughGold, BenchFull, BoardFull, InvalidSlot, Empty, ItemSlotsFull, Locked, NotPrepPhase`), `StarUps` (danh sách `StarUp { Uid, NewStar, Location }` để View chơi hiệu ứng lên sao), `CombinedItem` (ItemDef hoặc null).
- `TraitStatus`: `Trait (TraitDef), Count, ActiveThreshold (0 = chưa kích hoạt)`; lấy bằng `TraitCounter.Count(TftPlayer)` – đã sắp: đang kích hoạt trước, rồi theo số lượng.

### Ván đấu
- `TftMatch` (**đã có từ M5**, `new TftMatch(TftMatchSettings, seed)`): `Players (IReadOnlyList<TftPlayer>)`, `Round`, `Stage` + `StageRound` (để hiện "2-3"), `Phase (TftPhase: Prep | Combat | Ended)`, `PrepEndsAtMs` (phiên online tự đặt; 0 = không giới hạn), `IsPveRound`, `LastReport`, `Winner`, `PlayerById(id)`.
- `TftMatch.ShopFor(playerId)` → `TftShop`. `EndPrep()` → `IReadOnlyList<CombatRecord>` (bot thao tác, tự điền sân, mô phỏng mọi trận, **chưa trừ máu**); `FinishRound()` → `TftRoundReport` áp sát thương, nhận đồ PvE, loại người, sang vòng mới (hoặc `Ended`).
- `CombatRecord`: `PlayerA, PlayerB (id, hoặc −1 nếu là quái/bóng), GhostOf (chủ bóng, −1), OpponentName, IsGhost, IsPve, SetupA, SetupB, Result (CombatResult), DamageToA, DamageToB, DamageToLoser`, `SideOf(playerId)` (0 = A, 1 = B, −1 = không đánh). Người chơi có thể là phe B.
- `TftRoundReport`: `Round, IsPve, Combats, Loot (TftLoot: PlayerId, Item hoặc null, Gold, Stashed), Eliminated`, `CombatOf(playerId)`.
- `TftMatchSettings`: `BotCount = 7`, `BotDifficulty (Easy | Normal | Hard)`, `BrainForPlayer`, `BrainForBots` (`BrainKind.Rule | Utility | Rl` – Utility/Rl tạm chạy RuleBrain tới M7).

### Nhật ký giao tranh (để phát lại)
- `CombatResult`: `Events (IReadOnlyList<CombatEvent>)`, `Winner (0 = A, 1 = B, −1 = hoà)`, `DurationMs`, `SurvivorsA`, `SurvivorsB`, `SurvivorStarsA`, `SurvivorStarsB`.
- `CombatEvent` (struct, trường public): `TimeMs, Type, Source (uid), Target (uid), From (Cell), To (Cell), Amount, Hp, DamageType (Physical | Magic | True), IsCrit, Status (StatusKind: Stun | Burn | Taunt | DamageReduction | AttackSpeed | CcImmune), DurationMs, AbilityId, Projectile (None | Arrow | Bolt | Fireball)`.
- `CombatEventType` (**đã có từ M4**): `Spawn` (Source, To, Amount = máu tối đa, Hp), `Move` (Source, From → To, DurationMs; 500 ms đi bộ, 200–300 ms khi nhảy), `Attack` (Source → Target, bắt đầu vung), `Projectile` (Source → Target, bay trong DurationMs), `Damage` (Source, Target, Amount, Hp còn lại, DamageType, IsCrit), `Heal` (Target, Amount, Hp), `Shield` (Target, Amount = tổng khiên hiện có, 0 = hết), `Mana` (Source, Amount = năng lượng mới), `Cast` (Source, Target, AbilityId = id tướng), `StatusOn` (Target, Status, DurationMs – tự hết theo thời gian, **không có `StatusOff`**), `Death` (Target), `End` (Amount = phe thắng).
- Uid quái: âm (−1, −2…). Toạ độ trong `CombatEvent` là toạ độ giao tranh (phe B đã quay 180°).
- Dựng trận để thử View trước khi có `TftMatch`: `CombatSimulator.Run(CombatSetup.FromBoard(a), CombatSetup.FromBoard(b), new RuleBrain(), new RuleBrain(), new SeededRandom(1))`.
- Tra tên/sprite từ `Id` qua database ở C1, không hardcode.

## 4. Task chi tiết

### C0 – Nền móng (làm ngay)
- [x] **C0.1 Import pixel.** Sửa `Scripts/Editor/ArtAutoImporter.cs`: file trong `Assets/_Game/Art/Pixel/**` → Sprite, Filter **Point**, Compression **None**, không mipmap, Pivot **Bottom Center** cho `champions/` và `creeps/`, Center cho phần còn lại; PPU **48** cho `champions/ creeps/ board/ fx/`, PPU 100 cho `ui/ traits/ items/` (dùng trong uGUI). Viền 9-slice: `ui_panel` 12/12/12/12, `ui_button` 8/8/8/8, `ui_card_frame` 8/8/8/8. Không đụng quy tắc cũ của `Art/Units`, `Art/UI`.
- [x] **C0.2 Scene.** Tạo `Scenes/Tft.unity`: màn ngang 1920×1080, camera orthographic + **Pixel Perfect Camera** (URP 2D: tham chiếu 960×540, PPU 48, Upscale Render Texture tắt, Crop Frame tắt). Nếu renderer hiện tại không phải 2D Renderer thì tạo `Assets/Settings/Tft2DRenderer.asset` riêng và gán cho camera của scene này; không đổi renderer của scene cũ. Canvas uGUI: Screen Space – Camera, Scale With Screen Size 1920×1080, match 0.5.
- [x] **C0.3 Lưới lục giác hiển thị.** `HexLayout` (View): `Vector3 CellToWorld(Cell c)`, `bool TryWorldToCell(Vector3 p, out Cell c)` cho bàn 7×8 đỉnh nhọn odd-r, ô rộng 48 px (1 unit), cao 56 px, khoảng cách hàng 0.875 unit, hàng lẻ lệch +0.5 unit; tâm bàn ở giữa màn hơi lệch trái (chừa cột phải cho danh sách người chơi). Nửa dưới (hàng 0–3) là của mình. Hàng chờ 9 ô nằm dưới bàn. Vẽ bằng SpriteRenderer `hex_tile.png` (nửa mình) và `hex_tile_dark.png` (nửa địch); chưa có ảnh thì vẽ lục giác màu phẳng tạm. `Cell` tạm định nghĩa trong View cho tới khi LOGIC M1 có `Game.Logic.Tft.Cell`, rồi đổi sang dùng bản Logic.
- [x] **C0.4 UI kit pixel.** Bổ sung vào `Ui.cs` (hoặc `Tft/PixelUi.cs`): panel, nút, khung thẻ dùng 9-slice từ `ui_panel/ui_button/ui_card_frame` (chưa có ảnh thì màu phẳng); icon 24×24 từ `Art/Pixel/ui/`. Màu khung thẻ theo giá: 1 `#8b9bb4` · 2 `#63c74d` · 3 `#0099db` · 4 `#b55088` · 5 `#feae34`. Chữ giữ font Nunito/Noto hiện có (có dấu tiếng Việt), không đổi sang font pixel.
- [x] **C0.5 Chuỗi Việt/Anh.** Thêm vào `Localization.cs`: `champ.<id>`, `trait.<id>`, `item.<id>`, `creep.<id>` theo bảng trong `GAME_DESIGN_TFT.md` (cột Tên VI/EN); nhãn giao diện mới: `tft.reroll` (Đổi tướng / Reroll), `tft.buy_xp` (Mua EXP / Buy XP), `tft.lock` (Khoá / Lock), `tft.level` (Cấp / Level), `tft.round` (Vòng / Round), `tft.bench` (Hàng chờ / Bench), `tft.sell` (Bán / Sell), `tft.traits` (Tộc/Hệ / Traits), `tft.items` (Trang bị / Items), `tft.placement` (Hạng / Place). Mô tả kỹ năng/hiệu ứng để sau khi LOGIC chốt số.
- Xong khi: mở `Tft.unity`, Play thấy bàn 7×8 + hàng chờ 9 ô sắc nét (pixel không nhoè) ở 1920×1080 và 2400×1080; bấm chuột vào ô thì log đúng `Cell`.

### C1 – Dữ liệu (sau LOGIC M1)
- [x] **Số liệu không nằm trong asset.** Nguồn duy nhất là `Game.Logic.Tft.TftCatalog.Default` (Logic, đã có từ M1) để client, server và BalanceSim luôn khớp. ScriptableObject chỉ giữ `id` + hình: `ChampionData` (`id`, `Sprite idle`, `Sprite attack`, `ChampionDef Def => TftCatalog.Default.FindChampion(id)`), `TraitData` (`id`, `Sprite icon`), `ItemData` (`id`, `Sprite icon`), `CreepData` (`id`, `idle`, `attack`). `TftDatabase` (một asset) chứa 4 danh sách + `ChampionSprite(id)`, `AttackSprite(id)`, `TraitIcon(id)`, `ItemIcon(id)`, `CreepSprite(id)`.
- [x] Menu `Game ▸ TFT ▸ Tạo asset từ Catalog`: sinh asset trong `Data/Tft/Champions|Traits|Items|Creeps/` cho mọi id trong `TftCatalog.Default` (30 / 12 / 20 / 3), bỏ qua asset đã có.
- [x] `ArtAutoImporter` tự gán sprite theo tên file: `champions/<id>.png` → `idle`, `<id>_atk.png` → `attack`; `traits/trait_<id>.png`; `items/item_<id>.png`; `creeps/<id>.png`.
- [x] Menu `Game ▸ TFT ▸ Kiểm tra dữ liệu`: báo id trùng, thiếu sprite, tộc/hệ không đủ 5 tướng.

### C2 – Màn chuẩn bị (sau LOGIC M2)
- [x] `ChampionView` (SpriteRenderer): sprite `idle`, sao 1–3 (icon_star dưới chân), viền màu theo giá khi đang chọn; tướng địch lật ngang (`flipX`).
- [x] Vẽ `TftPlayer.Board` và `Bench`; nhãn "5/6" số tướng trên sân / `BoardLimit` (đỏ khi vượt).
- [x] Thanh cửa hàng dưới màn: 5 thẻ (khung theo giá, sprite tướng, tên, giá, 2 icon tộc/hệ), ô trống khi đã mua; nút Đổi tướng (2 vàng), Mua EXP (4 vàng), Khoá; vàng, cấp, thanh EXP.
- [x] Kéo thả chuột + chạm (Input System): hàng chờ ↔ sân, sân ↔ sân, kéo lên thanh cửa hàng để bán (hiện giá bán do `ShopResult`/Logic trả). Ô hợp lệ sáng lên khi kéo. Mọi thao tác gọi `TftShop`, lỗi hiện thông báo ngắn theo `ShopResult.Error`.
- [x] `StarUps` → hiệu ứng lên sao (dùng `Feel`/`Fx` sẵn có: nảy + loé).
- [x] Chạm giữ (mobile) hoặc rê chuột (PC) lên tướng → `SelectionBubble` sẵn có hiện tên, chỉ số, kỹ năng.

### C3 – Tộc/hệ và trang bị (sau LOGIC M3)
- [x] Bảng tộc/hệ cột trái: icon, tên, `Count/mốc kế tiếp`, sáng khi kích hoạt, mờ khi chưa; lấy từ `TraitCounter.Count`.
- [x] Hàng trang bị (10 ô) cạnh hàng chờ; kéo trang bị lên tướng → `TftShop.Equip`; tướng hiện tối đa 3 icon trang bị nhỏ dưới chân; `CombinedItem` → hiệu ứng ghép đồ.
- [x] Bảng thông tin tộc/hệ và trang bị khi chạm giữ (mô tả từ Localization).

### C4 – Phát lại giao tranh (sau LOGIC M4)
- [x] `CombatPlayer`: chạy `CombatResult.Events` theo `TimeMs`, tốc độ ×1/×2, nút bỏ qua; không tự tính gì ngoài nội suy hiển thị.
- [x] Animation bằng code: đứng = nhún nhẹ (lệch pha); `Move` = trượt sang ô mới trong `DurationMs` + nảy nhỏ; `Attack` = lao 0.15 unit về phía mục tiêu, đổi sang sprite `attack` trong ~150 ms; `Damage` = nháy trắng 80 ms + rung; `Death` = mờ dần + rơi nhẹ.
- [x] Thanh máu (xanh mình / đỏ địch, khiên trắng nối đuôi) và thanh năng lượng (xanh dương) trên đầu tướng; số sát thương nổi: vật lý cam, phép tím, chuẩn trắng, chí mạng to hơn có dấu "!".
- [x] Đạn: `fx_arrow`, `fx_bolt` (tô màu theo tộc của tướng bắn), `fx_fireball`, bomb dùng `fx_bolt` tô đen; `Cast` = loé + `fx_slash`/`fx_heal` tuỳ `AbilityId` (bảng ánh xạ trong View); trạng thái: `fx_stun` trên đầu, `fx_burn` nhấp nháy, `fx_shield` vòng quanh.
- [x] Kết thúc: băng-rôn Thắng/Thua/Hoà + sát thương người thua.

### C5 – Ván 8 người chơi với máy (sau LOGIC M5)
- [x] Menu: Chơi với máy (chọn độ khó bot và **mức AI tướng**: Luật / Utility / RL), Tìm trận (C7), Cài đặt, Ngôn ngữ.
- [x] `LocalTftSession` chạy `TftMatch` ngay trên máy; HUD: vòng "2-3", đồng hồ pha, vòng PvE có nhãn riêng.
- [x] Danh sách 8 người cột phải: tên, máu (thanh + số), đánh dấu đối thủ vòng này; bấm vào tên để xem bàn người đó (chỉ xem).
- [x] Màn kết quả hạng 1–8 (dùng huy chương sẵn có), nút Chơi lại / Về menu.
- [x] Đặt `Tft.unity` làm scene đầu tiên trong Build Settings khi C5 chơi được (đây là thay đổi `ProjectSettings` duy nhất được phép, ghi vào HANDOFF).

### C6 – Lớp phủ debug AI (sau LOGIC M7)
- [x] Nút bật/tắt trong màn giao tranh: vẽ đường mảnh từ tướng tới mục tiêu hiện tại (màu theo phe), nhãn nhỏ chế độ của UtilityBrain (`Engage / Retreat / Support`) từ sự kiện `Decision` (LOGIC sẽ thêm, xem HANDOFF). Dùng cho video demo và ảnh báo cáo.

### C7 – Online 8 người (sau LOGIC M8)
- [ ] Chuyển `OnlineSessionAdapter` sang giao thức v2: phòng 8 người, phòng riêng bằng mã, kết nối lại, xem trận; phát lại nhật ký giao tranh server gửi (cùng `CombatPlayer`).

### C8 – Android APK
- [ ] Build Android (IL2CPP, ARM64, landscape cố định), vùng an toàn (`SafeArea` sẵn có), kéo thả bằng chạm mượt, 60 fps trên máy tầm trung; xuất `Builds/android/<tên>.apk`. Không làm phần Google Play.

## 5. Khi bị chặn
- Thiếu API Logic → làm phần hiển thị với dữ liệu giả **chỉ trong View** (vd `FakeCombatLog`), ghi vào HANDOFF cần API gì; không tự viết luật.
- Thiếu ảnh → dùng hình màu phẳng tạm, tên sprite giữ đúng như `ART_PROMPTS_PIXEL.md` để khi thả ảnh vào là tự thay.
- Không chắc thiết kế → theo `GAME_DESIGN_TFT.md`; vẫn không rõ thì ghi câu hỏi vào HANDOFF và làm task khác.
