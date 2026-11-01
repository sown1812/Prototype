# CODEX TASKS – làn VIEW + DATA, bản TFT pixel 2D (2026-10-25)

Codex đọc file này từ đầu đến cuối trước khi làm. Bản cũ `Docs/legacy-sap/CODEX_TASKS.md` (kiểu Super Auto Pets, T1–T11) đã xong, chỉ để tham khảo cách làm.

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
| **C9** | **Hoàn thiện giao diện TFT (rà soát 2026-10-26)** | **ngay – ưu tiên trước C7** | 11 |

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

### C9 – Hoàn thiện giao diện TFT (ưu tiên trước C7)
Rà soát code View ngày 2026-10-26 (`LocalTftSession`, `TftPrepController`, `CombatPlayer`, `ChampionView`, `CombatUnitView`, `TftBoardView`, `PixelUi`). Luồng ván đã chạy đủ, nhưng menu/HUD/kết quả còn là `OnGUI` toạ độ pixel cứng, có lỗi trạng thái giữa các pha, và **khi chưa có art thì không phân biệt được tướng/trang bị/tộc**. Người dùng chưa order ảnh, nên đợt này làm đẹp bằng **hình tạm vẽ bằng code**, giữ đúng tên sprite trong `ART_PROMPTS_PIXEL.md` để thả ảnh thật vào là tự thay.

**Nguyên tắc chung (áp cho mọi mục C9):**
- Không còn `OnGUI` trong `Scripts/View/Tft/` (kể cả nút x1/x2 của `CombatPlayer`). Mọi UI là uGUI dưới `TftSafeArea`, Canvas tham chiếu 1920×1080, match 0.5.
- Ô bấm/chạm ≥ 88×88 px tham chiếu (≈ 44 dp); chữ thân ≥ 20 px, số quan trọng (vàng, máu, đồng hồ) ≥ 28 px; chữ có viền/bóng để đọc trên nền sáng.
- Mọi chuỗi qua `Localization` (VI/EN), đổi ngôn ngữ cập nhật ngay không cần vào lại màn.
- **View không tính luật.** LOGIC đã thêm các truy vấn không đổi trạng thái (xem HANDOFF 2026-10-26 "API truy vấn cho UI"): `TftShop.CheckBuy/CheckSell/CheckReroll/CheckBuyXp/CheckMove/CheckEquip` (trả `ShopError`), `SellValue(Location)`, `PreviewCombine(item, champion)`, `WouldStarUp(slot)`. Số kinh tế dùng `TftEconomy.Interest(gold)`, `TftEconomy.StreakBonus(streak)`, tỉ lệ cửa hàng `TftRules.ShopOdds(level, cost)`, kho `match.Pool.Remaining(id)`.
- Sprite thật luôn ưu tiên; `null` mới dùng hình tạm. Gom mọi hình tạm vào **một** lớp `TftPlaceholderArt` (static, cache `Texture2D`/`Sprite`, huỷ khi thoát Play) – không rải `FallbackSprite()` ở từng class như hiện nay.
- Thứ tự làm: C9.0 → C9.1 → C9.2 → C9.3 → C9.4 → C9.6 (nghiệm thu); C9.5 nếu kịp. Mỗi mục một commit `VIEW: C9.x …`.

