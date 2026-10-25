# ROADMAP – Auto-battler prototype (offline)

> **2026-10-25: bản kiểu Super Auto Pets dừng tại đây. Lộ trình mới: `ROADMAP_TFT.md`** (luật: `GAME_DESIGN_TFT.md`, đồ họa: `ART_PROMPTS_PIXEL.md`).

Mục tiêu: bản chơi thử offline, 1 người chơi vs đội hình máy sinh ngẫu nhiên, đủ vòng lặp Mua quân → Xếp đội → Combat → Trừ máu.
Online (Netcode/Lobby) làm SAU, nên mọi logic phải là C# thuần để sau này chạy được trên server.

Mỗi task có nhãn làn:
- **[LOGIC]**: C# thuần trong `Assets/_Game/Scripts/Logic`, không `using UnityEngine`, có EditMode test.
- **[VIEW]**: MonoBehaviour, UI, prefab, scene trong `Assets/_Game/Scripts/View`, `Prefabs`, `Scenes`.
- **[DATA]**: ScriptableObject và asset trong `Assets/_Game/Scripts/Data`, `Assets/_Game/Data`.

Hai agent chạy song song: một agent chỉ làm [LOGIC], agent còn lại làm [VIEW] + [DATA]. Không agent nào sửa thư mục của làn kia.

## Thông số prototype
- 8–10 loại đơn vị, mỗi con có Công, Máu, Tier, 1 kỹ năng. Giá mua 3 vàng, bán được 1 vàng.
- Bàn cờ 5 ô (1 hàng). Shop 3 slot. Reroll 1 vàng. 10 vàng mỗi vòng.
- Người chơi 5 máu, thua 1 vòng −1 máu. Hết máu = thua game.
- Combat kiểu Super Auto Pets: 2 con đứng đầu đánh nhau cùng lúc; con chết thì con sau tiến lên; bên còn quân thắng; hai bên cùng hết = hòa (không trừ máu).

---

## M0 – Khung project
- [x] [DATA] Tạo cấu trúc thư mục như trên, scene `Assets/_Game/Scenes/Game.unity`.
- [x] [LOGIC] Tạo assembly definition `Game.Logic` (không tham chiếu UnityEngine, `noEngineReferences: true`) và `Game.Logic.Tests` (EditMode, NUnit).
- [x] [DATA] Tạo assembly definition `Game.View` tham chiếu `Game.Logic`.

Xong khi: project compile không lỗi, chạy Test Runner thấy 1 test mẫu pass.

## M1 – Mô hình dữ liệu
- [x] [LOGIC] `UnitDef` (id, name, attack, health, tier, abilityId) – class C# thuần.
- [x] [LOGIC] `UnitInstance` (tham chiếu UnitDef, attack/health hiện tại, buff).
- [x] [LOGIC] `PlayerState` (gold, hp, round, `UnitInstance[5] board`, `UnitDef[3] shop`).
- [x] [LOGIC] `IRandom` + `SeededRandom` (System.Random có seed) – mọi ngẫu nhiên đi qua đây.
- [x] [DATA] ScriptableObject `UnitData` có hàm `ToDef()` trả về `UnitDef`; `UnitDatabase` chứa list UnitData.
- [x] [DATA] Tạo 8–10 asset UnitData, sprite tạm = hình vuông màu.

Xong khi: test tạo được PlayerState rỗng; trong editor thấy 8–10 asset đơn vị.

## M2 – Logic cửa hàng
- [x] [LOGIC] `ShopLogic`: `Buy(shopIndex, boardIndex)`, `Sell(boardIndex)`, `Reroll()`, `Swap(a, b)`, `StartRound()` (cộng vàng, reroll miễn phí).
- [x] [LOGIC] Mọi hàm trả về kết quả hợp lệ/không hợp lệ (thiếu vàng, ô đã có quân, ô trống...) – không throw.
- [x] [LOGIC] Test cho từng hàm, kể cả trường hợp lỗi.

Xong khi: tất cả test M2 pass.

## M3 – Giao diện pha chuẩn bị
- [x] [VIEW] Canvas: hàng 5 ô bàn cờ, hàng 3 ô shop, nút Reroll, nút Kết thúc lượt, text Vàng / Máu / Vòng.
- [x] [VIEW] `UnitView` prefab: hình, tên, Công, Máu. *(dựng bằng code `UnitView.Create`, không dùng prefab)*
- [x] [VIEW] `PrepController`: bấm quân shop → bấm ô trống để mua; bấm 2 ô bàn để đổi chỗ; nút Bán khi chọn quân. Chỉ gọi `ShopLogic`, không tự tính toán.

Xong khi: Play mode mua/bán/reroll/đổi chỗ được, số vàng hiển thị đúng.

