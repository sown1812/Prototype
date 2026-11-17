# HANDOFF

## 2026-11-13 — G2: adapter BalanceKit cho TFT (LOGIC, không ảnh hưởng VIEW)
- `dotnet BalanceSim.dll adapter tft describe|simulate --seed S --n N --out DIR [--overrides F] [--policy easy|normal|hard]`
  (`Tools/Balance/BalanceSim/Adapters/TftAdapter.cs`). Project: `Tools/Balance/projects/tft.toml`.
- Đo: `cd Tools/Balance/py && python -m balancekit measure --project ../projects/tft.toml --n 2000`.
- Không đổi file nào trong `Assets/`.

## 2026-11-13 — AB0 xong: bảng số theo catalog của trận (LOGIC → VIEW, BalanceSim)
- `TftCatalog` có thêm `AbilityNumbers`, `TraitNumbers`, `ItemNumbers` (bảng số của catalog đó). Engine giao tranh không còn đọc
  `*.Default`; `CombatSimulator.Run(a, b, brainA, brainB, random, recordEvents = true, TftCatalog catalog = null)` (null = mặc định).
  `TftMatch` và `TftBot` (dò đội hình) tự truyền `match.Catalog`.
- `CatalogOverrides.Apply(TftCatalog, string json)` → catalog mới, bản gốc không đổi. Đường dẫn: `ability|trait|item/<id>/<khoá>`
  (1 số hoặc mảng đủ bậc), `champion/<id>/<stat>`, `item_stat/<id>/<stat>`, `creep/<id>/<stat>`; JSON phẳng hoặc lồng. `Enumerate(catalog)`
  liệt kê mọi tham số + giá trị (dùng cho schema của adapter). Đường dẫn sai → `ArgumentException`.
- **VIEW:** `AbilityNumbers.Default`… vẫn còn và vẫn đúng với game thường. Mô tả kỹ năng/tộc-hệ/đồ trong trận nên đổi dần sang
  `match.Catalog.AbilityNumbers` (v.v.) để khớp khi chạy catalog ghi đè; không gấp.

## 2026-11-13 — Chốt lại phạm vi: BalanceKit dùng chung nhiều game, AI tướng đóng băng (mọi làn)
- Thay mục 2026-11-12 bên dưới. Lõi đồ án là **bộ công cụ tự cân bằng không gắn game nào** (BalanceKit, `AUTO_BALANCE.md`,
  `ROADMAP_TFT.md` M11 G0–G9); mỗi game nối vào qua adapter. Thử trên Pixel Beast Tactics + game Toy (Python). Không làm adapter SAP.
- **AI tướng L0/L1/L2 + RL: đóng băng**, không phải lõi. Không sửa `RlBrain`, `UtilityBrain`, model `combat-l2.json` nữa.
- **VIEW:** bỏ task màn "Balance report" trong Unity (thay bằng `report.html` của BalanceKit). Ghi chú AB0 ở mục dưới vẫn đúng
  (nay là G2): số kỹ năng/tộc-hệ/đồ sẽ đi theo `TftCatalog` của trận. Ưu tiên VIEW không đổi: Android + kênh thử kín trước 09/12.

## 2026-11-12 — Đổi trọng tâm đồ án: hệ thống tự cân bằng (mọi làn)
- Trọng tâm mới: **hệ thống tự cân bằng** – thiết kế ở `AUTO_BALANCE.md`, việc ở `ROADMAP_TFT.md` M11 (AB0–AB9). Game là môi trường
  thử nghiệm; AI tướng L0/L1/L2 và bot chỉ là người chơi giả – không mở rộng trừ khi task ghi rõ.
- **LOGIC sắp đổi (AB0):** `AbilityNumbers/TraitNumbers/ItemNumbers.Default` không còn đọc trực tiếp trong engine; số đi theo
  `TftCatalog` của trận. **VIEW:** mô tả kỹ năng/tộc-hệ/đồ nên đọc qua catalog đang dùng thay vì `*.Default` khi API mới có;
  sẽ ghi tên API chính xác ở đây khi AB0 xong. Bộ số mặc định không đổi nên UI hiện tại vẫn đúng.
- VIEW: ưu tiên còn lại là build Android + kênh thử kín Google Play trước 09/12 (M9). Màn "Balance report" chỉ làm nếu dư thời gian.

## 2026-11-03 — UI: sàn khớp lưới, thanh cửa hàng gộp kinh tế, trang chủ có cảnh (VIEW)
- **Sàn đấu trường lệch lưới là lỗi View, không phải art.** `TftScenery` đặt `arena_bg` ở x = 1.6 và cho bám `camera.y`;
  art vẽ với tâm ảnh = gốc thế giới nên nay đứng yên ở (0, 0). `Tft.unity` còn lưu `HexLayout.origin (-4.85, -2.2)`
  từ bố cục cũ, đã đổi về `(-3.25, -2.55)` = mặc định code = `HEX_ORIGIN` trong `Tools/Art/pixelgen/ui.py`. **Không cần sinh lại art.**
- **Thanh cửa hàng** (`TftPrepController.BuildUi`): bảng `Economy` nổi đã bỏ; nay là con của `ShopBar` (cột phải: vàng,
  lãi, tỉ lệ cửa hàng; `Lock` dưới). Cột trái: `Level` + thanh EXP + `Reroll` + `BuyXp`, giá là Text con `Cost`.
  Test `PrepRegionsStayInsideAndDoNotOverlap` đã đổi theo: kinh tế phải nằm TRONG thanh, không đè `Shop_4`/`Lock`.
- **Camera chuẩn bị/giao tranh** (`FitCameraToHud`): ngoài canh đáy hàng chờ trên thanh cửa hàng, nay đo mép dưới `TopHud`
  và lùi zoom nếu bàn 8 hàng + hàng chờ + 0.45 đơn vị đầu không vừa (1920×1080 lùi ~5%).
- **Trang chủ** dùng `board/menu_bg` (trước bỏ không) + 5 tướng đứng trên bệ vẽ sẵn; `TftScenery.BuildMenu` chỉ còn là đường lui
  khi thiếu ảnh. **Cài đặt** dựng lại theo dòng, hết tràn khung.
- `PixelUi.FramedPanel`: Body có `LayoutElement.ignoreLayout` — mọi khung có VerticalLayoutGroup trước đây lót nền sai.
- `SelectionBubble`: thêm `SetObstacles(...)` và Canvas `overrideSorting` (order 50) để nằm trên HUD dựng sau.
- Không dùng emoji trong UI: chuỗi thắng/thua ở danh sách người chơi nay là số có màu, đối thủ tô đỏ cả dòng.
- **Bẫy test** (chi tiết `UI_ROADMAP.md` mục 9): `Camera.main` trong test là camera 640×480 của scene test, không phải camera
  chụp; canvas TFT là Screen Space – Camera nên không được truyền camera `null` khi đổi toạ độ màn hình → HUD.

## 2026-11-03 — Chạy test Logic không cần Unity + gỡ tắc build (LOGIC)
- **`Tools/Balance/LogicTests/`** (mới): chạy toàn bộ EditMode test của làn LOGIC bằng `cd Tools/Balance/LogicTests && dotnet test`. **157/157 pass, 6 giây, không cần Unity.** Mọi file trong `Assets/_Game/Tests/` chỉ dùng NUnit + BCL + `Game.Logic.Tft` (đã soát: 0 tham chiếu `UnityEngine`), nên biên dịch lại cùng nguồn Logic là chạy headless được. Đây là **đường chạy thứ hai**, không thay Unity Test Runner; asmdef `Game.Logic.Tests` vẫn là nguồn chính. Thêm test mới không phải sửa csproj — glob tự nhận. Dùng cái này khi Editor đang mở giữ `Temp/UnityLockfile` (khỏi phải robocopy cả `Library`).
- **Build đã gãy, nay sửa:** cả 3 project nhắm `net10.0` trong khi máy chỉ có SDK 9.0.302 (runtime 10.0.5 thì có) → `NETSDK1045`, chặn mọi lối compile Logic ngoài Unity. Đã hạ `BalanceSim`, `GameServer`, `TestClient` xuống `net9.0` (build sạch, 0 lỗi — không có gì trong code cần .NET 10) và hạ `Server/Dockerfile` từ `sdk:10.0`/`aspnet:10.0` xuống `9.0`. **Lưu ý:** nếu chỉ hạ csproj mà giữ image 10.0 thì app net9.0 không khởi động được trong container (roll-forward mặc định không vượt major).
- **`.gitignore`:** thêm luật bỏ `bin/`/`obj/` dưới `Tools/` và `Server/` (trước đó không có luật nào, `git add -A` là commit nhầm build output), kèm ngoại lệ `!/Tools/**/*.csproj` và `!/Server/**/*.csproj` — 4 csproj viết tay trước đây phải `git add -f` mới vào được, dễ mất.

## 2026-11-03 — Bàn cờ khớp lưới + ô lục giác khít (ART/LOGIC → VIEW)
Làm theo `UI_ROADMAP.md` mục 8 thứ tự art #1 (`hex_tile`, `hex_tile_dark`, `hex_highlight`, nền sân). Chỉ sửa `Tools/Art/` và ghi đè 5 PNG trong `Art/Pixel/board/`; **không đụng `.meta`** nên GUID/PPU/pivot giữ nguyên, tham chiếu scene và `TftDatabase` không đứt. View không cần đổi code.

- **Sàn đá lệch hẳn khỏi lưới ô.** `BOARD_BOX` trong `pixelgen/ui.py` là **code chết** (khai báo, không ai dùng); sàn thật hardcode `206, 38, 600, 410` tính cho `HexLayout.origin` cũ `(-4.85, -2.2)` trên khung 960×540, trong khi origin hiện tại là `(-3.25, -2.55)`. Lưới thật nằm ở x 300–660, y 70–420 → sàn cũ lệch trái ~104 px, thừa 54 px ngang và 82 px dọc; ô tràn ra bãi cỏ. Nay mọi toạ độ sàn/gờ hàng chờ/ranh giới hàng 3-4 suy ra từ hằng `HEX_ORIGIN / CELL_W / CELL_H / ROW_SPACING / BOARD_COLS / COMBAT_ROWS / BENCH_SIZE` + `_board_px_box()` / `_bench_px_box()` / `_mid_row_px()`. **Đổi `HexLayout.origin` hay `RowSpacing` thì sửa các hằng đó rồi chạy `python Tools/Art/gen_pixel_art.py board`** (ghi chú cũ bảo chỉnh `BOARD_BOX` là sai).
- **Ô lục giác trông như vảy cá** (U3 "Ô lục giác + cảnh nền"): không phải thiếu art mà do `TILE_GAP = 3`. Lưới cần ô cao đúng 4/3 bước hàng (`ROW_SPACING` 0.875 đơn vị = 84 px ⇒ ô phải cao 112 px, lấp kín canvas); mỗi px thụt theo trục y phá độ khít gấp 4/3 nên lưới 7×8 hiện lỗ hình thoi. Đã dựng lưới thử ở gap 0/1/2/3 để chọn: **`TILE_GAP = 0`**, ô 96×112, bước cần 84 = bước thật 84. Tách ô bằng viền 1 px sáng trên-trái / đậm dưới-phải của chính ô, **không** bằng khoảng hở.
- Bỏ bóng đổ tràn ra ngoài ô và 2 vành đồng tâm trong lòng ô (chúng cộng lại thành chevron lồng nhau). Lòng ô phẳng, alpha 96 (mình) / 92 (địch) để sàn đá lộ qua. `hex_highlight` giờ là lòng sáng mờ + viền trắng 1 px (trước là viền trắng 2 px rỗng ruột, nhiều ô sáng cạnh nhau dính thành một đường trắng vắt ngang bàn — có thể là "đường trắng/đỏ dài" ghi ở U4).
- Props (cây, bụi, đá, thùng, cờ, lối mòn) đã dời khỏi sàn mới và neo theo `BOARD_BOX[2]` / `BENCH_BOX[3]`.

**Đính chính `UI_ROADMAP.md` mục 8** ("Lưu ý kỹ thuật (từ làn art)"): đã kiểm 196 `.meta` trong `Art/Pixel` — `filterMode: 0` (Point) và `textureType: 8` (Sprite) ở **cả 196 file**, `textureCompression: 0` (None) ở platform mặc định. 184 file có thêm khối `Standalone` với `textureCompression: 1` nhưng `overridden: 0` nên Unity bỏ qua. Vậy **sprite không hề ăn Bilinear và không bị nén** — `ArtAutoImporter` đã đặt đúng; không cần sửa, và cũng không phải vì lý do này mà ép `PixelUi.Scale = 2`.

## 2026-11-01 — Tái thiết kế bố cục chuẩn TFT Riot Games (Pixel 2D)
- **Căn giữa bàn cờ & ghế dự bị (HexLayout):** Đặt origin = (-3.25, -2.1, 0) giúp bàn cờ 7×8 và 9 ô ghế dự bị nằm chính giữa màn hình (trục X = 0), không còn bị lệch sang trái.
- **Thanh cửa hàng chuẩn TFT (TftPrepController):** Căn giữa đáy màn hình; chuyển nút Đổi tướng (Reroll 2 vàng) và Mua EXP (Buy XP 4 vàng) về cụm bên trái; 5 thẻ tướng ở trung tâm; nút Khoá (Lock) ở góc phải.
- **Huy hiệu Vàng & Lãi suất nhô lên giữa shop:** Loại bỏ bảng Economy màu cam to đùng đè lên bàn cờ; thay bằng huy hiệu Vàng + 5 chấm lãi suất nhô lên ở chính giữa mép trên thanh cửa hàng đúng chuẩn TFT.
- **Khay trang bị dời về bên trái ngoài sân đấu:** Đặt ở góc trái dưới bên cạnh hàng ghế dự bị (lưới 5×2 gọn gàng), hoàn toàn không che bàn cờ, không đè shop.
- **Bảng Tộc/Hệ gọn gàng ở cột trái:** Chiều rộng ~200px, nằm sát mép trái, loại bỏ khung viền vàng khổng lồ bao quanh sân đấu.
- **Top HUD & Danh sách người chơi tinh chỉnh:** Top HUD căn giữa trên cùng (Vòng đấu, đếm ngược, số tướng 5/6); danh sách người chơi thu gọn về cột phải thanh mảnh; nút Tạm dừng đặt nhỏ gọn ở góc trên bên trái.

## 2026-11-01 — Sửa lỗi căn chỉnh UI combat (VIEW)
- **`_opponent` text lệch trái 100px:** Đặt lại anchor từ `.5f→.44f` (trung tâm sân đấu sau khi trừ TraitPanel bên trái + PlayerList bên phải), bỏ offset X=-100 di sản từ phiên bản layout cũ. Cả `_banner` và `_details` cũng được sửa tương tự.
- **Nguyên nhân gốc:** Offset -100 được thêm hồi PlayerList chiếm 16% bên phải; sau khi PlayerList thu về 10.5% (`anchorMin.x=0.895`) sân đấu đã được căn giữa, offset này làm lệch sang trái.

## 2026-11-01 — Hoàn thiện UI & Khắc phục lỗi tương tác (VIEW)
- **Sửa NRE thoát ván (LocalTftSession):** Dừng _roundRoutine khi BackToMenu(), bổ sung kiểm tra _match == null trong AddHpPreview và coroutine CompleteAfter để triệt tiêu lỗi khi người chơi tạm dừng rồi rời ván về menu giữa lúc giao tranh.
- **Nút "Bỏ qua" giao tranh mượt mà:** Thêm thuộc tính CombatPlayer.IsFinished giúp CompleteAfter nhận biết ngay khi trận đã tua xong, chuyển pha chuẩn bị ngay lập tức mà không phải chờ hết DurationMs (30–40s).
- **Chuẩn hoá hiển thị Băng rôn & Thưởng PvE:** Băng rôn thắng hiển thị rõ "Gây N sát thương" (thay vì "-N HP" dễ gây hiểu nhầm), dòng phần thưởng PvE hiển thị tên tiếng Việt/Anh chuẩn hoá qua Localization thay vì id thô.
- **Tối ưu hiển thị responsive & Layout (C9.6):** Bục vinh quang (Podium) Top 1–3 dựng bằng avatar + bệ bậc thang thay cho emoji glyph thiếu trong font; đội hình cuối dùng danh sách icon tướng nhỏ + sao tránh tràn dòng; thanh điều khiển combat dồn về cột trái không che hàng hex trên cùng và số sát thương; bảng tộc/hệ co giãn bước dòng (pitch) theo chiều cao màn hình để không tràn ở tỉ lệ dài (2400×1080); Scenery loại bỏ lỗi ô vuông trắng khi sprite null.

## 2026-10-27 — Scenery component (VIEW/ART)
- `TftScenery` thay nền nguyên khối trong `TftBoardView`/`TftMenuScreen` bằng tile cỏ, sàn đá, viền và props độc lập; sàn neo `HexLayout`, cỏ phủ theo camera. Asset ở `Art/Pixel/Resources/TftScenery`, tải qua Resources để không phụ thuộc cập nhật database.
- `python Tools/Art/gen_scenery_components.py` xuất 12 sprite 128px; đã kiểm tra metadata/PPU và compile VIEW/Editor sạch. Hướng dẫn Hierarchy ở `SCENERY_COMPONENTS.md`; chưa duyệt Play Mode lượt này. Commit `b419fce`, `f80cfc3`.