#### C9.0 – Lỗi cần sửa trước
- [x] **Tàn dư giao tranh đè lên màn chuẩn bị.** `LocalTftSession.FinishCombat` gọi `_combat.Skip()` rồi `EnterPrep()` mà không `Stop()` → đơn vị phát lại còn sống, băng-rôn THẮNG/THUA và các nút x1/x2/Bỏ qua (OnGUI của `CombatPlayer`, hiện khi `_result != null`) vẫn hiện suốt pha chuẩn bị. Vào Prep phải `CombatPlayer.Stop()` (sau khi băng-rôn hiện đủ, xem dưới).
- [x] **Đồng hồ 30 giây cứng khi chơi với máy** (`LocalTftSession.EnterPrep`) trái `GAME_DESIGN_TFT.md` mục 1 ("không giới hạn khi chơi với máy"). Mặc định không giới hạn; Cài đặt cho chọn 30 / 45 / Không giới hạn. Chỉ đặt `PrepEndsAtMs` khi có giới hạn.
- [x] **Kéo tướng không có hình kéo theo.** `TftPrepController.Update` chỉ tô ô; tướng đứng yên tới lúc thả. Cần "bóng" tướng bám ngón tay/chuột (nâng 0.3 unit, phóng 1.1, mờ 85%), thả không hợp lệ thì trượt về chỗ cũ (~0.12 s).
- [x] **Tô ô khi kéo luôn xanh mọi ô**, kể cả ô không thả được (`SetDropHighlights`). Dùng `CheckMove(from, to)`: xanh = thả được, vàng = sẽ đổi chỗ, đỏ = không được (vd `BoardFull`, hiện lý do ngắn cạnh con trỏ). Kéo trang bị dùng `CheckEquip`.
- [x] **Vùng bán là 15% đáy màn hình (cứng).** Khi đang kéo tướng, thanh cửa hàng đổi thành vùng bán: nền đỏ sẫm + "Bán · +X vàng" (`SellValue`), sáng lên khi con trỏ ở trên.
- [x] **Tạo lại toàn bộ `ChampionView` sau mỗi thao tác** (`TftPrepController.Refresh` → `Destroy` + tạo mới): nhấp nháy, mất animation chọn/thở. Giữ view theo `Uid`, chỉ cập nhật sao/đồ và trượt tới vị trí mới; tạo/huỷ khi tướng thật sự vào/ra.
- [x] **Băng-rôn kết quả chỉ ~1.2 giây** rồi tự sang vòng (`CompleteAfter`). Giữ băng-rôn ≥ 2 giây (bấm để bỏ qua), trong lúc đó thanh máu ở danh sách người chơi tụt dần tới số mới (máu chỉ trừ ở `FinishRound`, đọc `CombatRecord.DamageToA/B`).
- [x] **Bàn cờ + hàng chờ vẫn hiện sau menu và màn kết quả.** Ẩn `TftBoardView` ngoài Prep/Combat.
- [x] Toast lỗi không tự ẩn (`TftPrepController._toast`) → mờ dần sau 1.8 giây, lỗi mới thay lỗi cũ.
- [x] `TftBoardView.Update` ghi `Debug.Log` mỗi lần chạm → bỏ.
- [x] Chuỗi cứng: `"{n} gold"`, `" gold"` ở thẻ cửa hàng, `"Component"/"Combined"`, toàn bộ chuỗi tiếng Việt trong `OnGUI` của `LocalTftSession` và `CombatPlayer` ("THẮNG", "Bỏ qua", "Sẵn sàng", "8 NGƯỜI CHƠI"…) → `Localization`.
- [x] Chọn tướng: chuột rê 0.35 s đang dùng chung cho chạm. Trên chạm: chạm nhanh = chọn + bubble, chạm giữ 0.25 s rồi kê = kéo; không mở bubble khi đang kéo.

#### C9.1 – Bộ hình tạm đọc được (`TftPlaceholderArt`)
Mục tiêu: chưa có ảnh vẫn nhận ra **từng tướng, từng trang bị, từng tộc/hệ** trong 1 giây nhìn.
- [x] **Tướng** (dùng ở `ChampionView`, `CombatUnitView`, thẻ cửa hàng, màn kết quả): khối bo góc 48×48 px tham chiếu, **màu nền theo tộc** (6 màu cố định, ghi bảng trong code), **viền màu theo giá** (`PixelUi.CostColor`), **chữ viết tắt 2 ký tự** từ tên theo ngôn ngữ hiện tại (vd "HK" Hiệp Sĩ Khiên / "SK" Shield Knight; trùng thì lấy ký tự kế), **biểu tượng vai trò** nhỏ góc dưới (tank = khiên, ranged = mũi tên, assassin = dao, support = chữ thập; vẽ bằng pixel trong `Texture2D`). Hiện nay 8 tướng giá 1 là 8 khối xám giống hệt nhau.
- [x] **Quái**: hình tròn màu đất + chữ viết tắt (Chất Nhờn / Sói / Golem), to hơn theo loại (golem ×1.3).
- [x] **Trang bị**: 5 thành phần mỗi món một màu + ký hiệu pixel (kiếm, cung, gậy, bình, giáp); đồ ghép = ô chia đôi chéo theo màu 2 thành phần của công thức + viền vàng. Icon trên đầu tướng (`ChampionView.DrawItems`, hiện là ô xanh chung) và trong giao tranh dùng đúng icon này.
- [x] **Tộc/hệ**: lục giác 24×24, chữ viết tắt + màu tộc (hệ dùng màu xám-xanh); nền đồng/bạc/vàng theo mốc đang kích hoạt (sau này là `ui/ui_trait_badge`).
- [x] **Sao**: hình sao 5 cánh pixel (đang là ô vuông vàng), 3★ thêm ánh vàng.
- [x] **Bàn cờ**: giữ lục giác tạm nhưng nửa mình/nửa địch khác sắc độ rõ hơn, viền ô mảnh, ô hàng chờ có số thứ tự mờ; nền cảnh sau bàn (gradient + hoạ tiết lục giác mờ) thay cho nền trơn.
- [x] Mỗi hàm nhận sprite thật trước: `ChampionSprite(id, sprite)`, `ItemIcon(id, sprite)`, `TraitIcon(id, sprite)`… Có test: đủ 30 tướng / 20 đồ / 12 tộc tạo được hình tạm, chữ viết tắt không trùng trong cùng giá.