## M4 – Logic combat
- [x] [LOGIC] `BattleEvent` (loại: Attack, Damage, Die, AbilityTrigger, Buff, BattleEnd + dữ liệu đi kèm).
- [x] [LOGIC] `BattleSimulator.Run(boardA, boardB, IRandom)` → `BattleResult { List<BattleEvent> events, Outcome winner }`. Combat chạy theo từng lượt đánh; danh sách event là bản ghi diễn biến. Không sửa board gốc (clone trước khi đánh).
- [x] [LOGIC] Giới hạn tối đa 200 lượt để tránh vòng lặp vô hạn → hòa.
- [x] [LOGIC] Test: thắng, thua, hòa, bàn trống; cùng seed cho cùng kết quả.

Xong khi: tất cả test M4 pass.

## M5 – Hiển thị combat
- [x] [VIEW] `BattleView`: coroutine đọc lần lượt BattleEvent – quân lao lên, số sát thương bay lên, quân chết biến mất, hàng sau tiến lên.
- [x] [VIEW] Nút tốc độ x1 / x2.

Xong khi: bấm Kết thúc lượt → xem được trận diễn ra từng bước, đúng kết quả của simulator.

## M6 – Vòng lặp trận
- [x] [LOGIC] `OpponentGenerator.Generate(round, IRandom)` – đội hình ngẫu nhiên mạnh dần theo vòng.
- [x] [LOGIC] `GameLoop`: Prep → Battle → áp kết quả (trừ máu) → vòng mới; trạng thái GameOver khi hết máu hoặc thắng 10 vòng.
- [x] [VIEW] Đồng hồ đếm ngược pha chuẩn bị (30 giây, hết giờ tự kết thúc lượt).
- [x] [VIEW] Màn hình kết thúc (thắng/thua, số vòng), nút Chơi lại.

Xong khi: chơi trọn một ván từ vòng 1 đến kết thúc không lỗi.

## M7 – Kỹ năng
- [x] [LOGIC] Hệ thống trigger: OnBattleStart, OnFaint (bị hạ), OnBuy, OnSell. Kỹ năng đăng ký theo `abilityId`.
- [x] [LOGIC] 4–6 kỹ năng mẫu (vd: khi bị hạ +2 công cho con phía sau; khi bắt đầu trận gây 1 sát thương lên con đầu địch; khi bán +1 vàng).
- [x] [LOGIC] Test cho từng kỹ năng.
- [x] [VIEW] Hiệu ứng nhấp nháy/text khi kỹ năng kích hoạt.
- [x] [DATA] Gán kỹ năng cho các UnitData.

Xong khi: kỹ năng kích hoạt đúng và thấy được trên màn hình.

## Art cho prototype — task bổ sung 2026-10-12
- [x] [DATA] Hoàn thiện 22 PNG trong `ART_ORDER.md`, kèm `.meta`, gán vào UnitData/UiSkin, cấu hình 9-slice và kiểm tra import.
- [x] [VIEW] Chỉnh màu chữ chi tiết màn hình kết thúc để đọc rõ trên panel sáng.

## UI và ngôn ngữ — task bổ sung 2026-10-12
- [x] [VIEW] Làm mới HUD, thẻ quân, shop, panel kỹ năng, thanh thao tác và màn kết thúc; dùng font Noto Sans hỗ trợ dấu tiếng Việt.
- [x] [VIEW] Thêm lựa chọn Tiếng Việt / English, lưu bằng PlayerPrefs, cập nhật ngay tên quân/đồ ăn/kỹ năng/thông báo trong ván.
- [x] [VIEW] Kiểm tra ngôn ngữ, trạng thái UI và độ vừa của chữ bằng test; render các màn bằng Unity và kiểm tra nhiều tỷ lệ màn hình.

## M8 – Chơi thử
- [ ] Tự chơi ~10 ván, ghi đơn vị quá mạnh/yếu vào `PLAYTEST.md`, chỉnh số trong UnitData.

## Thêm ngoài roadmap (đã làm)
- [x] [LOGIC] Gộp quân trùng → lên cấp (Lv2 ở 2 exp, Lv3 ở 5 exp), kỹ năng nhân theo cấp; máy có quân cấp cao ở vòng sau.
- [x] [LOGIC] Đóng băng ô shop (giữ qua reroll / vòng mới).
- [x] [VIEW] Hiện Lv + exp, nút Đóng băng, highlight ô mua/gộp được, hiệu ứng "LÊN CẤP!".
- [x] [DATA] `ArtAutoImporter`: thả PNG vào `Assets/_Game/Art/` là tự thành Sprite + tự gán theo tên file.
- [x] [VIEW] Bố cục dọc cho điện thoại (`ScreenLayout.Portrait`, canvas 900×1600): chốt hướng lúc mở game; màn lệch hướng (web) thì xoay UI 90°.
- [x] [VIEW] Hướng dẫn tương tác `TutorialView` ở ván với máy đầu tiên (11 bước, dừng đồng hồ, bỏ qua được, bật lại trong Cách chơi).