## 2026-10-27 — Mật độ pixel HD ×2 (VIEW → LOGIC/ART)
- Yêu cầu người dùng: tăng số pixel và chi tiết thật của art. Chuẩn đề xuất: champions/creeps 48×48 → 96×96, traits/UI icons 24×24 → 48×48, items/avatars 32×32 → 64×64, arena/menu 960×540 → 1920×1080. Vẽ lại đường nét, vật liệu, giáp/vũ khí và nền ở mật độ mới, không chỉ resize nearest-neighbor.
- Đã xuất 184 PNG HD ×2 sau khi người dùng cho phép sửa bộ sinh `Tools/Art/`. `gen_pixel_art.py` mặc định `--density 2`, `--density 1` giữ bản gốc; `--out` hỗ trợ duyệt ở thư mục riêng. `pixelgen/detail.py` tinh chỉnh contour, mắt, đường ghép giáp, nếp áo và vật liệu. Mask chức năng đơn giản giữ hình dạng cũ.
- `TftPixelDensity` + metadata tự tăng PPU (world 48→96, UI 100→200) và nine-slice ×2, giữ kích thước hiển thị. Đã kiểm tra 184 ảnh đúng kích thước ×2, alpha giữ nguyên, kết quả lặp lại khớp byte; Editor compile sạch. Ảnh duyệt: `ArtRaw/hd-review/_preview.png`, bản gốc đối chiếu `ArtRaw/hd-baseline/` (không commit). Chưa kiểm thử trực quan trong Play Mode lượt này.

## 2026-10-27 — Phân vai mới: UI do VIEW (Codex) thiết kế, LOGIC (Claude) chỉ vẽ khung
- Người dùng chốt: bố cục/màu/code UI là của Codex. Claude chỉ làm ảnh khung (`Art/Pixel/ui/ui_*.png`) và art khác qua `Tools/Art/gen_pixel_art.py`, không sửa View vì lý do thẩm mỹ nữa.
- Phần code View/Data/Editor Claude đã sửa ở mục dưới (chưa commit: `Ui.cs` SetSkin, `TftArt.cs`, `TftDatabase.ui`, `ArtAutoImporter`, `TftBoardView`, `TftMatchHud`, `TftMenuScreen`, `TftPrepController`, `TftPlaceholderArt`, `LocalTftSession`) giao lại cho VIEW toàn quyền giữ/sửa/bỏ. Lưu ý các commit `ebea682`…`79bd69a` đã gọi `TftArt` và `Ui.SetSkin` – hai thứ này đang chỉ có trong working tree, cần commit cùng nếu giữ.
- Muốn khung khác (kích thước, viền, màu nền, số lớp viền, rivet…) thì ghi yêu cầu vào đây, Claude vẽ lại đúng tên file.

### Bàn cờ (2026-10-27, LOGIC/art)
- Lỗi bàn cờ to gấp đôi/chồng ô: ảnh đã ở mật độ 2x (ô 96×112, nền 1920×1080) nhưng 184 `.meta` trong working tree bị Unity import lại bằng importer cũ về PPU 1x. Đã sửa riêng dòng `spritePixelsToUnits`/`spriteBorder` cho khớp HEAD (ô/nền PPU 96, UI/icon 200). Nếu tái diễn: để Unity compile xong rồi Reimport thư mục `Art/Pixel`.
- Gốc lỗi tái diễn: `PlayModeRecompileGuard` (hoãn compile tới khi thoát Play) làm Unity **nhập ảnh** khi đang Play bằng `Game.Editor.dll` cũ (chưa có `TftPixelDensity`). Đã thêm `ArtAutoImporter.RepairPixelDensityAfterReload` ([InitializeOnLoadMethod]): sau mỗi lần nạp script, ngoài Play mode, `SaveAndReimport` mọi ảnh `Art/Pixel` có PPU lệch mật độ.
- **Nền lệch lưới ô:** camera giờ được `TftPrepController` dời để bàn cờ nằm trên thanh shop, còn nền cũ chạy theo camera → lệch đúng bằng độ dời. Đã đổi `TftBoardView`: `arena_bg` neo ở gốc thế giới (0,0), scale 1, `_followCamera = false`. Ảnh nền giờ 1200×720 (mật độ 1, PPU 48 = 25×15 đơn vị), chừa 120/90 px mỗi phía quanh khung 960×540 nên camera dời tới ±2.5/±1.875 đơn vị vẫn phủ kín. `TftPixelDensity` cập nhật kích thước gốc `arena_bg` = 1200×720. Bước tự sửa sau compile giờ kiểm tra cả viền 9-slice (`EnsureNineSlice`).
- **Cảnh báo đỏ Pixel Perfect Camera** (màn < 960×540 hoặc cạnh lẻ, hiện cả edit mode và development build): `Tft.unity` tắt component PixelPerfectCamera (`m_Enabled: 0`, `TftSceneBuilder` cũng tắt). `View/Tft/TftCameraFit.cs` (tự gắn vào Main Camera khi scene có `TftPrepController`) đặt `orthographicSize = max(5.625, 10/aspect)` mỗi Update → luôn thấy trọn vùng 20×11.25 đơn vị; 1080p vẫn 1:1 với art 2x. `FitCameraToHud` (LateUpdate) vẫn dời trục dọc như cũ. Màn 4:3 lộ thêm trên/dưới gần sát mép `arena_bg`.
- Ô tách rời (`TILE_GAP = 3` px art mỗi phía trong `pixelgen/ui.py`): lục giác thu vào trong khung 48×56, có viền + bóng 2 px; `hex_highlight` thu cùng cỡ; `bench_slot` thu vào 4 px.
- Vẽ lại kiểu auto-battler: `hex_tile`/`hex_tile_dark`/`bench_slot` giờ **bán trong suốt** (lòng alpha ~55–60, viền sáng mảnh) để sàn trong `arena_bg` lộ ra; `arena_bg` có sàn liền khối nửa ấm/nửa lạnh, vạch vàng hàng 3/4, viền đá + nẹp vàng, gờ gỗ cho hàng chờ. View không cần đổi gì; nếu có tô màu ô (highlight kéo thả) thì nhân vào sprite bán trong suốt này.

### Hợp đồng khung hiện có (PPU 100, 1 px art = 2 px canvas)
| File | Kích thước | Viền 9-slice L/B/R/T | Ghi chú |
|---|---|---|---|
| `ui_panel` | 48×48 | 12 | nền navy + viền vàng/gỗ, rivet bạc |
| `ui_frame` | 48×48 | 12 | như panel nhưng rỗng ruột, đặt chồng lên nền khác |
| `ui_button` | 48×24 | 8 | gỗ + viền vàng, không nên tô màu |
| `ui_button_plain` | 24×16 | 6/5/6/5 | xám trung tính, tô bằng `Image.color` |
| `ui_surface` | 16×16 | 4 | trắng vát góc, tô màu được (thanh, hàng, nền nhỏ) |
| `ui_card_frame` | 48×64 | 8 | viền kim loại xám rỗng ruột, tô theo giá |
| `ui_item_slot` | 32×32 | 6 | ô lõm viền đồng |
| `ui_trait_badge` | 32×32 | – | lục giác xám, tô đồng/bạc/vàng |
| `ui_banner` | 96×32 | 16/8/16/8 | ruy băng trắng, tô màu |
| `ui_bar` | 12×8 | 3 | rãnh thanh máu/EXP |

## 2026-10-27 — Bộ pixel art sinh bằng code + skin pixel cho toàn bộ UI TFT (theo yêu cầu trực tiếp, chạm làn VIEW/DATA/EDITOR)
- `python Tools/Art/gen_pixel_art.py [nhóm…]` sinh 182 ảnh đúng tên/kích thước `ART_PROMPTS_PIXEL.md` vào `Art/Pixel/{champions,creeps,traits,items,ui,board,fx,avatars}` (chưa có nhóm L store, M abilities). Ảnh vẽ tay/ChatGPT qua `pixelize.py` ghi đè cùng tên là thay được.
- Ảnh mới cho skin: `ui_surface` (16×16, viền 4), `ui_button_plain` (24×16, viền 6/5), `ui_frame` (khung panel rỗng ruột, viền 12), `ui_bar`; đều xám trung tính để tô bằng `Image.color`.
- `TftDatabase.ui` (List<Sprite>) + `Ui(name)`: importer tự thêm mọi sprite trong `Pixel/ui|board|fx|avatars`; thêm viền 9-slice cho các khung mới; `avatars/` PPU 100.
- View: `TftArt` (tra database, tự tìm trên `TftPrepController.Database`); `Ui.SetSkin/ClearSkin` – khi bật, `Ui.Surface/Button/ParchmentPanel` dùng sprite pixel 9-slice (1 px art = 2 px canvas); `PixelUi.ApplySkin()` gọi ở Awake của `TftPrepController` và `LocalTftSession` (huỷ ở OnDestroy). `PixelUi.Panel/Button/CardFrame` tự lấy `ui_panel/ui_button/ui_card_frame`, thêm `PixelUi.Slot`, icon trong nút.
- Lần nhập đầu chạy importer cũ nên đã sửa tay: viền 9-slice trong `.meta` của `ui_surface/ui_button_plain/ui_frame/ui_item_slot/ui_banner/ui_bar`, `avatars/*.meta` PPU 100, và điền sẵn 86 sprite vào `TftDatabase.ui`.
- `arena_bg` vẽ khớp bàn cờ (camera gốc, origin -4.85/-2.2): sàn đá nâng x 196–610, y 30–462 px, vạch vàng giữa hàng 3/4, đuốc 4 góc; khoảng giữa bàn và danh sách người chơi có cây/cờ/thùng. Đổi `HexLayout.origin` thì chỉnh `BOARD_BOX` trong `Tools/Art/pixelgen/ui.py` rồi chạy lại `gen_pixel_art.py board`.
- **Lưu ý cho VIEW (ebea682):** `PixelUi.StyleButton` tô `NavyRaised` lên `ui_button` (gỗ nâu) → nút gần như đen. Nếu muốn nút navy thì để `PixelUi.Button` dùng `ui_button_plain` (xám trung tính, sinh ra để tô màu), giữ `ui_button` cho nút gỗ không tô.
- Nền: `arena_bg` cho backdrop bàn cờ (phủ theo camera), `menu_bg` cho menu; ô bàn lấy `hex_tile*`/`bench_slot` khi field serialize trống. Danh sách người chơi hiện `avatar_<AvatarId>`. `TftPlaceholderArt.Champion/Creep/Item/Trait` trả ảnh thật trước nếu có.

## 2026-10-27 — Tướng đứng sai chỗ / đè lên HUD (theo yêu cầu trực tiếp, chạm làn VIEW)
- Nguyên nhân: hàng ghế dự bị (world) nằm đúng chỗ khay trang bị + mép trên shop (canvas). Canvas Screen Space-Camera order 0 che ô ghế, còn sprite tướng order 9–13 lại vẽ đè canvas → tướng "lơ lửng" trên UI, đè cả bảng Tạm dừng. Pixel Perfect Camera đổi zoom theo độ phân giải nên không thể sửa bằng một origin cố định.
- `TftPrepController.LateUpdate → FitCameraToHud()`: dời camera theo trục Y để đáy hàng ghế nằm ngay trên mép thanh shop (tính trên toạ độ canvas gốc, mọi zoom/tỉ lệ). Nền `arena_bg` đi theo camera (`TftBoardView.LateUpdate`). Hàng địch trên cùng có thể bị TopHud che mép ~30 px ở 16:9.
- Khay trang bị: lưới dọc 2×5 bên phải hàng ghế (`Place(0.5,0,(392,240),(126,308))`); bubble/loot orb tính theo vị trí thật của ô. Toast dời lên y=336.
- `TftPauseScreen`: canvas con `overrideSorting`, order 100 + GraphicRaycaster để nằm trên sprite.
- `ChampionView.MoveTo/PlayStarUp`: không StartCoroutine khi object inactive (lỗi "Coroutine couldn't be started … Champion_N is inactive").