#### C9.2 – Thay `OnGUI` bằng uGUI
- [x] **Lưu và tiếp tục ván offline:** ghi seed + nhật ký thao tác tất định sau mỗi thao tác thành công/mốc vòng; menu chỉ hiện **Tiếp tục ván** khi có save hợp lệ; app đóng trong giao tranh khôi phục về pha chuẩn bị an toàn ngay trước trận đó; xoá save khi ván kết thúc.
- [x] **Menu** (`TftMenuScreen`): nền `board/menu_bg` (tạm: gradient + lục giác mờ, chừa 40% trái cho nút như ghi chú art), tiêu đề game; 2 nhóm nút bật kiểu segmented: *Độ khó bot* (Dễ/Thường/Khó + 1 dòng mô tả), *AI tướng* (Luật/Utility/RL + icon `ui/ai_rule|ai_utility|ai_rl` + 1 dòng mô tả: "L0 – luật cố định", "L1 – chấm điểm theo vai trò", "L2 – học tăng cường"); nút Chơi với máy lớn; Tìm trận mờ + nhãn "Sắp có"; Cài đặt; Ngôn ngữ. Lưu lựa chọn bằng PlayerPrefs.
- [x] **Cài đặt** (bảng nổi): âm lượng (slider, dùng hệ âm thanh sẵn có), tốc độ phát lại mặc định ×1/×2, đồng hồ chuẩn bị (30/45/∞), hiện lớp phủ AI mặc định.
- [x] **HUD trên cùng**: "Vòng 2-3" + nhãn PvE/PvP có icon (`ui/icon_pve|icon_pvp`), đồng hồ dạng thanh đếm ngược (đỏ + nhấp nháy 5 giây cuối, ẩn khi không giới hạn), nút **Sẵn sàng** lớn bên phải.
- [x] **Danh sách 8 người** (cột phải, chiều cao co theo màn): avatar (`avatars/avatar_*`, tạm: vòng tròn màu + chữ cái), tên, thanh máu + số, chuỗi thắng/thua (icon lửa/băng + số), viền vàng cho "bạn", dấu kiếm cho đối thủ vòng này, người bị loại mờ + hạng. Bấm → xem bàn người đó: băng "Đang xem: X · Về bàn mình", hiện cả hàng chờ của họ, ẩn cửa hàng, khoá thao tác.
- [x] Tên + avatar: 8 avatar nhóm K (`knight, elf, necro, dragon, beast, dwarf, witch, captain`) – người chơi mặc định `knight` (đổi được trong Cài đặt), 7 bot lấy 7 cái còn lại với tên cố định theo avatar (Hiệp Sĩ, Tiên Tộc, Tử Linh, Rồng, Thú, Người Lùn, Phù Thuỷ, Thuyền Trưởng – VI/EN); không dùng "Bot 2".
- [x] **Điều khiển giao tranh**: thanh nhỏ uGUI góc trên: ×1/×2, Bỏ qua, AI (bật/tắt lớp phủ, chỉ hiện khi đội mình dùng Utility). Tên + avatar đối thủ trên mép nửa bàn địch ("vs Rồng" / "vs Bóng của Rồng" khi `IsGhost`, "Quái vòng 1-2" khi PvE).
- [x] **Băng-rôn kết quả** (`ui/ui_banner`, tạm: dải 9-slice màu): THẮNG (xanh) / THUA (đỏ) / HOÀ (xám) + "−N máu" + tên đối thủ; trận PvE thêm dòng "Nhận:" với icon đồ/vàng từ `TftRoundReport.Loot` (đồ mất vì hàng đầy: gạch ngang + chú thích).
- [x] **Màn kết quả**: bục hạng 1–3 có avatar, danh sách 8 hạng (avatar, tên, máu cuối, đội cuối dạng hàng icon tướng nhỏ + sao), dòng "Bạn về hạng N" to; nút Chơi lại / Về menu.