## Online – chế độ duy nhất (2026-10-13)
- [x] [LOGIC] `Match` 4 người, kho quân chung kiểu TFT, ghép cặp + bóng, loại & xếp hạng; `IShopActions`.
- [x] [LOGIC] Server .NET WebSocket (phòng, tìm trận nhanh, bot lấp chỗ, đồng hồ), giao thức `Game.Net`, phiên client `Game.Online`.
- [x] [LOGIC] Kiểm tra: 4 client giả chơi hết ván, 0 lệch kết quả; test JsonUtility ↔ System.Text.Json trong Unity.
- [x] [VIEW] T9 trong `CODEX_TASKS.md`: màn bắt đầu, phòng chờ, prep online, bảng 4 người, battle online, kết thúc.
- [ ] Deploy server lên VPS (wss://).
- [x] [VIEW] Chơi với máy song song với online: nút "Chơi với máy" ở màn bắt đầu, `LocalMatchSession` chạy `Match` 4 người (bạn + 3 bot) ngay trên máy, không cần server; màn kết quả có nút Quay lại.
- [x] [LOGIC] Rank/MMR + lịch sử trận: `Rating` (Elo nhiều người), `ProfileStore` (JSON), tin `get_profile`/`get_leaderboard`, `/leaderboard`, `/history`, `OnlineSession.RequestProfile/RequestLeaderboard`.
- [x] [VIEW] Rank UI: `LeaderboardView`, nút "Xếp hạng", dòng điểm ở màn kết quả.
- [x] [VIEW] T10: phòng riêng (mã, chủ phòng bắt đầu), lớp phủ kết nối lại, xem trận khi bị loại, thanh âm lượng, `Feel.MatchFound/Tick`.
- [x] [VIEW] T11: thẻ quân trong trận có nền, ẩn tên khi hai con đầu va nhau, HUD chiến thắng một kiểu.
- [x] [VIEW] Chơi với máy đọc `Data/Balance/balance.json` (cùng chỉ số/kỹ năng/kinh tế với online); mô tả kỹ năng format theo `Value/Count` của bản cân bằng đang áp.
- [ ] [DATA] Duyệt + Import `Tools/Balance/configs/v3-search.json` (Game ▸ Balance ▸ Import).

## Sau prototype (chưa làm)
- Online: Netcode for GameObjects + Lobby/Matchmaker, phòng 4 người, server chạy ShopLogic + BattleSimulator.
- Cửa hàng chung real-time, phá đám đối thủ (USP).
- Replay/Spectator dựa trên combat tất định.

## CODEX T1–T7 — VIEW + DATA (2026-10-12)
- [x] [VIEW] T1: Localization roster 32 quân và 30 kỹ năng Việt / Anh.
- [x] [VIEW] T2: Summon, nhãn Con giáp và kỹ năng đầu lượt.
- [x] [VIEW] T3: Animation chuẩn bị, chỉ số và HUD.
- [x] [VIEW] T4: Kéo thả mua / ăn / xếp quân / bán.
- [x] [VIEW] T5: Animation combat và tốc độ x1 / x2.
- [x] [VIEW] T6: Cảnh 2.5D bằng uGUI: bóng, parallax và phối cảnh.
- [x] [VIEW] T7: ART_ORDER cho 23 quân, 2 token và 4 đồ ăn.

## Auto-balance (thiết kế: `BALANCE_AI.md`, 2026-10-13)
- [x] [LOGIC] B0: `Ability.Value/Count` chỉnh được, `Economy` (ShopLogic/Match/GameSettings), `IAgent` + `MatchPlayer.Agent`.
- [x] [DATA] B1: Unity menu Game ▸ Balance ▸ Export/Import config: UnitData + `Data/Balance/balance.json` ↔ config BalanceSim, xem trước thay đổi, Undo (làm bởi làn LOGIC theo yêu cầu, chỉ thêm file Editor mới).
- [x] [LOGIC] B2: `Tools/Balance/BalanceSim` – chạy `Match` 4 người headless, CRN, xuất `games.jsonl` + `summary.md` (4000 ván ≈ 1 giây).
- [x] [LOGIC] B3: Metrics Python – win rate + Wilson CI, Bradley–Terry L2 (Elo theo tier, Lv1 + mỗi cấp, theo dải vòng, SE cluster theo ván), meta health, `report.md/json`.
- [x] [LOGIC] B4: `SearchAgent` + `GhostPool` (đánh thử với bóng); sim `--agents search` tự gom bóng + tự đấu. Mạnh hơn bot cũ: hạng 2.01 vs 2.99.
- [x] [LOGIC] B5: `BalanceSim autobalance` – chỉnh ±1 theo quân lệch nhất, CRN, giữ nếu hàm lỗi giảm; báo quân cần sửa thiết kế.
- [x] [LOGIC] B6: Surrogate LightGBM (AUC 0.82 vs BT 0.66) + SHAP: giá trị quân, ô ưa thích, combo/khắc chế qua SHAP interaction, kiểm chứng bằng phần dư BT.
- [x] [LOGIC] B7: LLM Advisor (Claude Opus 5.5 + tool: số liệu, mã kỹ năng, trận ví dụ, sim CRN, ghi đề xuất) → `proposals/<run>.md`, config gộp + kiểm định holdout. Chưa chạy phiên thật (máy chưa có API key).
- [x] [LOGIC] B8: RL agent (MaskablePPO self-play) + `BalanceSim serve`; `RlAgent` ONNX (`rl:` / `rls:`), model `Tools/Balance/models/rl-v2.onnx`.
- [x] [LOGIC] B9: CMA-ES/TPE + surrogate lọc trước, kiểm định nhiều seed, đồng tiến hoá (v3-coevo bị bác). Kết quả `configs/v3-search.json` – chờ duyệt + Import.
- [x] B10: Remote config tự host (server gửi bản cân bằng khi vào phòng, client áp trước khi mô phỏng; A/B theo phòng; `/admin/balance/reload`) + telemetry `games-*.jsonl` cùng schema sim + `balance.telemetry collect/compare` (Elo thật vs sim, ước lượng kết hợp, cờ lệch). Thay Unity Remote Config theo quyết định 2026-10-13.

## Visual polish — task bổ sung 2026-10-13
- [x] [VIEW] Tối ưu thẻ quân/chỉ số, viền chọn và đóng băng, bóng panel, nút 9-slice, bảng người chơi và nền giữ tỷ lệ. Sửa nhãn HUD/ngôn ngữ khi canvas thu nhỏ; kiểm tra render Việt/Anh ở 1920×1080, 1280×800, 1024×768 và 2560×1080.

## Visual polish 2 — 2026-10-20
- [x] [VIEW] Menu: hàng quân điểm nhấn, nút chính lớn (Chơi với máy / Tìm trận), nút phụ một hàng, địa chỉ server thu nhỏ.
- [x] [VIEW] Chuẩn bị: nhãn trên viên nền tối (`Ui.Plate`), ô trống trong suốt, chip màu bậc T1–T6, lỗi hiện trong thanh dưới, panel thông tin không lặp hướng dẫn.
- [x] [VIEW] Trận: hàng quân đứng trên bãi cỏ, tên đội dưới hàng quân, băng-rôn đổi màu thắng/thua/hòa, số sát thương viền đậm trên ảnh quân.
- [x] [VIEW] Kết quả: nền ảnh, huy chương vàng/bạc/đồng/xám theo hạng, sao bay khi về nhất.
- [x] [DATA] Art 25 quân + 4 đồ ăn bằng ChatGPT theo `ART_PROMPTS_CHATGPT.md`.

## Khung UI và thông tin quân — 2026-10-20
- [x] [VIEW] Thay khung giấy trắng ở thanh dưới, dải người chơi và bộ chọn ngôn ngữ bằng nền gỗ sẫm, chữ sáng.
- [x] [VIEW] Thông tin quân/đồ ăn hiện trong bong bóng cạnh ô đang chọn, tự tránh mép màn và không chặn mua/kéo thả.

## Nền sân làng — 2026-10-20
- [x] [DATA/VIEW] Đổi nền chuẩn bị/giao chiến sang sân chợ/sân đình Việt, màu dịu và khoảng đất trống; có ảnh riêng cho màn ngang/dọc, dùng đồng bộ ở menu và kết quả.

## UI rõ theo ảnh tham chiếu — 2026-10-20
- [x] [VIEW] Sân màu phẳng, đường riêng cho bàn/shop, ô đá sáng, căn thẳng hàng bàn với shop; HUD/dải người chơi gọn, nút hành động tách hai góc dưới, giảm nhãn lặp và giữ bong bóng thông tin khi chọn.

## Bổ sung chi tiết mỹ thuật UI — 2026-10-20
- [x] [DATA/VIEW] Nền sân làng minh hoạ nhiều lớp ngang/dọc, đường đất có mép cỏ/sỏi, đá vẽ có vết nứt/rêu, biển gỗ có vân/đinh và nút viền nổi; giữ bố cục hàng quân rõ ràng.