## 2026-10-27 — Sửa NRE `TftPrepController.Update` (theo yêu cầu trực tiếp, chạm làn VIEW)
- Nguyên nhân: recompile script giữa lúc Play → domain reload xoá `_player`/`TftMatch` (C# thuần, không serialize), `Awake` không chạy lại → NRE mỗi frame ở dòng 84.
- `Editor/PlayModeRecompileGuard.cs` (mới): đặt EditorPrefs `ScriptCompilationDuringPlay` = Recompile After Finished Playing (chỉ khi đang để mặc định "Recompile And Continue Playing").
- `TftPrepController.Update` thêm guard `_player == null` để không spam lỗi.

## 2026-10-26 — L2 v7 (LOGIC → VIEW)
- `Assets/_Game/Data/Tft/combat-l2.json` đã được cập nhật từ `Tools/Balance/models/combat-l2.json` lên **L2 v7**, SHA-256 hai file trùng `aeb1ab87…cf6e0f4`; `.meta`/GUID `2e1d5e4b986a4b239e97f8f72e96e1da` và tham chiếu scene được giữ nguyên.
- Lỗi rà soát mục 1 đã sửa: save format v2 ghi `TftRules.RulesVersion` và SHA-256 nội dung policy khi dùng RL. `TryLoad` thử cả file chính/bản sao, rồi xoá save nếu version/luật/model không tương thích; save Rule/Utility không phụ thuộc hash model.
- Số cân bằng đã đổi lượt 2 (`TftRules.RulesVersion = "2026-10-26.2"`).

## 2026-10-26 — Rà soát code C9.0–C9.5 + lưu ván (LOGIC → VIEW, đề xuất sửa)
Phần dùng Logic đúng làn (mọi tô màu/làm mờ qua `Check*`, `SellValue`, `TftEconomy`, `ShopOdds`, `TraitCounter`). Các chỗ cần sửa:
1. **[nặng] Save cũ phát lại sai sau khi đổi luật.** `TftOfflineSaveData.version = 1` cố định; khi số cân bằng / bot / engine / model RL đổi, thao tác cũ vẫn `Ok` (vd mua ô 2) nhưng ra tướng khác → ván khôi phục khác ván đã chơi mà không báo. Đề xuất: lưu thêm `rules = TftRules.RulesVersion` (mới, LOGIC sẽ tăng mỗi lần đổi thứ ảnh hưởng tất định) và `model = <băm nội dung rlPolicyJson>` khi brain là Rl; khác thì xoá save (như save hỏng).
2. **[vừa] "Bỏ qua" giao tranh vẫn chờ hết trận.** `CombatPlayer.Skip()` tua xong + hiện băng-rôn, nhưng `LocalTftSession.CompleteAfter` vẫn đếm đủ `DurationMs` (tới 40 giây) mới sang bước máu/kết thúc. Đề xuất: `CombatPlayer` có `IsFinished` (hoặc event `Finished`) và vòng chờ dừng khi xong.
3. **[vừa] Đứng hình khi bị loại.** `FinishCombat` chạy `while (Phase != Ended) { EndPrep(); FinishRound(); }` trong một frame; ở mức Khó (bot soi bàn ~7 ms/bot/vòng trên PC) phần còn lại của ván mất ~1–2 giây PC, vài giây điện thoại. Đề xuất: coroutine mỗi frame một vòng (hiện "Đang tính kết quả…"), hoặc hiện hạng của mình ngay (đã cố định khi bị loại) rồi điền bảng 8 người khi xong.
4. **[nhỏ]** Băng-rôn thắng hiện "−N HP" (đó là máu đối thủ mất) – nên ghi "Gây N sát thương" khi thắng. Dòng "Nhận:" PvE ghép `Item.Id` thô và chữ "gold" chưa qua `Localization`.
5. **[ghi chú]** Giữa ván không có đường về menu (nút Menu chỉ ở màn kết quả) – nếu thêm, nhớ dừng `_roundRoutine` trước khi đặt `_match = null` (coroutine đang gọi `_match.PlayerById`).

## 2026-10-26 — C9.5 âm thanh và phản hồi (VIEW)
- TFT đã nối `Feel` cho mua/bán/reroll/khóa/mua EXP/lên cấp/gộp sao/trang bị, Ready, nhạc Prep–Battle, đòn đánh/projectile và thắng/thua; dùng chung volume setting hiện có.
- Lên cấp/gộp sao dùng shockwave + stars; loot PvE được biểu diễn bằng orb bay từ giữa bàn về hàng trang bị rồi phát hiệu ứng nhận đồ.

## 2026-10-26 — C9.4 giao tranh (VIEW)
- `CombatUnitView`: HP chia vạch/300, khiên trắng nối đuôi HP, mana xanh, viền phe, sao + tối đa 3 icon đồ; stun/burn/taunt/CC immune có tín hiệu riêng.
- `CombatPlayer`: damage cùng mục tiêu trong 50 ms được gom, crit lớn + `!`, vị trí số lệch theo UID; `TftAbilityFx` ánh xạ nhóm ability sang màu/quy mô và hiện tên kỹ năng 0.6 s.
- Kết trận: đơn vị sống nhảy mừng; số máu trừ bay trên hàng người chơi; nút Chi tiết mở bảng damage gây ra/nhận/hồi theo UID từ event log.

## 2026-10-26 — Số kỹ năng / tộc-hệ / trang bị cho mô tả UI (LOGIC → VIEW)
- File mới `Logic/Tft/EffectNumbers.cs`: `AbilityNumbers.Default`, `TraitNumbers.Default`, `ItemNumbers.Default` – **nguồn số duy nhất**, engine giao tranh đọc từ đây (đã kiểm: kết quả mô phỏng cùng seed giống hệt trước khi tách). View dùng để viết mô tả có số kiểu TFT thay vì chép số.
- `For(id)` → danh sách `EffectValue { Key, Kind, Values }` theo thứ tự khai báo; `Find(id, key)`; `At(level)`: kỹ năng level = sao 1..3, tộc/hệ level = bậc 1 (mốc 2) / 2 (mốc 4), trang bị 1 bậc. `TraitNumbers.Tier(id, key, tier)` trả 0 khi bậc 0.
- `Kind`: `Magic` (nhân AP/100 – dùng `Effective(star, champion.AbilityPower, champion.Attack)` để ra số thật), `AttackPct` (% Công → `Effective` ra sát thương), `DurationMs`, `Percent`, `Flat`.
- Gợi ý mẫu mô tả: khoá Localization `ability.<id>.desc` với chỗ trống theo `Key`, vd court_mage: "Cầu phép nổ gây {damage} sát thương phép lên mục tiêu và các ô trong bán kính {radius}". Hiện số cả 3 sao "210/315/500" và tô đậm sao hiện tại (như TFT). Khoá tộc/hệ: hậu tố `_self` = tướng thuộc tộc/hệ, `_team` = cả đội, `_enemy` = đội địch – vd bảng tộc/hệ "(2) +25 giáp · (4) +45 giáp, cả đội +10".
- Danh sách khoá đầy đủ đọc thẳng trong file (30 kỹ năng, 12 tộc/hệ, 14 trang bị ghép); test `EffectNumbers_CoverCatalog_AndScaleWithStatsForUi` bảo đảm đủ cho cả danh mục.

## 2026-10-26 — C9.3 màn chuẩn bị (VIEW)
- `TftPrepController` có bảng kinh tế sát shop: vàng/lãi 5 mốc, cấp + EXP bar và tỉ lệ ra tướng theo giá; nút reroll/EXP mờ theo `Check*`, khóa đổi màu thanh shop.
- Thẻ shop hiện tộc/hệ, mờ khi thiếu vàng và đánh dấu ★ nếu `WouldStarUp`; bảng tộc/hệ hiện toàn bộ mốc + nền đồng/bạc/vàng, bấm để highlight tướng cùng trait.
- Kéo đồ có ghost theo con trỏ, highlight đích và hiện preview đồ ghép; bubble đồ có công thức, bubble tướng có đủ chỉ số/kỹ năng.
- Gộp sao có các bản bị tiêu thụ bay về bản giữ lại, nảy sáng và toast tên + số sao. Placeholder vẫn được ưu tiên sau sprite thật.

## 2026-10-26 — 3 mức khó bot tách rõ (LOGIC → VIEW)
- Đo bằng một ghế bot Thường giữa 7 bot mức D, tỉ lệ vào top-4: Dễ 75,7% · Thường 50% · Khó 30,7% (trước: 89,6% / 50% / 43,3% – Khó gần như bằng Thường). Không đổi API.
- **Khó soi bàn đối thủ**: trước mỗi trận thử 5–6 phương án đội hình bằng mô phỏng với đội của 3 đối thủ mạnh nhất (~7 ms mỗi bot mỗi vòng trên PC) → `TftMatch.EndPrep` chậm thêm khoảng 0,05 giây (PC) / ~0,2 giây (điện thoại tầm trung) ở mức Khó. Nếu thấy giật, gọi `EndPrep` sau một frame hiện "Đang xếp trận…". Tất định theo seed nên lưu ván vẫn phát lại đúng (save cũ ở mức Dễ/Khó coi như khác phiên bản).
- Gợi ý mô tả trong menu: Dễ "Bot hay mắc lỗi", Thường "Bot theo tộc/hệ, giữ lãi", Khó "Bot soi bàn và xếp đội theo đối thủ".

## 2026-10-26 — L2 mới (LOGIC → VIEW)
- `Tools/Balance/models/combat-l2.json` đã thay bằng **L2 v5** (cùng định dạng, cùng `RlPolicy.FromJson`, MLP 218 → 128 → 128 → 20): thắng L1 59%, Elo 1092 (bản cũ 1051). **Cần chép đè** vào `Assets/_Game/Data/Tft/combat-l2.json` (giữ `.meta`/GUID) – nút "RL" ở menu và server (`--tft-brain rl`) đều đọc file đó. Không đổi code.
- Bản cũ giữ ở `Tools/Balance/models/combat-l2-v2.json`. Ván offline đã lưu bằng chế độ RL sẽ phát lại khác đi sau khi đổi model – nên coi như đổi phiên bản save.

## 2026-10-26 — Lưu/tiếp tục ván offline (VIEW)
- `TftOfflineSave` ghi `tft-offline-save.json` (+ `.bak`) trong `Application.persistentDataPath`: seed, cấu hình và nhật ký các thao tác thành công; không chụp dữ liệu luật ở View.
- `LocalTftSession` dựng lại `TftMatch` từ cùng seed rồi phát lại nhật ký. Save ở combat cố ý khôi phục về Prep ngay trước combat; save bị hỏng/từ phiên bản khác bị xoá an toàn.
- `TftPrepController.CommandSucceeded` phát lệnh buy/reroll/xp/lock/sell/move/equip; mốc `round` chỉ ghi sau `FinishRound`. Save tự xoá khi trận kết thúc.

## 2026-10-26 — C9.2 uGUI shell (VIEW)
- Thêm `TftMenuScreen`: menu responsive + settings overlay, lưu difficulty/AI/timer/speed/overlay bằng PlayerPrefs.
- Thêm `TftMatchHud`: HUD vòng/timer, danh sách 8 avatar cố định, spectate read-only, standings và màn kết quả.
- `CombatPlayer` dùng uGUI cho tốc độ/bỏ qua/AI, đối thủ và banner kết quả/PvE loot; không còn `OnGUI` trong `Game.View.Tft`.
- Placeholder vẫn dùng màu/chữ; art thật có thể thay ở C9.6 theo id `avatars/avatar_*`, `ui/ai_*`, `ui/icon_pve|pvp`, `ui/ui_banner`.

## 2026-10-26 — Ưu tiên offline; avatar/tên bot; cân bằng lượt 1 (LOGIC → VIEW)
- **Ưu tiên mới: làm xong bản offline trước** (C9 rồi nghiệm thu). C7 online tạm dừng – mục M8 bên dưới chỉ để tham khảo khi quay lại.
- Avatar (cho C9.2 danh sách 8 người): `TftRules.Avatars` = `knight, elf, necro, dragon, beast, dwarf, witch, captain`; mỗi `TftPlayer` có `AvatarId` (khác nhau trong ván) → ảnh `avatars/avatar_<id>`. `TftMatchSettings.PlayerName` / `PlayerAvatar` (mặc định "Player" / "knight") cho người chơi id 0 – lấy từ Cài đặt. Bot nhận 7 avatar còn lại, `Name` = tên tiếng Anh (`TftRules.AvatarName`: Knight, Elf, Necromancer…); View nên hiện tên dịch theo khoá riêng từ `AvatarId` thay vì `Name`.
- Cân bằng: đổi số tộc/hệ (bảng mục 4 `GAME_DESIGN_TFT.md` đã cập nhật) và kỹ năng 9 tướng (Rồng Con, Tinh Linh, Người Sói, Pháp Sư Cung Đình, Pháp Sư Thú mạnh lên; Ma Cà Rồng, Hiệp Sĩ Tử Thần, Vua Sư Tử yếu đi). Mô tả trong `Localization` không ghi số nên không cần sửa.

## 2026-10-26 — M8 giao thức online v2 + server TFT (LOGIC → VIEW, cho C7)
- Endpoint mới **`/tft`** (bản SAP ở `/ws` giữ nguyên). Giao thức trong `Assets/_Game/Scripts/Net/TftProtocol.cs`: phong bì `TftMessage` (JsonUtility được – chỉ field public, mảng, không dictionary), tên tin ở `TftMsgType`, chuyển đổi ở `TftNet`. Cách chạy/kiểm tra: `Server/README.md` mục TFT.
- **Vị trí** là một số nguyên: `TftNet.EncodeLoc(Location)` / `TryDecodeLoc` (0..8 = hàng chờ, 100 + hàng × 10 + cột = sân). Tạo tin nhanh: `TftMessage.Move(from, to)`, `.Sell(from)`, `.Equip(itemSlot, target)`, `TftMessage.Action(TftMsgType.Buy, slot)`, `TftMessage.Of(TftMsgType.Reroll | BuyXp | Lock | Ready | CombatDone)`.
- Luồng client: nhận `welcome` (lưu `token`, so `catalogHash` với `TftNet.CatalogHash()`) → gửi `hello` (name, token cũ nếu có, profile) → `quick_match` / `create_room` / `join_room{roomCode}` → `lobby` (8 ghế, `startsIn`, chủ phòng riêng gửi `start_room`) → `state` mỗi khi đổi pha và **trả lời mỗi thao tác** (`lastAction` + `lastResult` = tên `ShopError`, `"None"` = được; `starUps`, `combinedItem`, `goldGained` để chơi hiệu ứng) → `combat` sau khi hết Prep → gửi `combat_done` khi phát xong (server chờ tối đa thời lượng trận + 5 giây) → `state` vòng mới … → `game_over` (`placement`, `standings`, rating trước/sau, `tier`).
- **Dùng lại màn offline:** `TftNet.ToPlayer(state, name)` dựng `TftPlayer` (sân, hàng chờ, hàng đồ, cửa hàng, vàng/cấp/EXP/máu) để `TftPrepController` vẽ y như offline; `TftNet.ToPlayer(playerDto)` cho bàn người khác (`state.players[].champions` công khai như TFT). Thao tác thì **gửi lên server**, không gọi `TftShop` (chỉ có thể dựng `TftShop` tạm trên bản sao để tô màu `Check*`, kết quả thật vẫn là `lastResult`).
- **Phát lại trận:** `CombatPlayer.Play(TftNet.ToResult(c), TftNet.ToSetup(c.setupA), TftNet.ToSetup(c.setupB), c.selfSide == 0, c.DamageToLoser())` – cùng hàm như trận offline. `c.loot` = đồ PvE sẽ nhận (thả orb), `opponentName`, `isPve`, `isGhost`. Đã bị loại: `spectating = true` + `subjectName` (đổi người xem bằng `spectate{targetId}`).
- `state.timeLeftMs` = thời gian còn lại của pha (server đếm, 30 giây Prep); `state.ready` / `players[].ready` / `players[].connected` cho dải 8 người. Máu chỉ đổi ở `state` vòng sau (giống offline: sau khi phát lại).
- Logic thêm `ChampionInstance.Restore(uid, def, star, items)` (dựng tướng từ bản chụp mạng). `MatchHistoryDto.champions` (v1) cho lịch sử ván TFT ở hồ sơ.
- Brain của mọi người trong phòng online là một (`--tft-brain`, mặc định Utility nên lớp phủ C6 có `Decision`; `rl` thì không có).

## 2026-10-26 — C9.1 bộ hình tạm TFT (VIEW)
- `TftPlaceholderArt` là nguồn fallback duy nhất: tướng có màu tộc/viền giá/chữ tắt/vai trò, quái riêng, icon đồ–tộc–sao và bàn hai sắc độ với nền gradient hoạ tiết.
- `ChampionView`, combat, shop, item bench, trait panel và board đều ưu tiên sprite thật rồi mới dùng placeholder; cache được reset cùng Play session.
- Validator `Game ▸ TFT ▸ Kiểm tra hình tạm C9.1` đã pass đủ 30 tướng/20 đồ/12 tộc và chữ tắt không trùng trong cùng giá; Unity compile sạch.

## 2026-10-26 — C9.0 sửa lỗi giao diện nền (VIEW)
- Dọn replay khi về Prep, ẩn bàn ngoài Prep/Combat, timer bot mặc định không giới hạn (tuỳ chọn 30/45), banner giữ 2 giây và preview thanh máu tụt trước `FinishRound`.
- Kéo tướng có bóng theo con trỏ, trả về 0.12 giây khi sai; ô đích dùng `CheckMove/CheckEquip`, vùng bán dùng `SellValue`. `ChampionView` được giữ theo UID thay vì huỷ/tạo lại.
- Toast tự mờ 1.8 giây, touch tách chạm nhanh/chạm giữ 0.25 giây, bỏ log click bàn và chuyển chuỗi C9.0 sang `Localization`. Unity compile sạch; nhóm TFT Foundation/Shop/Combat 19/19 pass.

## 2026-10-26 — API truy vấn cho UI + kế hoạch C9 (LOGIC → VIEW)
- **Việc kế tiếp của Codex: C9 – Hoàn thiện giao diện** (`CODEX_TASKS_TFT.md` mục C9, ưu tiên trước C7). Bắt đầu bằng C9.0 (các lỗi có vị trí cụ thể trong code), không cần chờ art.
- `TftShop` có truy vấn **không đổi trạng thái**, trả `ShopError` (`None` = làm được): `CheckBuy(slot)`, `CheckSell(loc)`, `CheckReroll()`, `CheckBuyXp()`, `CheckMove(from, to)`, `CheckEquip(itemSlot, target)`. Thao tác thật gọi đúng các hàm này nên kết quả luôn khớp. Thêm `SellValue(loc)` (0 nếu trống), `PreviewCombine(item, champion)` (đồ ghép sẽ ra hoặc null), `WouldStarUp(shopSlot)` (mua sẽ gộp 2★).
- Dùng để: tô ô xanh/vàng/đỏ khi kéo, vùng bán "+X vàng", làm mờ thẻ/nút không dùng được, xem trước đồ ghép, làm nổi thẻ sẽ gộp sao. Kinh tế: `TftEconomy.Interest(gold)`, `TftEconomy.StreakBonus(streak)`; tỉ lệ cửa hàng `TftRules.ShopOdds(level, cost)`.
- Không đổi API cũ, không đổi luật.

## 2026-10-26 — C5 dùng model RL L2 (VIEW)
- `combat-l2.json` đã được đưa vào `Assets/_Game/Data/Tft/` và gán cho `LocalTftSession` trong `Tft.unity`; policy được parse đúng một lần rồi dùng chung qua `TftMatchSettings.RlPolicy` khi chọn nút RL.
- Chế độ Luật/Utility không nạp model. L2 không phát `Decision`, vì vậy overlay C6 trống khi chạy RL là hành vi dự kiến.

## 2026-10-26 — M7 RlBrain L2 (LOGIC → VIEW)
- Model L2 đã huấn luyện: `Tools/Balance/models/combat-l2.json` (~1 MB, MLP 218 → 128 → 128 → 20). Để nút "RL" ở menu C5 dùng L2 thật: chép file vào `Assets/_Game/Data/Tft/` (TextAsset), rồi trong `LocalTftSession` đặt `settings.RlPolicy = RlPolicy.FromJson(textAsset.text)` – đọc **một lần** và dùng chung (bất biến, an toàn đa luồng). Chưa đặt thì `BrainKind.Rl` vẫn chạy UtilityBrain như hiện tại.
- Sức mạnh (bộ đề kiểm lại 300 cặp): L2 ngang L1 (51.6% trước L1), thắng L0 54.7%; ~27 µs mỗi quyết định – trận 8v8 vẫn mô phỏng xong trong vài ms trên máy tính, nên trên điện thoại chạy được.
- `TftMatchSettings.CreateBrain` đổi từ static sang hàm của instance (cần `RlPolicy`); View không gọi hàm này nên không ảnh hưởng.
- `RlBrain` không phải `IExplainableBrain` nên trận L2 **không có sự kiện `Decision`** – lớp phủ C6 chỉ có dữ liệu với UtilityBrain.

## 2026-10-26 — C8 chuẩn bị Android (VIEW, chưa xuất được APK)
- Có `TftAndroidRuntime` (60 fps, landscape trái), SafeArea cho HUD chuẩn bị và menu `Game ▸ TFT ▸ Build Android APK` cấu hình IL2CPP + ARM64, đầu ra `Builds/android/PixelTactics.apk`.
- Unity compile sạch nhưng máy hiện thiếu module `PlaybackEngines/AndroidPlayer`, Android SDK/NDK và OpenJDK của Unity 6000.3.21f1; vì chưa sinh được APK nên checkbox C8 vẫn để trống.

## 2026-10-26 — C5 ván 8 người chơi với máy (VIEW)
- `LocalTftSession` điều phối đúng vòng `TftMatch`: menu chọn `BotDifficulty` + `BrainKind`, prep 30 giây/Sẵn sàng, replay trận của player 0 rồi mới gọi `FinishRound`, và màn xếp hạng 1–8.
- `TftPrepController.Bind(player, shop, readOnly)` cho phép xem bàn 7 đối thủ mà không thao tác; HUD có vòng/PvE, đối thủ hiện tại, máu và trạng thái loại. `Tft.unity` đã là scene đầu tiên trong Build Settings.
- Menu có đổi Việt/Anh và bật/tắt âm thanh; Tìm trận được giữ vô hiệu hóa để C7 nối online sau.

## 2026-10-26 — C6 AI debug overlay (VIEW)
- `CombatPlayer` xử lý `CombatEventType.Decision` qua `AiDecisionOverlay`: nút `AI: ON/OFF` trong HUD giao tranh, đường xanh/đỏ theo phe tới mục tiêu và nhãn `Engage / Retreat / Support`. Đường được cập nhật theo vị trí replay, thay thế ở Decision tiếp theo và xoá khi nguồn hoặc mục tiêu chết.
- Không cần thay đổi scene/prefab: `CombatPlayer.Awake()` tự gắn overlay. Unity batch compile chưa chạy được do một Unity Editor khác đang giữ project; `git diff --check` sạch.

## 2026-10-26 — M7 UtilityBrain L1 (LOGIC → VIEW)
- `BrainKind.Utility` giờ chạy `UtilityBrain` thật (L1, thắng L0 ~58%); `BrainKind.Rl` tạm cũng dùng UtilityBrain tới khi có RlBrain. Menu C5 chọn mức AI tướng qua `TftMatchSettings.BrainForPlayer` / `BrainForBots`.
- Lớp phủ debug C6: nhật ký có sự kiện mới **`CombatEventType.Decision`** (thêm cuối enum, giá trị cũ giữ nguyên) – `Source` = tướng, `Target` = mục tiêu brain đang nhắm, `Amount` = `(int)BrainMode` (`Engage = 0, Retreat = 1, Support = 2`). Chỉ phe dùng UtilityBrain mới có, và chỉ ghi khi mục tiêu/chế độ đổi → vẽ đường tới `Target` cho tới Decision kế tiếp hoặc khi một trong hai chết. `CombatPlayer` hiện bỏ qua loại lạ nên không vỡ gì.
- `CombatUnit` thêm getter public `AttackDamage`, `SpellPower` (AI đọc; View không cần).

## 2026-10-26 — M5 ván 8 người + bot (LOGIC → VIEW)
- `TftMatch` khớp hợp đồng mục 3 `CODEX_TASKS_TFT.md` (đã cập nhật tên chính xác). Vòng lặp cho `LocalTftSession`: `var m = new TftMatch(new TftMatchSettings { BotDifficulty = …, BrainForPlayer = … }, seed)` → người chơi id 0 thao tác `m.ShopFor(0)` → bấm Sẵn sàng: `var combats = m.EndPrep()` → phát lại `m.LastReport.CombatOf(0)` bằng `CombatPlayer.Play(c.Result, c.SetupA, c.SetupB, c.SideOf(0) == 0, c.DamageToLoser)` → xong thì `m.FinishRound()` → nếu `m.Phase == TftPhase.Ended` thì sang màn kết quả (`TftPlayer.Placement` 1–8), không thì vẽ lại Prep.
- **Máu chỉ trừ ở `FinishRound`**, để thanh máu đổi sau khi phát lại xong. Số sẽ mất có sẵn ở `CombatRecord.DamageToA/B` cho băng-rôn.
- Người chơi có thể là **phe B** của trận PvP (`SideOf(0) == 1`). Trận PvE: phe B là quái (Uid âm). Lẻ người: một người đánh **bóng** của người khác (`IsGhost`, `PlayerB = −1`, `GhostOf` = chủ đội hình, `OpponentName` = tên chủ); chủ bóng không mất máu.
- Chỉ trận có người thật mới ghi nhật ký sự kiện (nhanh hơn); muốn xem trận của bot khác thì đặt `m.RecordAllEvents = true` trước `EndPrep`.
- `EndPrep` tự đưa tướng hàng chờ lên ô trống nếu sân chưa đủ `BoardLimit` (`AutoFillBoard`, giống TFT) – View vẽ lại sân sau `EndPrep`.
- Đồ PvE: `TftRoundReport.Loot` có ngay sau `EndPrep` (để thả orb `fx_loot_orb` trong lúc phát lại); vào hàng trang bị khi `FinishRound` (`Stashed = false` nếu hàng đầy, đồ mất).
- HUD: `m.Stage`-`m.StageRound` ("2-3"); vòng PvE: 1-1…1-3 và x-6 (vòng 9, 15, 21, 27). `TftMatch.CreepWave(round)` cho biết đội quái. `TftRules.PrepMs = 30000` cho đồng hồ online.
- Danh sách 8 người: `Players` (Hp có thể âm khi vừa bị loại → hiển thị `max(0, Hp)`), `Placement` (0 = còn sống), `RecentOpponents(id)` (đối thủ 2 vòng gần nhất).
- Bot: `TftBot` (gắn sẵn trong constructor settings), `Focus` = 2 tộc/hệ bot đang theo (nếu muốn hiện ở debug).
- BalanceSim: `run` giờ là ván TFT 8 bot (`--bots normal|mixed|easy,hard`); bản cũ đổi tên `run-legacy`.

## 2026-10-26 — Codex C4 phát lại giao tranh (VIEW)
- `CombatPlayer.Play(result, setupA, setupB, selfIsA, damageToLoser)` phát trực tiếp log theo `TimeMs`, hỗ trợ ×1/×2/bỏ qua và tự đổi góc nhìn nếu người chơi là phe B.
- `CombatUnitView` đảm nhiệm nội suy di chuyển, idle/attack/damage/death, thanh HP–shield–mana; projectile, số nổi, cast/status và banner kết quả đều chỉ là presentation.
- Scene `Tft.unity` đã gắn `CombatPlayer` + `TftDatabase`; C5 chỉ cần gọi `Play` với `CombatRecord.Result` và hai setup tương ứng khi chuyển sang pha Combat.

## 2026-10-26 — Codex C3 tộc/hệ và trang bị (VIEW)
- `TftPrepController` có bảng trait từ `TraitCounter.Count`, 10 ô item bench và kéo item lên tướng qua `TftShop.Equip`; demo stash 5 thành phần để thử ngay.
- `ChampionView` vẽ tối đa 3 item marker; `CombinedItem` hiện toast. Bubble item/trait đọc các chuỗi hiệu ứng VI/EN mới trong `Localization`.
- VIEW không tính mốc, ghép hay hiệu ứng chiến đấu. Kiểm tra Unity đang chờ M5 song song sửa enum trong `TftMatchTests`; C2 đã compile sạch trước khi lỗi Logic xuất hiện.

## 2026-10-26 — Codex C2 màn chuẩn bị TFT (VIEW)
- `TftPrepController` dựng demo trực tiếp từ `TftShop`: board/bench, shop 5 thẻ, vàng–cấp–EXP, reroll/xp/lock, mua, kéo đổi vị trí và bán; mọi mutation đi qua Logic.
- `ChampionView` dùng SpriteRenderer, màu giá/sao/flipX, chọn và pulse `StarUps`; `SelectionBubble` hiển thị trait + chỉ số đã nhân sao/trang bị.
- Scene `Tft.unity` đã gắn `TftDatabase`. Compile scene sạch; lượt test sau đó tạm bị chặn bởi M5 song song (`TftMatchTests` chờ `MatchPhase.Ended/Combat`), VIEW không sửa Logic.

## 2026-10-26 — Codex C1 dữ liệu TFT (DATA/VIEW)
- `TftDatabase.asset` có đủ 30/12/20/3 asset hình ảnh; số liệu luôn đọc từ `TftCatalog.Default`. Menu tạo/kiểm tra nằm ở `Game ▸ TFT`.
- `ArtAutoImporter` tự gán idle/attack/icon theo tên file trong `Art/Pixel`; art chưa có được báo bởi validator và View tiếp tục dùng fallback.
- VIEW đã xoá `Game.View.Tft.Cell`, chuyển `HexLayout`/board/test sang `Game.Logic.Tft.Cell` theo bàn giao M1.

## 2026-10-26 — LOGIC xong M4 + phần còn lại của M3 (engine giao tranh) → Codex làm được C4
- `CombatSimulator.Run(CombatSetup a, CombatSetup b, IUnitBrain brainA, IUnitBrain brainB, IRandom random, bool recordEvents = true)` → `CombatResult`. `CombatSetup.FromBoard(TftPlayer)`, `new CombatSetup().Add(championInstance, cell)` / `.Add(creepDef, cell)` (toạ độ sân của phe đó). Brain L0: `new RuleBrain()`.
- **Đổi toạ độ phe B:** quay 180° `(6 − c, 7 − r)` = `Cell.ForSide(1)`, không còn `(c, 7 − r)`. Lý do và chi tiết nhật ký sự kiện: `CODEX_TASKS_TFT.md` mục 3 (đã cập nhật). Mình là phe B thì vẽ `cell.ForSide(1)`.
- Phát lại: sự kiện đã sắp theo `TimeMs` (mỗi tick 50 ms). `Move` chiếm ô đích ngay đầu bước. `Damage.Hp`/`Heal.Hp` là máu sau sự kiện – đặt thanh máu theo giá trị này, không tự trừ. `Shield.Amount` là tổng khiên hiện có. `StatusOn` tự hết sau `DurationMs` (không có `StatusOff`). Đạn: `Projectile` phát lúc ra đòn, `Damage` tới sau `DurationMs`.
- Ánh xạ hiệu ứng: `Cast.AbilityId` = id tướng → bảng mục J của `ART_PROMPTS_PIXEL.md`; `Projectile`: `Arrow` (Xạ Thủ), `Fireball` (Rồng Con), `Bolt` (còn lại có tầm xa).
- Số liệu: chỉ số gốc theo hệ đã giảm máu ×0.7, tăng công ×1.35 (`GAME_DESIGN_TFT.md`, nhật ký); trận ~20 giây.

## 2026-10-26 — LOGIC: `TraitCounter` (phần M3 cần cho C3)
- `TraitCounter.Count(TftPlayer)` → `List<TraitStatus>` (`Trait`, `Count`, `ActiveThreshold`, `NextThreshold`, `IsActive`), chỉ tính tướng **khác nhau trên sân**, đã sắp: đang kích hoạt → số lượng giảm dần → thứ tự catalog. Bảng tộc/hệ của C3 hiện `Count/NextThreshold` (hết mốc thì `Count/ActiveThreshold`).
- Lắp và ghép trang bị đã có ở `TftShop.Equip` (M2). Hiệu ứng tộc/hệ và trang bị trong giao tranh làm cùng M4.

## 2026-10-26 — LOGIC xong M2 (cửa hàng, kinh tế, gộp sao) → Codex làm được C2
- `TftShop(player, pool, random, catalog, uids)`: `Buy(slot)`, `Sell(Location)`, `Reroll()`, `BuyXp()`, `ToggleLock()`, `Move(from, to)` (ô đích có tướng thì đổi chỗ), `Equip(itemBenchIndex, Location)`; `AllowActions` (false trong giao tranh → `NotPrepPhase`).
- `ShopResult`: `Ok`, `Error` (`ShopError`: `None, NotEnoughGold, BenchFull, BoardFull, InvalidSlot, Empty, ItemSlotsFull, Locked, NotPrepPhase, MaxLevel` – **thêm `MaxLevel`** so với hợp đồng), `StarUps` (`Uid, NewStar, Location`), `CombinedItem`, `GoldGained` (giá bán – **mới**). Giá bán để hiện trước khi bán: `TftEconomy.SellValue(def.Cost, star)`.
- Gộp sao giữ con **trên sân trước, rồi hàng chờ trái → phải**; con bị gộp biến mất khỏi `Board/Bench`, trang bị chuyển sang con giữ lại.
- Chưa có `TftMatch` (M5): để thử C2 trong View, tự dựng `new TftShop(new TftPlayer(0,"me"){Gold=50}, new ChampionPool(TftCatalog.Default), new SeededRandom(1), TftCatalog.Default, new UidSource())` rồi gọi `StartRound(0)` để có cửa hàng.

## 2026-10-26 — LOGIC xong M1 (lưới lục giác + mô hình dữ liệu)
- Thư mục `Scripts/Logic/Tft/`, namespace `Game.Logic.Tft`. Có: `Cell`, `TftRules`, `HexPathfinder`, `ChampionDef`/`TraitDef`/`ItemDef`/`CreepDef` + `Role`/`TraitKind`, `TftCatalog`, `ChampionInstance`, `Location`, `TftPlayer`.
- `Cell` giống hệt kiểu tạm C0 (`Col`, `Row`, `==`, `ToString` = `Cell(c, r)`) + `Q` (axial), `Distance`, `Neighbor(dir)`, `ForSide(side)`. **VIEW: xoá `Game.View.Tft.Cell`, dùng bản Logic.** `TftRules.InHalf/InCombatBoard/CombatIndex/CombatCell` thay cho kiểm tra biên tự viết.
- **Đổi so với hợp đồng mục 3 (C1):** số liệu tướng/tộc/hệ/trang bị/quái chỉ nằm ở `TftCatalog.Default` (`Champions`, `Traits`, `Items`, `Creeps`, `FindChampion/FindTrait/FindItem/FindCreep`, `Combine(a, b)`). ScriptableObject phía Data chỉ giữ id + sprite – mô tả mới ở `CODEX_TASKS_TFT.md` C1.
- Tooltip đọc `ChampionInstance.MaxHp/Attack/AbilityPower/AttackSpeed/Armor/MagicResist/ManaStart` (đã nhân sao + cộng trang bị; thưởng tộc/hệ chỉ áp trong giao tranh). Tốc đánh là đòn/giây × 100 → hiện `AttackSpeed / 100f`.
- `TftPlayer`: `Board` (IReadOnlyDictionary<Cell, ChampionInstance>, toạ độ sân mình), `Bench[9]`, `ItemBench[10]`, `Shop[5]`, `At(Location)`, `AllChampions()`. `Put(...)` là thao tác thô cho test/bot – View đừng gọi, chờ `TftShop` (M2).
- Kiểm chứng: Unity 6000.3.21f1 batch `-testFilter Game.Logic.Tests.Tft` **10/10 pass**; BalanceSim và GameServer build sạch.

## 2026-10-26 — Codex C0 nền móng TFT (VIEW)
- Có `Tft.unity`, `Game.View.Tft.HexLayout`, `TftBoardView` và `PixelUi`; Play dựng bàn odd-r 7×8 + hàng chờ 9, click log `Cell(col,row)`.
- `Game.View.Tft.Cell` là kiểu tạm C0. Khi M1 thêm `Game.Logic.Tft.Cell`, VIEW cần đổi `HexLayout`/test sang kiểu Logic nhưng giữ nguyên quy ước odd-r và row 0–3 là sân mình.
- `ArtAutoImporter` áp Point/không nén/pivot/PPU/9-slice riêng cho `Art/Pixel/**`; `Localization` có đủ khóa tên C0 VI/EN. Không đổi Logic, renderer hay ProjectSettings.

## 2026-10-25 — Chuyển sang bản TFT pixel 2D
- Luật mới: `GAME_DESIGN_TFT.md`; lộ trình: `ROADMAP_TFT.md`; việc làn VIEW: `CODEX_TASKS_TFT.md`; đồ họa: `ART_PROMPTS_PIXEL.md`.
- **Hợp đồng API Logic v2** (namespace `Game.Logic.Tft`: `Cell`, `TftRules`, `ChampionDef`, `TftPlayer`, `TftShop`, `ShopResult`, `TraitCounter`, `TftMatch`, `CombatResult`, `CombatEvent`…) nằm ở mục 3 của `CODEX_TASKS_TFT.md`. LOGIC làm đúng các tên đó; đổi gì sẽ ghi ở đây.
- Codex làm ngay C0 (import pixel, scene `Tft.unity`, lưới lục giác, UI kit, chuỗi Việt/Anh); C1 trở đi chờ ghi chú "LOGIC xong Mx" ở đầu file này.
- Code kiểu Super Auto Pets cũ giữ nguyên cho tới khi màn TFT chơi được (C5).

## 2026-10-13 — Codex T9
- Hoàn thiện phần VIEW online đang dở: GameBootstrap dùng OnlineGameController; PrepController nhận IShopActions, thao tác chỉ dự đoán tại chỗ và được StateChanged ghi đè. HUD, bảng 4 người, lobby, kết quả và cảnh báo dữ liệu có Việt/Anh. BattleView đảo hai phía theo selfIsA, phát Summon và chỉ gửi BattleDone khi replay kết thúc.
- OnlineSessionAdapter / IOnlineGameSession là biên View để kiểm thử bằng session giả. ReplayTests bỏ fixture offline đã lỗi thời; OnlineFlowTests kiểm tra vòng 11, tier 6, sửa trạng thái khi server từ chối, sẵn sàng, replay trùng và hủy subscription. Giữ các hook Feel đã bàn giao.
- Unity 6000.3.21f1 trên bản sao project: **121/121 test pass**, compile sạch. Smoke Editor + Windows build có sẵn trong `.utmp/editor-smoke.json` / `player-smoke.json`: cùng phòng C1107E, tới vòng 9, cả selfIsA true/false, replayMatches=true. Không sửa Logic/Online/Net/Server hoặc ProjectSettings.

Ghi API mới/thay đổi giữa các làn. Không sửa code của làn kia, chỉ ghi đề xuất ở đây.

> **2026-10-12 – Chốt dùng bản trên `main` (M0–M7).** Bản M1+M2 trong worktree `game-logic` (`GameConstants`, `ShopResultCode`, `ShopLogic` static) **không dùng nữa** – agent làn đó cần rebase lên `main` và làm tiếp trên API dưới đây.

## Assembly
| Assembly | Thư mục | Ghi chú |
|---|---|---|
| `Game.Logic` | `Scripts/Logic` | C# thuần, `noEngineReferences: true` |
| `Game.Logic.Tests` | `Tests` | EditMode, NUnit |
| `Game.Data` | `Scripts/Data` | ScriptableObject, tham chiếu Game.Logic |
| `Game.View` | `Scripts/View` | MonoBehaviour/uGUI, tham chiếu Game.Logic, Game.Data, Unity.InputSystem |

## Logic API (namespace `Game.Logic`)
- `GameRules` – hằng số (`BoardSize=5`, `ShopSize=3`, `UnitCost=3`, `SellValue=1`, `RerollCost=1`, `GoldPerRound=10`, `StartHp=5`, `LossDamage=1`, `WinsToVictory=10`, `MaxBattleTurns=200`, `MaxTier=3`) + `MaxTierForRound(round)`.
- `UnitDef(id, name, attack, health, tier, abilityId)` – bất biến.
- `UnitInstance(def)` – `Attack`, `Health` (đã gồm buff vĩnh viễn), `BuffAttack/BuffHealth`, `AddBuff()`, `Clone()`.
- `PlayerState` – `Gold, Hp, Round, Wins, Board[5], Shop[3]`. **`Board[0]` = con đứng đầu.**
- `IRandom.Next(max)`, `IRandom.Range(min, max)`; `SeededRandom(seed)`.
- `ShopLogic(state, pool, random, abilities)` – `Buy(shop, board)`, `Sell(board)`, `Reroll()`, `Swap(a, b)`, `StartRound()` (Round+1, **vàng đặt lại 10** như SAP, reroll miễn phí), `RollShop()`. Trả `ShopResult` (`Ok, NotEnoughGold, InvalidIndex, ShopSlotEmpty, BoardSlotOccupied, BoardSlotEmpty, SameSlot`). `LastActivations` = kỹ năng OnBuy/OnSell vừa kích hoạt.
- `BattleSimulator.Run(boardA, boardB, random, abilities)` → `BattleResult { Events, Winner, Turns, StartA, StartB }`. Id quân: bên A = index ô, bên B = 100 + index ô.
- `BattleEvent` – `Attack` (2 con đầu lao vào nhau), `Damage`, `Die`, `AbilityTrigger`, `Buff`, `BattleEnd`. Damage/Buff mang sẵn chỉ số mới (`Attack/Health`) để View hiển thị, không cần tự tính.
- `OpponentGenerator(pool).Generate(round, random)` – 2 quân ở vòng 1, +1 quân mỗi 2 vòng, cộng (round-1)*2 điểm chỉ số.
- `GameLoop(pool, random, abilities)` – `StartGame()`, `EndTurn()` (sinh đối thủ, combat, áp kết quả, Phase=Battle), `NextRound()` (Prep, hoặc GameOver). `IsVictory/IsDefeat`.
- `AbilityRegistry.CreateDefault()` + `AbilityIds` – 10 kỹ năng: OnFaint ×4, OnBattleStart ×3, OnBuy ×1, OnSell ×2. **Hiệu ứng nhân theo cấp** (`self.Level`).
- **Cấp/gộp quân (như SAP):** `UnitInstance.Exp/Level/IsMaxLevel/AddExp()`; cấp 2 ở 2 exp, cấp 3 ở 5 exp. `Buy` lên ô có quân cùng loại = gộp (+1/+1, +1 exp). `ShopLogic.Merge(from, to)` (max chỉ số +1, cộng exp), `MoveOrMerge(from, to)` (gộp nếu được, không thì đổi chỗ), `CheckBuy()` (kiểm tra không đổi trạng thái), `LastLevelUpIndex`. Kết quả mới: `MaxLevel`, `NotSameUnit`.
- **Đóng băng shop:** `PlayerState.ShopFrozen[]`, `ShopLogic.ToggleFreeze(i)`; ô băng được giữ qua Reroll/StartRound, mua thì bỏ băng.
- `BattleUnit.Level`, `BattleUnitSnapshot.Level`; `OpponentGenerator.MaxExpForRound()` – máy có quân cấp cao từ vòng 4.

## View (namespace `Game.View`)
- Scene `Assets/_Game/Scenes/Game.unity` chỉ có Camera + `GameBootstrap` (gán `UnitDatabase`, `UiSkin`, `seed`, `prepSeconds`). Toàn bộ UI dựng bằng code lúc chạy.
- Art: xem `ART_ORDER.md`. `Scripts/Editor/ArtAutoImporter.cs` (assembly `Game.Editor`) tự import + gán sprite theo tên file khi thả vào `Assets/_Game/Art/`.

## Cần kiểm tra trong Editor
- Unity 6000.3.21f1 đã compile project và chạy 88 test Logic + 3 kiểm tra art/UI, **91/91 pass**, bằng batchmode trên bản sao project. Chưa chạy Play mode/chơi thử ~10 ván.

## 2026-10-12 — Bộ art prototype
- Đã tạo/gán đủ 22 PNG trong `Assets/_Game/Art/Units`, `Art/UI`, `Art/UI/Icons`; `.meta` giữ GUID và Border 9-slice. Prompt sản xuất lưu trong `ART_ORDER.md`.
- 10 UnitData chỉ thay trường `sprite`; UiSkin đã gán đủ 12 sprite. GameOverView dùng chữ chi tiết màu tối khi panel sáng được gán.
- Kiểm tra bằng Unity 6000.3.21f1 trên bản sao project: 88 test Logic và 3 kiểm tra art/UI pass (91/91), không lỗi compile. Kiểm tra gồm tải đủ 22 sprite, kích thước/alpha, 9-slice, tham chiếu asset và lật hình hai phe.
- M8 chơi thử ~10 ván vẫn chưa thực hiện; bộ art là sprite tĩnh, chuyển động tiếp tục do View điều khiển.

## 2026-10-12 — UI mới và Việt / Anh
- View dùng palette kem / chữ tối, font Noto Sans Regular + SemiBold trong `Data/Resources/Fonts` (kèm OFL và nguồn), thẻ quân lớn, panel kỹ năng riêng, nút thao tác ở footer. CanvasScaler dùng Expand để không cắt vùng tham chiếu khi thay tỷ lệ Game view; HUD chỉ cập nhật chuỗi số khi giá trị/giây thay đổi.
- `Localization` quản lý `GameLanguage`, `Changed`, các chuỗi Việt/Anh và `PlayerPrefs["Game.Language"]`. Mặc định tiếng Việt, lựa chọn được lưu cho lần chạy sau. `LanguageSelector` luôn ở góc trên, kể cả màn kết thúc. `LocalizedLabel` cập nhật nhãn khi đổi ngôn ngữ hoặc mở lại màn ẩn.
- Bản dịch tên quân, đồ ăn và kỹ năng ở View theo ID; UnitDef và luật chơi giữ nguyên. Khi thêm ID/kỹ năng mới, bổ sung cặp chuỗi trong `Localization.cs`; ID chưa đăng ký dùng tên/mô tả gốc.
- Bố cục đã tích hợp API Logic đang được thêm song song: shop mở dần tối đa 5 quân + 2 đồ ăn; `FoodView` và PrepController chỉ gọi `BuyFood` / `ToggleFoodFreeze`, đọc `PetSlotsForRound` / `FoodSlotsForRound`. Không sửa file Logic.
- `BattleView.Play(result, outcome, hpLoss = -1)` nhận số mạng mất từ `GameLoop.LastHpLoss` qua GameBootstrap; nếu không truyền hpLoss chỉ hiện “Thua trận” / “Round lost”. View không tự tính sát thương theo vòng.
- Kiểm tra Unity 6000.3.21f1 trên bản sao project: **97/97 test pass** (89 Logic + 8 View; kiểm tra View có vào/ra Play mode). Bao gồm lưu ngôn ngữ, cập nhật màn ẩn/màn kết thúc, giữ nguyên trạng thái và lựa chọn quân khi đổi ngôn ngữ, glyph tiếng Việt và độ vừa của mô tả 10 quân / 4 đồ ăn.
- Đã render chuẩn bị/combat/kết thúc bằng Unity ở cả hai ngôn ngữ; kiểm tra thêm 1280×800, 1024×768, 2560×1080. Ảnh bàn giao: `UI_PREVIEW.png` (Việt), `UI_PREVIEW_EN.png` (Anh). M8 chơi ~10 ván vẫn là task riêng chưa thực hiện.

## 2026-10-12 — Codex T1
- Localization có đủ 32 tên quân và 30 kỹ năng; 20 mô tả Việt mới giữ nguyên Description. Test View duyệt toàn database, gồm 2 token không kỹ năng và độ vừa mô tả ở cả hai ngôn ngữ.
- Unity 6000.3.21f1, bản sao project: 99/99 test pass, compile sạch. Không sửa Logic / Tests của làn LOGIC.

## 2026-10-12 — Codex T2
- BattleView chèn Summon theo live Index, dùng UnitDatabase cho token và relayout tween. Thẻ có nhãn Con giáp / Zodiac, tier 6; Prep.Show hiển thị LastActivations đầu lượt. Thêm replay test cho cả hai phe.
- Unity 6000.3.21f1, bản sao project: 102/102 test pass, compile sạch. Không sửa Logic / Tests của làn LOGIC.

## 2026-10-12 — Codex T3
- Idle chỉ dịch Body/Letter, mua rơi + nảy, bán Burst và số vàng từ chênh lệch Player.Gold, reroll lật so le (giữ ô frozen), viền băng fade, badge và HUD Punch, lên cấp Burst vàng. Hiệu ứng reset khi ẩn / reroll liên tục.
- Unity 6000.3.21f1, bản sao project: 102/102 test pass, compile sạch. Không sửa Logic / Tests của làn LOGIC.

## 2026-10-12 — Logic: bot đối thủ, chế độ chơi, cân bằng (Claude)
- `GameLoop(pool, random, abilities, settings = null)`; `GameSettings.Standard() / Blitz() / Daily()`, `GameSettings.DailySeed(y, m, d)`. `settings.PrepSeconds` để View đặt đồng hồ (Blitz 20s). Mặc định đối thủ là `BotPlayer` (mua quân theo luật, như "bóng" SAP); `BotOpponent = false` để quay lại đội ngẫu nhiên.
- **Cần làm ở View:** màn chọn chế độ (Thường / Blitz / Thử thách ngày – Daily dùng `new SeededRandom(GameSettings.DailySeed(...UTC hôm nay))`), GameBootstrap truyền settings + dùng `settings.PrepSeconds`, HUD hiển thị `Settings.WinsToVictory` thay vì hằng số 10.
- **Cần sửa Localization:** mô tả `end_turn_grow_self` đổi thành "Cuối lượt: tự +1 máu (×cấp)." / "End of turn: gain +1 health (×level)."; `end_turn_buff_front` thành "+1/+1" thay vì "+2/+2".
- Cân bằng chỉ số 19 UnitData theo mô phỏng 96k trận – xem `PLAYTEST.md`.

## 2026-10-12 — Codex T4
- Kéo shop/food/board bằng ghost không chặn raycast, thả vào board hoặc Bán gọi lại đường xử lý bấm-bấm. CheckBuy quyết định highlight; hủy kéo phục hồi alpha. Test chuỗi thao tác hợp lệ, mua khác loại/thiếu vàng, hủy kéo và reroll. Sửa kiểm tra null Unity cho CanvasGroup/CardFlip/ValuePunch.
- Unity 6000.3.21f1, bản sao project: 104/104 test pass, compile sạch. Không sửa Logic / Tests của làn LOGIC.

## 2026-10-12 — Codex T5
- Combat có vào sân so le, Hop va chạm/retreat, Shake + flash khi trúng, projectile trước Damage kỹ năng (kể cả nguồn đã faint), Buff hạt xanh + Punch, faint xoay/bay/mờ, banner nảy. Thời gian Fx/Wait/text đọc tốc độ replay x1/x2. Đồng bộ hai mô tả vừa đổi theo commit cân bằng của làn Logic.
- Unity 6000.3.21f1, bản sao project: 105/105 test pass, compile sạch. Không sửa Logic / Tests của làn LOGIC.

## 2026-10-13 — Codex T6
- uGUI có bóng elip mềm cho prep/battle, nền hai lớp parallax, ArenaPlane hình thang và hàng quân chéo (cuối hàng nhỏ hơn 7%). Dọn chữ/hạt cũ khi đóng prep; nhãn Con giáp nằm riêng trên metadata. Smoke test thao tác qua nút UI với seed 2, thấy Phoenix tier 6 vòng 11, thắng 10 trận và kết thúc vòng 14. Đã render/kiểm tra Việt + Anh: .utmp/previews/; fixture dùng roster hiện tại.
- Unity 6000.3.21f1, bản sao project: 111/111 test pass, compile sạch. Không sửa Logic / Tests của làn LOGIC.

## 2026-10-13 — Codex T7
- ART_ORDER.md có 23 quân mới + 2 token + 4 đồ ăn, đúng 29 tên PNG theo ID/importer, 512×512, prefix chung, alpha thật, hướng phải và chi tiết văn hóa Việt cho Con giáp. Xóa toàn bộ mục beaver/dodo/flamingo; phân biệt 7 sprite quân đã có với đơn hàng mới. Kiểm tra tên file đối chiếu UnitData và UiSkin.
- Unity 6000.3.21f1, bản sao project: 111/111 test pass, compile sạch. Không sửa Logic / Tests của làn LOGIC.

## 2026-10-13 — Logic B0: tham số cân bằng (Claude)
- `Ability.Value` / `Ability.Count` (mặc định = số cũ, hành vi không đổi). `Description` nay nội suy từ `Value/Count`. Vd `registry.Get("sell_gold").Value = 2`.
- `Economy` (UnitCost, SellValue, RerollCost, FoodCost, GoldPerRound, LossDamage[]) – có ở `ShopLogic.Economy`, `Match.Economy` (đặt trước AddPlayer), `GameSettings.Economy`. Mặc định = `GameRules`, nên View vẫn đọc `GameRules.*` được; nếu sau này đổi kinh tế thật thì View nên đọc `shop.Economy`.
- `IAgent.Act(ShopLogic)` (không gọi EndTurn). `BotPlayer : IAgent`; `MatchPlayer.Agent` (mặc định = Bot), `Match.ResolveRound` gọi `Agent?.Act` rồi luôn `Shop.EndTurn()`. `BotPlayer.StartGame(Economy = null)`.
- **Localization (VIEW):** mô tả kỹ năng ở View vẫn là chuỗi cố định – nếu số trong kỹ năng được chỉnh, cần cập nhật chuỗi hoặc format theo `Value/Count`.

## 2026-10-13 — Âm thanh + VFX (Claude, `Scripts/View/Feel/`)
- `Feel` (1 dòng / sự kiện): SFX + VFX + rung. `AudioService` (pool 14 voice, chống chồng tiếng, nhạc cross-fade, âm lượng lưu PlayerPrefs `Audio.Sfx`/`Audio.Music`, `Override(SfxId, AudioClip)` để thay bằng file thật). `SfxSynth` 25 âm tổng hợp, `MusicSynth` 2 bài ngũ cung (dây gảy Karplus–Strong, battle có trống). `Vfx`: Sparks/Stars/Smoke/Shockwave/IceShards/Coins/ScreenFlash/Shake/HitStop, texture vẽ bằng code (`VfxTextures`).
- **Hook đã chèn vào file làn VIEW (chưa commit, nằm chung thay đổi T9 của Codex):** BattleView (Ability, Attack, Projectile, Hit, Buff, Faint, Summon, Result, nhạc battle), PrepController (Buy/Merge/Food/Sell + xu bay về HUD, Freeze, Reroll, Error, AbilityShop, LevelUp, Ready, nhạc prep), Ui.Button (tiếng click mọi nút), HudView.`GoldAnchor`, GameOverView (nhạc tắt + fanfare/thua). Codex commit chung khi xong T9.
- Còn có thể thêm: tiếng gong `Feel.MatchFound()` khi phòng bắt đầu (OnlineMenuView), `Feel.Tick()` 5 giây cuối đồng hồ, thanh trượt âm lượng (`AudioService.SetSfxVolume/SetMusicVolume`).

## 2026-10-13 — Logic B4: SearchAgent (Claude)
- `SearchAgent(GhostPool) : IAgent` – thử mọi thao tác trên bản sao ShopLogic, đánh với `Samples` (16) đội bóng cùng vòng, chọn thao tác tốt nhất; cuối lượt tối ưu thứ tự xếp. Không có bóng → chơi như `BotPlayer`. Đấu chung phòng: hạng TB 2.01 so với 2.99 của `BotPlayer`.
- `GhostPool.Add(round, board)` / `Sample(round, n, rng)`.
- **Gợi ý (server/VIEW):** có thể dùng làm bot "Khó" khi lấp phòng: `player.Agent = new SearchAgent(pool)`; pool gom từ các trận đã chơi trên server. Tốn ~0.1 s/lượt/bot.

## 2026-10-13 — Rank/MMR + lịch sử trận (Claude)
- Logic: `Rating.Update(ratings, placements)` (Elo theo cặp, K 40 chia n-1, sàn 0), `Rating.TierFor(r).Id` ∈ bronze/silver/gold/platinum/diamond/master. Test `RatingTests`.
- Server: `ProfileStore` (`--data`, mặc định `./data`), chỉ phòng nhanh tính rank. Xem `Server/README.md` mục Rank. TestClient `rank` pass; `quick/rooms/reconnect/spam` vẫn pass, 0 lệch.
- Net/Online: `hello.profile`; `MsgType.GetProfile/GetLeaderboard` → `Profile` (`profileInfo`: `ProfileDto`) / `Leaderboard` (`LeaderboardEntryDto[]`); `ResultDto.ratingBefore/ratingAfter/tier`; `PlayerSummaryDto.rating`. `OnlineSession.RequestProfile()/RequestLeaderboard()`, sự kiện `ProfileReceived/LeaderboardReceived`, `LastProfile`, `OnlineSession.ProfileKey`.
- **VIEW – chưa commit, nhờ Codex kiểm tra rồi commit chung với T11** (user cho phép Claude sửa làn VIEW lần này; sửa lúc Codex đang làm T11 nên có thể cần gộp tay):
  - Mới: `LeaderboardView.cs` (+ .meta): hồ sơ, top 10, 4 ván gần nhất, nút `CloseLeaderboard`.
  - `IOnlineGameSession` + `OnlineSessionAdapter`: `ProfileReceived`, `LeaderboardReceived`, `RequestProfile()`, `RequestLeaderboard()`.
  - `OnlineMenuView`: nút `OpenLeaderboard` ("Xếp hạng"); hàng 3 nút Tìm trận / Tạo phòng / Xếp hạng rộng 288.
  - `OnlineGameController`: `ConnectionRequest.Leaderboard` (kết nối → xin hồ sơ + bảng → hiện `Leaderboard`; Quay lại = ngắt phiên, về màn đầu), property `Leaderboard`.
  - `GameOverView`: nối "Điểm rank a → b (+d) · Bậc" vào `Detail` khi `ratingAfter > 0`.
  - `Localization`: `leaderboard*`, `profile_*`, `recent_*`, `rating_change`, `rank_<tier>`.
  - `OnlineFlowTests`: FakeSession có thêm 2 sự kiện + 2 hàm; test mới `LeaderboardShowsServerRankingAndResultShowsRatingChange` (chụp `leaderboard-Vietnamese/English`).
  - Chưa chạy Unity test được (Editor đang mở project) – cần chạy trên bản copy như T9.

## 2026-10-13 — Balance B3 + B6: phân tích ML (Claude, `Tools/Balance/py/`)
- `uv run python -m balance ../runs/<run>` trên output `BalanceSim run ... --battles` → `report.md`, `report.json`, `surrogate_model.txt`. Hướng dẫn: `Tools/Balance/README.md`. Báo cáo mẫu: `Tools/Balance/reports/b3-search-analysis.md` (3000 ván SearchAgent, base config).
- Kết luận chính (SearchAgent): **MẠNH** Chuột (+52 Elo, nhưng Lv1 −28 → mạnh hoàn toàn nhờ +194 Elo/cấp), Cá chép (+124/cấp), Hổ (+47). **YẾU** Lân (−67), Voi (−74), Khỉ (−53 dù +140/cấp). Sao la / Thỏ Ngọc ít mẫu nhưng rất thấp. Hoà 18.7%.
- Win rate thô trong `summary.md` đánh giá sai Chó, Dê, Chim Lạc, Rồng (thô 56–63% nhưng khử nhiễu chỉ +13..+27) – không nên để autobalance nerf theo số thô.
- Combo đã xác nhận trên dữ liệu thật: Mèo+Chó (+4.7 điểm %), Chó+Chuột (+3.5); kỵ nhau: Nhím+Lợn (−8.6), Chó+Nhím (−6.1). Khắc chế: Rắn→Nhím (+11.7), Cá sấu→Nhím (+8.4).
- Vị trí: Kiến hợp ô đầu, Cóc/Ngựa/Cá sấu hợp ô cuối – View có thể gợi ý khi xếp quân.
- **Đề xuất cho B5 (không tự sửa):** `AutoBalance` nên dùng Elo hiệu dụng (hoặc `Strength.cs` đang làm) thay cho win rate thô; với quân "mạnh nhờ lên cấp" nên chỉnh hệ số nhân theo cấp của kỹ năng thay vì atk/hp gốc.

## 2026-10-13 — Visual polish (VIEW)
- `Ui.Background` dùng `BackdropImage` crop UV để phủ kín màn hình và giữ tỷ lệ sprite; không chạy Update. Prep, menu và hai lớp nền battle dùng helper này. `Ui.Elevate` thêm bóng nhẹ; `Ui.Focus` hiển thị viền chọn; `Ui.TierColor` thống nhất màu bậc. Nút giữ 9-slice, thu border bằng `pixelsPerUnitMultiplier = 4`.
- Thẻ quân tách metadata khỏi hình và badge Công/Máu; sprite thật giữ alpha, flash theo silhouette, quân thiếu art có thẻ bo góc màu dịu. Nhãn đóng băng nằm trên metadata và viền bao toàn thẻ. PlayerTable giữ màu rõ khi không thể spectate, phân biệt trạng thái sẵn sàng/bị loại. Bộ chọn ngôn ngữ có nền sáng.
- Tăng chiều cao caption HUD/ngôn ngữ để TextGenerator vẫn tạo glyph khi canvas thu nhỏ. `VisualLayoutTests` có 4 test về crop, khoảng trống thẻ, chuyển sprite/fallback và caption ở scale nhỏ. Hai file mới có `.meta`.
- Unity 6000.3.21f1 trên `.utmp/visual-validation`: toàn bộ **135/135 test pass**; kiểm tra View/render **29/29 pass**; sau tinh chỉnh caption chạy lại **5/5 test layout/render pass**. Compile sạch. Đã xem ảnh Việt/Anh ở 4 kích thước; 16 ảnh prep/menu nằm trong `.utmp/visual-previews/`, các ảnh combat/lobby/result trong `.utmp/visual-validation/.utmp/previews/`. Probe render chỉ nằm trong bản sao kiểm tra.

## 2026-10-13 — Balance B7: LLM Advisor (Claude, `Tools/Balance/py/balance/advisor.py`)
- `uv run python -m balance.advisor ../runs/<run>` – Claude điều tra report bằng tool (số liệu, mã C# kỹ năng, trận ví dụ, sim có patch số) rồi ghi `Tools/Balance/proposals/<run>.md`. Patch số gộp vào `configs/<run>-advisor.json`, kiểm định trên seed holdout.
- **Làn LOGIC:** đề xuất loại "luật" trong `proposals/*.md` là việc của làn LOGIC (advisor không sửa code). **Làn DATA (B1):** áp `configs/*-advisor.json` vào UnitData sau khi người duyệt.
- Cần `ANTHROPIC_API_KEY`; chưa chạy phiên thật trên máy này. `--selftest` chạy mọi tool không cần API.

## 2026-10-13 — Chơi với máy (VIEW)
- `LocalMatchSession : IOnlineGameSession` (View) chạy `Match` cục bộ: bạn + 3 bot, prep 30s hoặc bấm Sẵn sàng, phát DTO qua `NetUtil` giống `Room` của server. `OnlineGameController.PlayBots()` / nút `PlayBots` trên menu; `Create(..., botFactory)` để test thay phiên giả.
- Chỉ dùng API Logic có sẵn (`Match`, `NetUtil`), không đổi Logic. Bot mode không tính rank.

## 2026-10-13 — Logic: RNG mới + xếp hạng công bằng (Claude)
- **`SeededRandom` đổi thuật toán** từ `System.Random` sang SplitMix64 tự cài. Lý do: seed liên tiếp của System.Random cho dãy số tương quan, và thuật toán có thể khác giữa Unity (Mono) và .NET trên server. API không đổi. **Hệ quả:** cùng seed giờ ra shop/trận khác trước – Daily cùng ngày sẽ khác bản cũ, replay/seed lưu từ trước không phát lại đúng. Client và server dùng chung code nên vẫn khớp nhau.
- **`Match`**: hạng người bị loại cùng vòng xếp theo máu trước khi kẹp về 0 → số trận thắng → bốc thăm (trước: thứ tự ghế quyết định); thứ tự đổ shop / bot thao tác xáo mỗi vòng (trước: p0 luôn đi trước trong kho chung). Ảnh hưởng điểm xếp hạng trên server – công bằng hơn.
- **Báo cáo phân tích cần tạo lại:** `reports/b3-search-analysis.md` và đề xuất của B7 advisor được tạo từ `games.jsonl` sinh *trước* khi sửa RNG (ván không độc lập, ghế p0 lợi thế) → chạy lại BalanceSim rồi phân tích lại trước khi dùng kết luận.

## 2026-10-13 — Responsive điện thoại (VIEW)
- `ScreenLayout.Compact` = thiết bị di động có cạnh ngắn < 3.6 inch (dpi), hoặc tỉ lệ > 1.85 khi không có dpi; `ScreenLayout.Override` để ép trong test/preview. Điện thoại dùng canvas tham chiếu 1600×840 (UI to hơn ~1.3×), desktop/tablet giữ 1920×1080. Mỗi view chọn bố cục lúc `Create`.
- `GameBootstrap`: khoá xoay ngang trên mobile (`ScreenLayout.LockLandscape`, runtime – không sửa ProjectSettings), mọi UI nằm trong `SafeArea` (tai thỏ/thanh home). Nền & lớp tối dùng `FullBleed` để vẫn phủ kín màn; panel cố định (menu, kết quả, xếp hạng, cài đặt) dùng `FitInParent` tự thu nhỏ khi màn thấp.
- Bố cục gọn: HUD 72px, nút Cài đặt + VI/EN nằm trong thanh HUD; dải người chơi trải hết bề ngang ngay dưới HUD; Prep neo đội hình theo mép trên, shop/đồ ăn/thông tin quân theo mép dưới, nút hành động cao 80, lỗi hiện thay chỗ dòng gợi ý; Battle thu sân đấu 0.82× và dời banner/tên đội xuống dưới dải người chơi.
- Hiệu ứng ở Prep lấy tâm ô qua `Vfx.PosIn` (không còn dựa vào anchoredPosition) nên đúng với mọi kiểu neo. `CardFlip` giữ scale gốc của ô.
- Preview điện thoại (iPhone 15, Android 20:9, 16:9, desktop) render bằng `PhonePreviewProbe` trong `.utmp/visual-validation`, ảnh ở `.utmp/phone-previews/`.

## 2026-10-13 — B1 + B10: bản cân bằng từ server, telemetry, Editor tool (Claude)
- **Giao thức:** tin mới `balance` (Server→Client) gửi khi vào/vào lại phòng: `balance` (`BalanceDto`: units/abilities/economy, `version`, `variant`) + `defsHash` sau khi áp. `OnlineSession.ApplyBalance` tự áp vào `Defs`/`Abilities`/`Shop.Economy` (sửa tại chỗ) – View không cần làm gì để trận khớp server. Sự kiện `BalanceApplied`, property `Balance` (vd hiện "Bản cân bằng v3" ở menu/debug). `OnlineShop.Economy` thay `GameRules.RerollCost`.
- **Server:** `--balance`/`BALANCE_FILE` (mặc định `Assets/_Game/Data/Balance/balance.json`), A/B `--balance-b --ab`, `GET /balance`, `POST /admin/balance/reload` (ADMIN_TOKEN), telemetry `<DATA_DIR>/telemetry/`. `Room` ctor đổi: nhận `BalanceVariant`. Dockerfile chép `Data/Balance`.
- **Unity Editor:** menu `Game ▸ Balance ▸ Export/Import config` (`Scripts/Editor/BalanceConfigTool.cs`, asmdef Game.Editor thêm Game.Net). Import ghi UnitData + `Data/Balance/balance.json`.
- **Cần làm ở VIEW:** `LocalMatchSession` (chơi với máy, offline) nên đọc `balance.json` để kỹ năng/kinh tế giống online: `var b = BalanceDto.FromConfigJson(textAsset.text); var defs = b.ApplyDefs(db.ToDefs()); var ab = AbilityRegistry.CreateDefault(); b.ApplyAbilities(ab); new Match(defs, rng, ab) { Economy = b.CreateEconomy() }` (TextAsset `Assets/_Game/Data/Balance/balance.json`).
- Báo cáo B3/B6 đã tạo lại sau khi sửa RNG: `Tools/Balance/reports/b3-search-v2-analysis.md` (bản cũ đã xoá). Kết luận gần như không đổi.
- Đã kiểm tra: server + TestClient quick/rooms/reconnect/rank/spam với nhánh B đổi kỹ năng + kinh tế → `mismatches=0`; code Unity (Logic/Net/Data/Online/Editor + ProtocolJsonTests) biên dịch sạch với DLL Unity 6000.3.21f1 ngoài Editor. **Chưa chạy Unity Test Runner** (Editor đang mở) – test mới `ServerBalance_ParsesAndAppliesWithJsonUtility`.

## 2026-10-20 — B8/B9, balance cho chơi với máy, mô tả kỹ năng theo Value/Count (Claude)
- **B8:** `BalanceSim serve` (môi trường RL JSON-lines) + `py/balance/rl.py` (MaskablePPO self-play). Model đã train: `Tools/Balance/models/rl-v1.onnx`, `rl-v2.onnx` (+ `.json` từ vựng quân – đổi roster thì phải train lại). Dùng làm agent sim: `--agents rls:../models/rl-v2.onnx`.
- **B9:** `py/balance/optimize.py` (CMA-ES/TPE, surrogate lọc trước, kiểm định cặp nhiều seed). Kết quả `configs/v3-search.json` + `reports/v3-search-optimize.md`: Hổ 6/6 → 5/7, Chó 3/4 → 2/5, `start_zodiac_guard` 2 → 1, `end_turn_bank` 1 → 2. **Chưa Import** – chờ người duyệt. `v3-coevo` bị bác (đã ghi trong report).
- **VIEW – chơi với máy dùng bản cân bằng:** `GameBootstrap.balance` (TextAsset, đã gán `Data/Balance/balance.json` trong `Game.unity`) → `OnlineGameController.Create(..., balanceJson)` → `LocalMatchSession.Create(db, seed, balanceJson)` áp `ApplyDefs/ApplyAbilities/CreateEconomy` lên `Match`. File lỗi → cảnh báo, chạy số mặc định.
- **VIEW – mô tả kỹ năng:** `IOnlineGameSession.Abilities` (registry đã áp balance: online = `OnlineSession.Abilities`, chơi với máy = registry của Match) được truyền vào `PrepController`. Chuỗi kỹ năng trong `Localization` là template `{0}` = `Value`, `{1}` = `Count`; `AbilityDescription` format theo số đang áp. **Khi thêm kỹ năng mới:** viết chuỗi theo template, không ghi cứng số.
- T10 chỉ được kiểm bằng `OnlineFlowTests` (session giả); chưa thử bằng tay trên bản build với server thật.

## 2026-10-20 — Visual polish 2 (Claude, làn VIEW)
- `Ui.Plate(name, parent, value, size)` – nhãn chữ trắng trên viên nền tối, tự co theo nội dung; vị trí đặt qua `Ui.PlateRect(text)`. `Ui.Stroke(text)` – viền + bóng đậm cho chữ nổi trên ảnh. Dùng cho mọi nhãn đặt trực tiếp trên nền ảnh.
- `PrepController.EmptySlotColor` – ô bàn/shop/đồ ăn trống trong suốt; có quân thì thành thẻ giấy. Lỗi thao tác nằm trong thanh dưới (`ShopErrorSurface`, thay dòng gợi ý) ở cả desktop lẫn điện thoại.
- `UnitView`: chip `TierChip` màu theo bậc (thay chữ T màu trên nền nhạt); `SetNameVisible` ẩn cả `MetaPlate`.
- `BattleView`: `LineY` = độ cao hàng quân; tên đội dưới hàng quân (desktop); màu băng-rôn theo kết quả.
- `OnlineMenuView.Create(parent, skin, db)` – db để vẽ hàng quân có art (`Showcase`, `IdleBob`).
- **Ảnh duyệt giao diện:** `VisualPreviewTests` ([Explicit]) chơi thật với bot và chụp `.utmp/screens/` (desktop 1920×1080 + điện thoại 1820×840): `-runTests -testPlatform EditMode -testFilter Game.View.Tests.VisualPreviewTests`. Lưu ý: trong EditMode test `WaitForSeconds` chỉ chờ 1 frame – dùng vòng chờ `Time.realtimeSinceStartup`.
- Art còn thiếu (25 quân, 4 đồ ăn): prompt ChatGPT chi tiết ở `ART_PROMPTS_CHATGPT.md`.
- Unity 6000.3.21f1: 145/145 test pass (2 test preview Explicit bỏ qua).

## 2026-10-20 — Bộ art còn thiếu (Codex, DATA/VIEW)
- Đã tạo đủ 25 sprite quân (23 quân chính + Cóc con, Phượng non) và 4 icon đồ ăn bằng công cụ `imagegen` tích hợp, theo bộ prompt `ART_PROMPTS_CHATGPT.md`; tham chiếu art otter/turtle/ant có sẵn. Đã sửa Vịt để chỉ giữ túi tiền, không mang khăn Con giáp.
- PNG RGBA 1024×1024, nền alpha thật; căn giữa với lề tối thiểu 8% cho quân chính, token nhỏ hơn và đồ ăn chiếm khoảng 75% khung. Quân lưu tại `Assets/_Game/Art/Units/`, đồ ăn tại `Assets/_Game/Art/UI/`, có đủ `.meta` do Unity tạo.
- Đã import bằng `ArtAutoImporter` và gán vào 25 `Unit_*.asset` cùng `UiSkin.foodApple/foodPear/foodSalad/foodChocolate`; cả 32 quân hiện đều có sprite. Không đổi API Logic/View.
- Bảng xem cạnh art gốc ở kích thước 120 px: `ART_PREVIEW_NEW.png`. Kiểm tra đủ 29 tên file, RGBA/kích thước, GUID duy nhất, import Sprite Single, alpha và liên kết dữ liệu đều pass.
- Unity 6000.3.21f1 compile sạch. Lượt EditMode đầy đủ: 144 pass, 1 fail do test fallback mặc định Rồng chưa có sprite, 2 preview Explicit bỏ qua. Đã sửa `VisualLayoutTests.PortraitCanSwitchBetweenArtAndRoundedFallbackWithoutLosingItsShape` để yêu cầu fallback bằng `data = null` và kiểm tra chuyển về sprite; chạy lại cả nhóm `VisualLayoutTests`: 4/4 pass. Kết quả trong `.utmp/art-tests.xml` và `.utmp/art-layout-tests.xml`.
- 2026-10-20 (sau khi có đủ art): ảnh quân trong thẻ 126px (Con giáp 106px, nhãn "Con giáp" sát dải bậc), dải bậc cao 20px; ảnh đồ ăn 124px. Hằng số `PortraitSize/ZodiacPortraitSize` trong `UnitView`. 145/145 test pass (chạy trên bản sao `.utmp/visual-validation` vì Editor đang mở project).

## 2026-10-20 — Polish kiểu Super Auto Pets (Claude, làn VIEW)
- Font Baloo 2 (Medium/ExtraBold, đã thu gọn metrics dòng về 1.36 em như Noto) – `Ui.RegularFontPath/BoldFontPath`.
- `UnitView` không còn thẻ: ảnh 150px trên bóng, huy hiệu Công/Máu (icon art) dưới chân, cấp là viên tối trên đầu (chỉ khi có exp), chip bậc + "Con giáp" ở góc (ẩn trong trận). Tên quân không hiện trên quân – xem ở panel thông tin.
- `StageSpot` (mới): bệ gỗ dưới mỗi ô bàn/shop/đồ ăn + vầng sáng vàng (đang chọn) / xanh (thả được). Ô bấm trong suốt; `PrepController` gọi `StageSpot.Attach/Set` thay cho đổi màu ô.
- HUD: dải tối mờ, số trắng. Giá đồ ăn nằm trên nhãn "Đồ ăn · 3 vàng".
- Lưu ý cho bố cục dọc: giữa đội hình và shop còn khoảng trống lớn – có thể dồn đội hình xuống hoặc phóng to quân.
- 2026-10-20 (chuyển động): `UnitView.Squash(amount, duration)` – co giãn đàn hồi quanh chân (amount > 0 bẹt trước: tiếp đất/trúng đòn; < 0 vươn trước: lao lên/buff); thở khi đứng yên; `SetSelected(bool)` nhấc + lắc quân đang chọn ở Prep. BattleView: quân to ×1.15 (`UnitScale`), tiếp đất sau khi vào sân/dồn hàng, co giãn khi tấn công/trúng/buff. `VisualPreviewTests.RenderMotionStrip` chụp dải các pha chuyển động.

## 2026-10-20 — Khung gỗ và bong bóng thông tin (Codex, VIEW)
- `Ui.WoodSurface` + `Wood/WoodRaised/OnWood/OnWoodMuted`: nền nâu gỗ sẫm, gờ sáng, chữ kem cho thanh thao tác Prep, dải người chơi (cả bảng xếp hạng) và bộ chọn ngôn ngữ. Người chơi hiện tại có viền vàng; trạng thái sẵn sàng/mất kết nối giữ màu riêng.
- `SelectionBubble` thay panel thông tin cố định: hiện tên, bậc, kỹ năng/đồ ăn cạnh ô được chọn; tự chọn phía và giữ trong vùng chơi giữa HUD/người chơi và thanh dưới. Đuôi tam giác `BubblePointer` vẽ bằng mesh. Cả bong bóng và đuôi không chặn raycast.
- Bỏ chọn bằng cách bấm lại quân hoặc chạm nền; mua xong, bắt đầu kéo, Sẵn sàng và ẩn Prep đều đóng bong bóng. Đổi VI/EN cập nhật nội dung và chiều cao. Giữ tên đối tượng `UnitDetails` cho hướng dẫn; đối tượng ẩn khi không chọn gì, nên dùng `GetComponentsInChildren(..., true)` nếu tra cứu trước khi chọn.
- `SelectionBubbleTests`: kiểm tra 4 kích thước (1920×1080, 1600×840, 900×1600, 900×1950), hai ngôn ngữ, ô đầu/cuối ở cả ba hàng, khả năng vẽ đuôi, thao tác mua/bỏ chọn/kéo. Cả 3 test gồm render Explicit đã pass. 16 ảnh ở `.utmp/selection-validation/.utmp/selection-previews/`; ảnh xem nhanh `.utmp/ui-wood-desktop.png` và `.utmp/ui-wood-portrait.png`.
- Unity 6000.3.21f1 trên bản sao `.utmp/selection-validation`: compile sạch, **147/147 EditMode test pass**, 7 Explicit bỏ qua trong lượt đầy đủ (`.utmp/selection-all-tests.xml`); nhóm `SelectionBubbleTests` gọi riêng **3/3 pass**, gồm render Explicit (`.utmp/selection-final-tests.xml`).

## 2026-10-20 — Nền sân làng (Codex, DATA/VIEW)
- Thay `Art/UI/bg_prep.png` bằng sân chợ Việt và `bg_battle.png` bằng sân đình; giữ GUID của hai ảnh ngang. Hai ảnh mới `bg_prep_portrait.png` / `bg_battle_portrait.png` có `.meta` riêng và được gán trực tiếp vào UiSkin. Hình cel shading, tre/mái ngói ở rìa trên, nền đất/cỏ màu dịu; vùng quân đứng để trống. Tạo bằng imagegen tích hợp; prompt đầy đủ ở `ART_PROMPTS_BACKGROUNDS.md`.
- `UiSkin.PrepBackdrop(bool portrait)` / `BattleBackdrop(bool portrait)` chọn ảnh theo bố cục, fallback về ảnh ngang nếu ảnh dọc trống. Prep, Battle, menu và kết quả dùng cùng cách chọn. Giảm lớp phủ tối Prep và độ đậm ArenaPlane để hợp nền mới. Không đổi Logic hay ProjectSettings.
- Hai field mới `prepBackgroundPortrait` / `battleBackgroundPortrait` đã gán trong asset; nếu làn Editor mở rộng `ArtAutoImporter`, thêm alias `bg_prep_portrait` / `bg_battle_portrait` vào SkinFields để lệnh gán lại art nhận cả ảnh dọc. Hiện importer chỉ có thể cảnh báo tên chưa có alias, không ảnh hưởng liên kết đã gán.
- Unity 6000.3.21f1 trên `.utmp/selection-validation`: compile sạch, **147/147 test pass**, 7 Explicit bỏ qua (`.utmp/background-tests.xml`); gọi riêng 4 test render **4/4 pass** (`.utmp/background-previews.xml`). Đã xem ảnh prep ở 1920×1080 và 900×1600, battle ở 1920×1080 / 1820×840 / 900×1950, menu/kết quả. Ảnh xem nhanh `.utmp/bg-prep-desktop.png`, `bg-prep-portrait.png`, `bg-battle-desktop.png`, `bg-battle-portrait.png`. File code/asset của task khớp SHA với bản sao được kiểm tra; các thay đổi UI khác đã có trong working tree được giữ nguyên.

## 2026-10-20 — UI rõ theo ảnh tham chiếu (Codex, VIEW)
- `PlayfieldScenery` dựng nền phẳng bằng mesh uGUI: trời/núi/bụi cây và dải đường đất, không cần bitmap. Prep có đường riêng cho bàn/shop (dọc thêm đường đồ ăn); Battle, menu và kết quả dùng cùng phong cách. Đường neo cùng vị trí với hàng quân. Nền PNG của lượt trước vẫn được giữ trong thư viện art/UiSkin.
- `PlayfieldUi` tạo khung/nút/biển chỉ dẫn phẳng, viền đậm. HUD thành 5 chip nhỏ; VI/EN và biểu tượng cài đặt chung hàng trên; `PlayerTableView` có dải 4 người chơi nhỏ với chấm trạng thái, bản bảng kết quả vẫn đầy đủ.
- Prep: 5 ô bàn và shop căn cùng cột; ô trống là đá sáng, không lặp chữ “Ô trống”. Nút đổi shop trái, sẵn sàng phải, bán/giữ quân ở giữa khi chọn. Bỏ nền footer lớn và dòng hướng dẫn thường trực; lỗi hiện ở toast riêng. Drag preview theo đúng scale mới.
- `UnitView.SetShopPresentation(bool)` điều khiển chip bậc nhỏ ở shop; đội hình không lặp chip. Nhãn Con giáp chuyển vào meta của SelectionBubble; công dùng huy hiệu xám phẳng, máu giữ hình tim, số lớn. Bong bóng vẫn bám ô và không chặn thao tác.
- `SelectionBubbleTests` kiểm tra thêm ô bấm/nút chính không chồng nhau hoặc tràn mép ở 4 kích thước; test render có ảnh `idle` để duyệt bố cục không chọn quân. Không đổi API Logic, dữ liệu cân bằng hoặc ProjectSettings.
- Unity 6000.3.21f1 compile sạch. Lượt đầy đủ `.utmp/clear-all-tests.xml`: 144 pass, 3 fail do test còn kỳ vọng nhãn T6/Con giáp trên quân và scale 1, 7 Explicit bỏ qua. Cập nhật 3 test để kiểm tra chip số/bong bóng và quay về scale ban đầu; chạy lại cùng 6 test render **9/9 pass** (`.utmp/clear-final-checks.xml`), xác nhận đủ 147 test thường qua lượt đầy đủ + chạy lại. Render gồm prep ở 4 kích thước, trận/menu/kết quả và hướng dẫn ngang/dọc; đã xem ảnh, ô/nút thao tác không bị che. Source và 2 `.meta` mới khớp SHA với bản sao kiểm tra.
- Ảnh duyệt cuối: `.utmp/clear-ui-desktop.png`, `clear-ui-portrait.png`, `clear-ui-battle.png`, `clear-ui-battle-portrait.png`. Hai file mới `PlayfieldScenery.cs` / `PlayfieldUi.cs` có đầy đủ `.meta`.

## 2026-10-20 — Bổ sung chi tiết mỹ thuật UI (Codex, DATA/VIEW)
- Thay nền prep ngang/dọc bằng art sân làng nhiều lớp: lá, tre, mái ngói, mây/núi xa, hoa và đá tiền cảnh. Battle/menu/kết quả dùng chung phong cách. Tạo bằng imagegen tích hợp; 5 prompt và vị trí PNG ở `ART_PROMPTS_UI_DETAIL.md`. Không chỉnh bitmap bằng code.
- `UiSkin.terrainLane`, `stageStone`, `woodSign` trỏ tới 3 sprite mới có `.meta`. Đường đất có alpha mép cỏ và texture Repeat U/Clamp V; `PlayfieldScenery.Lane` tile ngang theo tỷ lệ, không kéo giãn chi tiết dọc. `PlayfieldScenery.Create(..., skin, battle)` chọn ảnh ngang/dọc, giữ mesh dự phòng khi thiếu art.
- Đá/biển cắt alpha thừa bằng sprite metadata (Multiple, mỗi PNG 1 sprite); không sửa pixel. Biển 9-slice border 150/60, PPU 400 và multiplier 1 để Image không ép ContentSizeFitter thành biển quá lớn. Đá có bóng nhẹ, số công dùng icon art, nút dùng sprite có viền nổi; HUD có gờ sáng/tối, bong bóng nền đặc để không lộ quân phía sau.
- Đã gán trực tiếp vào UiSkin bằng Unity trên bản sao kiểm tra. Import helper chỉ ở `.utmp`, không thêm mã Editor vào dự án gốc. Làn Editor có thể thêm alias `terrain_lane` / `stage_stone` / `sign_wood` vào ArtAutoImporter nếu cần hỗ trợ lệnh gán lại art; liên kết hiện tại đã lưu đủ GUID + local file ID.

## 2026-10-26 — Art bổ sung nhóm H–M (LOGIC → VIEW)
- `ART_PROMPTS_PIXEL.md` thêm 76 ảnh (tổng 210). Ảnh chưa có thì dùng hình tạm, nhưng **giữ đúng tên file** để thả ảnh vào là tự thay.
- `Tools/Art/pixelize.py` đã có kích thước cho mọi file mới. Hai thư mục mới trong `Art/Pixel/`: `avatars/` (32 × 32) và `abilities/` (24 × 24) – đề nghị `ArtAutoImporter` coi như `ui/`: PPU 100, Pivot Center.
- 9-slice mới: `ui/ui_item_slot` 6/6/6/6, `ui/ui_banner` 16 trái/phải, 8 trên/dưới. `ui/ui_trait_badge` (32 × 32) là nền lục giác xám, tô đồng/bạc/vàng theo mốc tộc/hệ, icon tộc/hệ vẽ đè lên.
- Dùng ở đâu: `board/hex_highlight` (48 × 56, viền trắng, tô xanh/đỏ khi kéo thả – C2), `board/menu_bg` (960 × 540, chừa trống 40% bên trái cho nút menu – C5), `ui/ui_item_slot` (hàng trang bị – C3), `ui/ui_banner` (Thắng/Thua/Hoà – C4), `ui/icon_pvp|icon_pve|icon_settings|icon_sound_on|icon_sound_off|icon_speed|icon_skip|icon_back|icon_eye|icon_crown|icon_eliminated|icon_language|icon_debug`, `ui/ai_rule|ai_utility|ai_rl` (chọn mức AI – C5), `avatars/avatar_<knight|elf|necro|dragon|beast|dwarf|witch|captain>` (danh sách 8 người – C5), `abilities/ability_<id tướng>` (bảng thông tin tướng – C2).
- Hiệu ứng mới trong `fx/` (trắng để tô màu, trừ bomb/explosion/vines/poison/lifesteal/taunt giữ màu): `fx_bomb` (thay `fx_bolt` tô đen cho Thợ Mìn/Pháo Thủ), `fx_explosion`, `fx_lightning`, `fx_wave`, `fx_ring`, `fx_claw`, `fx_vines`, `fx_rune`, `fx_poison`, `fx_lifesteal`, `fx_taunt`, `fx_slow`, `fx_sparkle`, `fx_levelup`, `fx_loot_orb`. Bảng tướng ↔ hiệu ứng ở mục J của `ART_PROMPTS_PIXEL.md`, dùng cho bảng ánh xạ `AbilityId` → fx ở C4.
- `Store/app_icon.png` (512 × 512) làm icon ứng dụng khi build APK (C8, chỉnh Player Settings).
# 2026-10-26 — Màn bổ sung và responsive TFT (Codex, VIEW)
- Menu chính có thêm **Cẩm nang** gồm hướng dẫn chơi, danh sách tướng/trang bị/tộc-hệ sinh trực tiếp từ `TftCatalog.Default`; không sao chép số liệu luật sang View.
- HUD có nút **Tạm dừng**. Cả đồng hồ chuẩn bị, timeline phát lại và animation đơn vị dừng bằng `CombatPlayer.DeltaTime`; “Lưu và rời” quay về menu nhưng giữ journal offline để tiếp tục ván.
- Menu/cài đặt/cẩm nang/tạm dừng/HUD/danh sách người chơi/kết quả dùng breakpoint `ScreenLayout.Compact`/portrait. C9.6 render matrix vẫn chưa hoàn tất; lượt này chỉ xác nhận compile assembly `Game.View` sạch.

# 2026-10-26 — Đồng bộ tiếng Việt / English cho TFT (Codex, VIEW)
- `TftMenuScreen`, `TftGuideScreen`, `TftPauseScreen`, `TftMatchHud` và điều khiển `CombatPlayer` lắng nghe `Localization.Changed`, nên đổi ngôn ngữ cập nhật ngay cả các object uGUI đã dựng từ lúc mở scene.
- Cẩm nang không còn hiện ID nội bộ: tên tướng/trang bị/tộc-hệ và mô tả lấy từ `Localization`; vai trò và nhãn chỉ số có bản Việt/Anh phù hợp.

# 2026-10-27 — C9.6 responsive/localization regression tests (Codex, VIEW)
- Thêm `TftResponsiveTests`: kiểm tra menu/cài đặt/cẩm nang/tạm dừng/HUD/danh sách người chơi nằm trong Safe Area ở 1920×1080, 2400×1080 và 1280×720 cho cả VI/EN; kiểm tra 30 tướng, 12 tộc-hệ (+ mô tả), 20 trang bị (+ mô tả), 3 quái có đủ hai ngôn ngữ; cấm `OnGUI` trong namespace `Game.View.Tft`.
- Sửa object name ổn định `Guide`/`Settings` cho hai nút menu để test automation truy cập được. Assembly `Game.View` và `Game.View.Tests` compile sạch bằng rsp. Phiên Unity riêng trong `.utmp/tft-validation` bị kẹt ở `AssetDatabase Initial Refresh`, đã dừng đúng process; **chưa đánh dấu test runtime pass hoặc C9.6 hoàn tất**.

# 2026-11-01 — L1 thành Behavior Tree tường minh + khoá tối ưu tìm đường (Claude, LOGIC)
- **Lý do:** phiếu giao nhiệm vụ (Nội dung 4, tuần 9) ghi rõ AI mức 2 phải "cài đặt các nút Selector, Sequence, Decorator, Condition, Action; xây cây hành vi riêng cho 4 vai trò". `UtilityBrain` trước đây chỉ là chuỗi `if/else` + enum `BrainMode`, nên phần Utility có thật còn phần Behavior Tree thì ngầm.
- **Mới:** `Logic/Tft/Combat/BehaviorTree.cs` – `BtStatus` (Failure/Success/Running), `BtContext` (dữ liệu một lần quyết định, dùng lại nên không cấp phát mỗi tick), `BtNode` + `BtSelector` / `BtSequence` (ghép), `BtInverter` / `BtGuard` (trang trí), `BtCondition` / `BtAction` (lá). `BtNode.Describe()` in cây thụt lề, `CountNodes()` đếm nút – dùng cho báo cáo và lớp phủ debug.
- **`UtilityBrain`:** `Decide` giờ chỉ `Begin` ngữ cảnh rồi `Tick` cây của vai trò; toàn bộ luật cũ nằm trong nút lá (`SelectTarget`, `DoCast`, `DoAttackTarget`, `DoKite`, `DoStepToTarget`, nhánh dự phòng khi bị chặn). `UtilityBrain.TreeFor(role)` trả cây để test/in. Hai hình dạng cây: vai trò biết lùi (`UtilityWeights.Kite` – Ranged, Support) có nhánh "LùiMộtÔ" (23 nút), Tank/Assassin không (20 nút); phần khác nhau còn lại vẫn là trọng số chấm điểm.
- **Không đổi hành vi (đã chứng minh):** so nhật ký giao tranh với bản gốc trên **1200 trận / 275.292 event** (3 cấu hình L1vL0, L0vL1, L1vL1 × 200 cặp đội, 1–8 tướng, sao 1–3) → **0 lệch** từng dòng, trùng cả winner / thời lượng / số sao sống. Vì vậy mọi số đo cũ của L1 và L2 (`reports/combat-eval-rule-utility.md`, `combat-l2.md`, `m10-ai/`) vẫn còn giá trị, **không cần chạy lại thí nghiệm**.
- **Tìm đường:** không đổi code. `HexPathfinder` ghi rõ quan hệ với A* (lưới chi phí đều → A* heuristic 0 chính là BFS; heuristic chấp nhận được cũng cho đúng độ dài ngắn nhất, chỉ xét ít ô hơn) và thêm `TftHexTests.Pathfinder_StepLiesOnAShortestPath_SameAsAStar`: so với A* tham chiếu trên 400 bàn ngẫu nhiên, khẳng định bước trả về luôn nằm trên một đường ngắn nhất và hai bên nhất trí khi không có đường. Dùng được để trả lời câu "A* ở đâu" khi bảo vệ.
- **Test:** `BehaviorTreeTests` (16 test) – ngữ nghĩa từng loại nút, thứ tự dừng của Selector/Sequence, guard chặn con, `Describe`, và cây 4 vai trò (gốc là Selector, có đủ nhánh, nhánh lùi chỉ ở vai trò biết lùi, thứ tự ưu tiên nhánh hành động). Tổng **157/157 pass**.
- **Cách chạy test không cần Unity:** `Logic` + `Tests` là C# thuần + NUnit, nên biên dịch được bằng `dotnet` với một csproj tạm (`net9.0`) include `Assets/_Game/Scripts/Logic/**/*.cs` + `Assets/_Game/Tests/**/*.cs` và PackageReference NUnit + NUnit3TestAdapter + Microsoft.NET.Test.Sdk. Hữu ích khi Editor đang mở hoặc phiên Unity bị kẹt. **Lưu ý:** `Tools/Balance/BalanceSim` đang target `net10.0` nên không build được với SDK 9.0.302 trên máy này.

# 2026-11-01 — C9.6 nghiệm thu giao diện TFT + sửa lỗi chặn biên dịch (Claude, VIEW)
- **Lỗi chặn tất cả: `Game.View` không biên dịch được từ commit `f80cfc3`.** Hai `.meta` của TftScenery có guid **33 ký tự** (thừa một ký tự) thay vì 32 → Unity bỏ qua meta hỏng, `TftScenery` không được đăng ký, `TftBoardView.cs(19,17): error CS0246`. Đã cắt guid về 32 (`508964c`); không asset nào tham chiếu hai guid đó nên không mất liên kết. **Bốn commit VIEW gần nhất được làm trên bản không biên dịch được** – nên chạy test trước khi báo xong.
- **Chạy test View không cần Editor:** Editor đang mở khoá project (`Temp/UnityLockfile`), nên batchmode trên project gốc thoát ngay với mã 1. Cách dùng được: robocopy project (trừ `Temp`, `.git`, `Logs`, `ArtRaw`) sang thư mục tạm **kèm `Library`** (2 GB, import lại gần như tức thì) rồi `Unity.exe -batchmode -projectPath <bản sao> -runTests -testPlatform EditMode -testFilter <tên lớp>`. Lưu ý `-testFilter` **không nhận danh sách ngăn bằng dấu phẩy** – mỗi lớp một lần chạy.
- **Kết quả:** `Game.View.Tests` **54/55 pass**. Một fail **có sẵn, không do đợt này**: `OnlineFlowTests.OnlineFlowWaitsForServerAndReplaysFromTheReceiversSide` – đã dựng lại bản sao ở đúng `HEAD` và vẫn fail, nên là lỗi phụ thuộc trạng thái (pass ở lần chạy đầu tiên của bản sao, fail các lần sau; nghi PlayerPrefs dùng chung giữa các bản sao). Thuộc màn online bản SAP cũ, không liên quan TFT.
- **`TftPreviewTests` (mới, `[Explicit]`)** – ảnh nghiệm thu C9.6: 8 trạng thái (menu, cài đặt, cẩm nang, prep vòng 1, prep giữa ván, xem bàn người khác, giao tranh giữa trận, màn kết quả) × 3 kích thước (1920×1080, 2400×1080, 1280×720) × VI/EN = **48 PNG** trong `.utmp/tft-screens/<kích thước>/<vi|en>-<trạng thái>.png`. Trạng thái dựng bằng `TftMatch` seed `20261101` (ván dở 8 vòng + một ván chơi tới `Ended`), không dữ liệu giả. Chạy: `-testFilter TftPreviewTests`.
  - Hai điểm cần biết khi sửa harness: `TftPrepController.Awake` **tự dựng và bật** HUD chuẩn bị → ngoài pha prep phải `SetVisible(false)` như `LocalTftSession`; `ChampionView` được tạo ở **gốc scene** (không làm con của rig) nên phải huỷ riêng, không thì tướng màn trước lọt vào ảnh màn sau.
- **`TftResponsiveTests.PrepRegionsStayInsideAndDoNotOverlap` (mới)**: dựng prep từ `TftMatch` thật, kiểm ở 3 kích thước × VI/EN rằng ShopBar/TraitPanel/ItemBench/TopHud/PlayerList nằm trong màn và không chồng nhau, nút Đổi tướng/Mua EXP/Khoá nằm trong thanh cửa hàng và rời nhau, ba dòng chữ trong thẻ cửa hàng rời nhau, số vàng không đè dòng lãi. **Lưu ý khi viết test bố cục:** `TftPrepController` tự tìm Canvas gốc nên không dùng được "viewport con" như các màn khác – phải cho nó một Canvas World Space cỡ **logic** (`màn / hệ số CanvasScaler`, match 0.5 ⇒ 16:9 luôn ra 1920×1080, 2400×1080 ra 2147×966), xem `LogicalCanvasSize`.
- **Lỗi bố cục đã sửa (test khoá lại, ảnh xác nhận):**
  - Thẻ cửa hàng: `Name` cao 44 đè cả `TraitNames` lẫn `Cost`, `Cost` còn tràn xuống dưới thẻ. Chia lại ba dải rời nhau (tộc/hệ 50..66, tên 26..50, giá 6..26), tên xuống cỡ 15 để "Chiến Binh Long Tộc" vừa một dòng.
  - Nút thao tác: `Mua EXP` (455..605) đè `Khoá` (575..725), và `Khoá`/`Đổi tướng` tràn khỏi thanh cửa hàng (nửa rộng 710). Dời về −598/524/652 với bề rộng 148/140/108; `MakeAction` nhận thêm tham số `width`.
  - Bảng kinh tế: số vàng rộng 150 (58..208) đè dòng lãi neo phải (167..342) → thu còn 100.
- **Hết id thô trên giao diện:** thêm `Localization.AbilityName(abilityId)` (ưu tiên `ability.<id>`, không có thì lấy `champ.<id>`). Dùng ở chữ bay khi dùng kỹ năng (`CombatPlayer.CastFlash` trước đây hiện "royal archer"), bong bóng thông tin tướng ở prep, và đội hình cuối ở màn kết quả (`TftMatchHud.ShowResult` trước đây in `c.Def.Id`).
- **Còn lại của C9.6:** chưa tự chơi hết một ván bằng tay (Dễ/AI Luật và Khó/AI RL) để soát Console – mục duy nhất còn `[ ]`. Ảnh mới chỉ được xem mẫu đại diện (prep, giao tranh, kết quả ở 1920 và 2400), chưa soi đủ 48 tấm.

# 2026-11-03 — Ảnh nghiệm thu chụp khi art không được nạp (Claude, VIEW)
- **Toàn bộ 48 ảnh trong `.utmp/tft-screens/` trước ngày này được chụp ở trạng thái KHÔNG CÓ ART**, và mục 1 của `UI_ROADMAP.md` (thứ dẫn tới U0–U7) viết dựa trên chúng. Phát hiện bởi `datn-78`. Chuỗi lỗi: `TftPreviewTests.Build()` dựng rig bằng `new GameObject(..., typeof(TftPrepController))` → `[SerializeField] database` là `null` (giá trị serialize chỉ đến từ scene/prefab, không từ `AddComponent`) → đường lui `Resources.Load<TftDatabase>("TftDatabase")` trong `Awake` là **code chết** vì asset nằm ở `Assets/_Game/Data/Tft/`, không thuộc thư mục `Resources` nào → `TftArt.Database` null → `TftPlaceholderArt.Real()` null (mọi tướng/quái/trang bị ra hình tạm) và `TftArt.Ui()` null (mọi panel/nút/thẻ/avatar ra màu phẳng).
- **Đã sửa (`ebeea31`):** asset dời sang **`Assets/_Game/Data/Tft/Resources/TftDatabase.asset`** (GUID không đổi nên scene không gãy); 3 chỗ hardcode đường dẫn đã cập nhật (`ArtAutoImporter.cs`, `TftSceneBuilder.cs`, `TftFoundationTests.cs`); `Awake` ưu tiên serialize → `TftArt.Database` → `Resources` và **log cảnh báo** khi vẫn null; `TftPreviewTests` + `TftResponsiveTests` tự nạp database **trước khi** tạo rig; `TftFoundationTests.TftDatabase_IsReachableFromResources` khoá đường lui lại.
- **Kết luận quan trọng cho làn ART:** 30 sprite tướng, 86 sprite UI, icon tộc/hệ và trang bị **đều đã có và đã nối đúng** trong `TftDatabase.asset`. "Thiếu art" trong roadmap là chẩn đoán sai. Việc còn lại lớn nhất là **căn sàn đấu trường khớp lưới hex**, không phải vẽ thêm sprite.
- **Ba bẫy khi chạy harness chụp ảnh** (mất khá nhiều thời gian mới tìm ra, đừng lặp lại):
  1. **Không dùng `-nographics`.** Cờ đó ép Null GFX device → `RenderTexture.Create failed`. Chỉ `-batchmode` là đủ; các lần chạy thành công trước đây đều dùng Direct3D 11.
  2. **Đường dẫn bản sao phải ngắn.** Scratchpad dài 269 ký tự → Mono `File.ReadAllText` vượt MAX_PATH → `UnifiedRTShaderImporter` chết trên cả 9 `.urtshader` của URP → URP không render, ảnh ra **xám trơn**. Cách chữa: `subst T: <scratchpad>` rồi `-projectPath T:\tftproj`.
  3. **Đừng xoá thư mục package trong `Library/PackageCache`** để ép nhập lại — Unity không resolve lại được (offline), project mất URP và sinh 100+ lỗi CS. Muốn ép nhập lại thì xoá `Library/ArtifactDB*` + `Library/SourceAssetDB*`.
- **Ràng buộc còn mở:** `HexLayout.origin` trong `Tft.unity` đang bị sửa chưa commit, `(-4.85, -2.2)` → `(-3.25, -2.55)`. Art sàn đấu trường của `datn-78` suy ra từ hằng `HexLayout`, nên con số này phải chốt trước rồi mới sinh lại art.

# 2026-11-03 — Google Play quay lại phạm vi: soát PlayerSettings cho bản AAB (Claude)
- **Quyết định của người dùng 2026-11-03: GIỮ Google Play**, huỷ ghi chú bỏ ngày 2026-10-25. `ROADMAP_TFT.md` mục M9 đã sửa lại. Hồ sơ đã soạn sẵn: `Store/privacy/` (chính sách VI/EN + trang GitHub Pages), `Docs/store/data-safety.md`, `Docs/store/listing-vi.md`, `listing-en.md`.
- **Soát `ProjectSettings/ProjectSettings.asset` (chưa sửa — thuộc làn VIEW và còn chờ người dùng chốt tên):**
  - `applicationIdentifier` **không có khoá `Android`**, chỉ có `Standalone: com.DefaultCompany.2D-URP`. Build Android hiện sẽ lấy tên gói mặc định từ `companyName`/`productName`. **Tên gói là vĩnh viễn sau lần upload đầu lên Play** — không đổi, không dùng lại được. Phải đặt trước khi upload AAB đầu tiên (task M9 dòng 121).
  - `companyName: DefaultCompany`, `productName: Prototype` → **`Prototype` là chữ hiện dưới icon trên máy Android**. Phải đổi cùng lúc với tên gói.
  - `AndroidTargetSdkVersion: 0` = "Auto (cao nhất đã cài)" — phụ thuộc SDK trên máy build. Play yêu cầu target API ≥ 35 cho app mới. Nên **ghim số cụ thể** thay vì để auto.
  - `defaultScreenOrientation: 3` (AutoRotation) nhưng chỉ `allowedAutorotateToLandscapeLeft: 1` → khoá đúng **một** chiều ngang. Người thử cầm máy chiều kia sẽ thấy game lộn ngược. Nên bật thêm `allowedAutorotateToLandscapeRight`.
  - Đã đúng, không cần đổi: `scriptingBackend Android: 1` (IL2CPP), `AndroidTargetArchitectures: 2` (ARM64), `AndroidMinSdkVersion: 25`, `bundleVersion 1.0` + `AndroidBundleVersionCode 1`.
- **Vướng nhãn hiệu, không liên quan Play:** `TftMenuScreen.cs:362` đặt tiêu đề `ĐẤU TRƯỜNG CHIẾN THUẬT` — đây là **tên tiếng Việt chính thức của Teamfight Tactics (Riot)**. Phải đổi dù có lên Play hay không, vì cả menu game và báo cáo đồ án đều gọi game bằng tên đó. 5 tên ứng viên ở `Docs/store/listing-vi.md` mục 2.

# 2026-11-03 — Chốt tên game + xong bộ tài sản cửa hàng (Claude)
- **Tên chốt: `Pixel Beast Tactics`** (19 ký tự, dưới hạn 30 của Play), dùng **chung cho cả VI và EN**. Tên gói `com.sonnn.pixelbeasttactics`.
- **`GameTitle.cs` (mới, `Game.View.Tft`)** giữ ba hằng: `GameTitle.Display` (`"PIXEL BEAST TACTICS"`, chữ in dùng cho tiêu đề), `GameTitle.Proper`, `GameTitle.PackageName`. `TftMenuScreen.Refresh` và `TftSplashScreen.RefreshLanguage` nay đọc `GameTitle.Display` thay vì chuỗi dịch theo ngôn ngữ – **tên riêng, không dịch**.
- **Tài sản cửa hàng đã dựng xong:**
  - `Store/app_icon.png` 512×512 (đã có từ trước) — `Tools/Art/gen_app_icon.py`.
  - `Store/feature_graphic.png` 1024×500 (**mới**) — `Tools/Art/gen_feature_graphic.py`, kèm `--check` soát cỡ ảnh/alpha/chiều cao chữ/tương phản ở 320 px. Dùng sprite tướng thật (`panther`, `werewolf`, `lion_king`).
  - `Store/screenshots/{vi,en}/` 8 ảnh 1920×1080 mỗi ngôn ngữ (**mới**) — `Tools/Art/pick_store_screenshots.py`, lấy từ `.utmp/tft-screens/1920x1080/` và tự soát giới hạn của Play.
- **Việc còn lại cho làn VIEW:** `menu` và `splash` **không có trong bộ ảnh nộp**, vì ảnh trong `.utmp/` chụp lúc 23:16 ngày 2026-11-03 — trước khi đổi tên — nên còn in tên cũ. Chạy lại `TftPreviewTests` rồi thêm `menu` vào `SHOTS` của script là xong.
- **Một điểm lệch cần ai đó quyết:** icon là **hiệp sĩ người**, còn tên game và ảnh bìa nói về **thú**. Brief yêu cầu icon và ảnh bìa cùng chủ thể.

# 2026-11-04 — Phím tắt kiểu TFT ở màn chuẩn bị (Claude, VIEW)
- **Phím:** `D` đổi tướng · `F` mua EXP · `E` bán tướng dưới con trỏ · `W` chuyển tướng dưới con trỏ: hàng chờ → ô trống đầu tiên của bàn (`TftMatch.FreeCell`, tầm đánh ≤ 1 vào hàng trước), bàn → ô trống đầu tiên của hàng chờ · `Esc` mở/đóng menu tạm dừng.
- Mọi phím đi cùng đường với nút/kéo-thả (`Execute`, `TftShop.Check*`/`Sell`/`Move`, phát `CommandSucceeded` nên lưu ván và online vẫn đúng). Bị bỏ qua khi: xem hộ người khác, tạm dừng (`CombatPlayer.Paused`), HUD chuẩn bị ẩn, đang gõ vào `InputField`, đang kéo tướng/trang bị (riêng E/W).
- **API mới:** `TftPrepController.SellAt(Location)`, `MoveAcross(Location)`, `static Func<Key,bool> KeyOverride` (test tiêm phím); `UiEntrance.EscapeTaken` / `EscapeConsumedFrame` để Esc của hộp thoại con (cài đặt…) không đồng thời bật/tắt tạm dừng.
- Nút Đổi tướng/Mua EXP có nhãn phím `D`/`F` ở góc trên-trái (ẩn khi `Application.isMobilePlatform`).
- Test: `Game.View.Tests.TftHotkeyTests` (3 test, PlayMode qua `EnterPlayMode`). `Game.View.Tests.asmdef` thêm tham chiếu `Unity.InputSystem`.
- ~~**Lỗi có sẵn:** `TftResponsiveTests.PrepRegionsStayInsideAndDoNotOverlap` fail ở 2048×1536.~~ **Đã hết (kiểm 2026-11-17):** `19f5ffa` thêm `TftMatchHud.ShopBarClearance`. Chạy `TftResponsiveTests` EditMode trên bản sao working tree: 5/5 pass (assembly `Game.View.Tests` chỉ build cho Editor nên dùng `-testPlatform EditMode`, không phải PlayMode – PlayMode báo 0 test).