#### C9.3 – Màn chuẩn bị
- [x] **Thanh kinh tế** (góc trái dưới, cạnh cửa hàng): icon vàng + số vàng (28 px), "+lãi" (`TftEconomy.Interest(gold)`, 5 chấm tô theo mốc 10/20/30/40/50), chuỗi hiện tại; cấp + **thanh EXP** (`Xp/XpToNext`) gắn liền nút Mua EXP; tỉ lệ ra tướng ở cấp hiện tại (5 số màu theo giá, `TftRules.ShopOdds`) cạnh nút Đổi tướng.
- [x] **Thẻ cửa hàng**: nền theo giá, hình tướng (C9.1), tên, giá có icon vàng, 2 icon tộc/hệ + tên ngắn; **thẻ sẽ gộp sao** (`WouldStarUp`) viền vàng sáng + nhãn "★"; thẻ mua không nổi (`CheckBuy` = `NotEnoughGold`) mờ 50%; ô đã mua để trống có viền mờ. Khoá cửa hàng: icon ổ khoá trên nút + viền thanh đổi màu.
- [x] **Nút** Đổi tướng / Mua EXP / Khoá mờ khi `Check*` khác `None`, giữ chỗ để hiện lý do khi bấm.
- [x] **Bảng tộc/hệ** (trái): icon, tên, số đang có và các mốc dạng "2 ▸ 4" (mốc đạt tô sáng), nền đồng/bạc/vàng theo mốc; chạm → bubble mô tả từng mốc (`trait.<id>.description`) **và** làm sáng các tướng thuộc tộc đó trên sân/hàng chờ.
- [x] **Hàng trang bị** (10 ô): icon C9.1; kéo → bóng icon theo con trỏ, tướng thả được sáng (`CheckEquip`), nếu `PreviewCombine` khác null hiện "→ [icon đồ ghép]" cạnh tướng; chạm → bubble (tên, chỉ số, hiệu ứng, công thức ghép).
- [x] **Bàn**: "5/6" ngay trên mép bàn (đỏ khi sân còn chỗ trống mà hàng chờ có tướng – nhắc người chơi; `AutoFillBoard` vẫn tự điền); tướng trên sân có sao + tối đa 3 icon đồ; chạm giữ → bubble đầy đủ (sao, máu/công/AP/tốc đánh/giáp/kháng phép/tầm, kỹ năng + mô tả `ability.<id>` nếu có, 2 tộc/hệ).
- [x] **Gộp sao**: hiệu ứng nảy + loé (đã có) + toast "Hiệp Sĩ Khiên ★★"; khi 2 bản bị gộp, chúng bay về con giữ lại (dùng `StarUp.Location` + vị trí cũ trước thao tác).

#### C9.4 – Giao tranh
- [x] Thanh máu có vạch mỗi 300 máu (giống TFT) để thấy tank/carry; khiên trắng nối đuôi; năng lượng xanh dương; đội mình viền xanh, địch viền đỏ; sao dưới chân và icon đồ trên đầu cả trong giao tranh (đọc từ `CombatSetup.Entries`).
- [x] Số sát thương: không chồng nhau (lệch x nhỏ theo `Uid` + thời gian), chí mạng to hơn + "!", gom các số nhỏ trong cùng 50 ms của một mục tiêu.
- [x] Kỹ năng: ánh xạ `AbilityId` → hiệu ứng theo bảng mục J `ART_PROMPTS_PIXEL.md` (một bảng `TftAbilityFx` trong View), tạm vẽ bằng màu/ hình đơn giản (vòng, sóng, tia) khi chưa có ảnh; tên kỹ năng hiện 0.6 s trên đầu tướng khi `Cast`.
- [x] Trạng thái: choáng (sao quay trên đầu), thiêu đốt (nhấp đỏ), khiêu khích (viền đỏ hướng về kẻ khiêu khích), miễn khống chế (viền trắng).
- [x] Kết thúc trận: đơn vị còn sống nhảy mừng, băng-rôn (C9.2), số máu bị trừ bay lên ô người thua trong danh sách.
- [x] Bảng **Chi tiết trận** (nút trên băng-rôn): sát thương gây ra / nhận / hồi theo từng tướng hai phe, cộng thẳng từ sự kiện `Damage`/`Heal` (chỉ cộng số, không luật) – cần cho video demo và báo cáo so sánh AI.

#### C9.5 – Phản hồi và âm thanh (nếu kịp)
- [x] Âm thanh mua / bán / đổi tướng / lên cấp / gộp sao / bắt đầu giao tranh / thắng / thua qua hệ âm thanh và `Feel` sẵn có; tắt được trong Cài đặt.
- [x] Hiệu ứng lên cấp (`fx/fx_levelup`, tạm: vòng sáng ở thanh EXP), nhận đồ PvE (`fx/fx_loot_orb` bay vào hàng trang bị).

#### C9.6 – Nghiệm thu
- [x] Bổ sung màn **Cẩm nang** (cách chơi, 30 tướng, 20 trang bị, 12 tộc/hệ lấy trực tiếp từ `TftCatalog`) và màn **Tạm dừng / lưu và rời**; menu, cài đặt, HUD, danh sách người chơi và kết quả dùng breakpoint desktop/compact để không tràn ở 1920×1080, 2400×1080 và 1280×720.
- [x] Test render **Explicit** `TftPreviewTests` (theo khuôn `VisualPreviewTests`): chụp vào `.utmp/tft-screens/` các trạng thái: menu; cài đặt; prep bàn trống vòng 1-1; prep giữa ván (6 tướng có đồ, hàng chờ đầy, bảng tộc/hệ nhiều dòng); đang kéo tướng (ô xanh/vàng/đỏ + vùng bán); đang kéo trang bị (xem trước đồ ghép); bubble tướng / tộc / đồ; xem bàn người khác; giao tranh giữa trận (có số sát thương, choáng, kỹ năng); băng-rôn thắng PvP, thua PvP, PvE có đồ; màn kết quả. Mỗi trạng thái ở **1920×1080, 2400×1080 (có SafeArea tai thỏ), 1280×720**, cả **VI và EN**. Dựng trạng thái bằng `TftMatch` + seed cố định, không bằng dữ liệu giả.
- [x] Test thường: các vùng chính (HUD, danh sách người chơi, bảng tộc/hệ, hàng trang bị, cửa hàng, bàn cờ) không chồng nhau và không tràn mép ở 3 kích thước (khuôn `SelectionBubbleTests`); không MonoBehaviour nào trong `Game.View.Tft` khai báo `OnGUI`; mọi key Localization mới có đủ VI + EN.
- [ ] Tự chơi hết 1 ván với máy (Dễ, AI Luật) và 1 ván (Khó, AI RL) bằng tay hoặc bằng test PlayMode: không lỗi/cảnh báo Console, không còn tàn dư giữa các pha.
- [x] Xem lại ảnh chụp (mẫu đại diện) trước khi báo xong; ghi HANDOFF: class mới, đường dẫn ảnh, những chỗ còn chờ art thật.

## 5. Khi bị chặn
- Thiếu API Logic → làm phần hiển thị với dữ liệu giả **chỉ trong View** (vd `FakeCombatLog`), ghi vào HANDOFF cần API gì; không tự viết luật.
- Thiếu ảnh → dùng hình màu phẳng tạm, tên sprite giữ đúng như `ART_PROMPTS_PIXEL.md` để khi thả ảnh vào là tự thay.
- Không chắc thiết kế → theo `GAME_DESIGN_TFT.md`; vẫn không rõ thì ghi câu hỏi vào HANDOFF và làm task khác.
