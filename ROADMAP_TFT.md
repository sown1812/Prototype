# ROADMAP v2 – auto-battler kiểu TFT, pixel 2D (2026-10-25) · trọng tâm từ 2026-11-12: bộ công cụ tự cân bằng (M11)

Thay `Docs/legacy-sap/ROADMAP.md` (bản kiểu Super Auto Pets, đã xong). Luật và số liệu: `GAME_DESIGN_TFT.md`. Đồ họa: `ART_PROMPTS_PIXEL.md`.
Quy tắc làn vẫn theo `AGENTS.md`; thêm hai nhãn **[ART]** (người dùng + ChatGPT) và **[STORE]** (người dùng, Google Play Console).

**Giao diện:** kế hoạch chi tiết hiện hành là `UI_ROADMAP.md` (U0–U7), mở rộng và thay cho mục C9 của `CODEX_TASKS_TFT.md`. Trạng thái UI đọc ở đó, không đọc ở C9.

Lịch theo phiếu giao nhiệm vụ: tuần 1 bắt đầu **23/09/2026**, hạn cuối **12/01/2027**. Hiện tại là **tuần 8** (11/11–17/11).

| Tuần | Ngày | Tuần | Ngày |
|---|---|---|---|
| 5 | 21/10–27/10 | 11 | 02/12–08/12 |
| 6 | 28/10–03/11 | 12 | 09/12–15/12 |
| 7 | 04/11–10/11 | 13 | 16/12–22/12 |
| 8 | 11/11–17/11 | 14 | 23/12–29/12 |
| 9 | 18/11–24/11 | 15 | 30/12–05/01 |
| 10 | 25/11–01/12 | 16 | 06/01–12/01 |


> **Trọng tâm (chốt lại 2026-11-12, bản 2): bộ công cụ tự cân bằng dùng chung cho nhiều game – mục M11 và `AUTO_BALANCE.md`.**
> Lõi đồ án là **tự cân bằng**, không phải AI điều khiển tướng: M7 dừng phát triển. Công cụ (BalanceKit) không gắn với game nào,
> mỗi game nối vào qua adapter; tính tổng quát chứng minh trên Pixel Beast Tactics + game Toy có đáp án (3 cấu hình). Không làm game thật thứ hai.
> Game TFT, online (M8) và UI là môi trường thử nghiệm / phần phụ. Thứ tự ưu tiên tới hạn nộp:
> M11 G0→G8 › M9 kênh thử kín Google Play (trước 09/12) › M10 báo cáo › phần còn lại của UI.
> Đổi trọng tâm cần thầy hướng dẫn đồng ý (tên đề tài trên phiếu giao nhiệm vụ vẫn là bản cũ).

> **Ưu tiên (2026-10-26, trước khi đổi trọng tâm): làm xong bản chơi offline với máy trước** (M6 C9, cân bằng, M7/M10 thí nghiệm AI). Phần online còn lại (M8 deploy, C7) tạm dừng tới khi offline xong.

**Test:** chỉ viết cho luật lõi (cửa hàng, nâng sao, tộc/hệ, trang bị, giao tranh tất định), thuật toán AI và lõi BalanceKit (đo, kiểm định, tối ưu, hợp đồng adapter). Không viết test cho từng getter.

---

## M0 – Chuẩn bị (tuần 5)
- [x] Commit phần việc đang dở trên `main`, tạo nhánh `tft`; mọi task dưới đây làm trên `tft`, ghép về `main` khi M6 chơi được.
- [ ] [ART] Bắt đầu order ChatGPT nhóm A1 (8 tướng giá 1) theo `ART_PROMPTS_PIXEL.md`, lưu ảnh gốc vào `ArtRaw/`.
- [x] [LOGIC] `Tools/Art/pixelize.py` (Python + Pillow): ảnh gốc ChatGPT → tách nền (trong suốt/trắng/caro), cắt theo alpha, thu nhỏ về lưới pixel đích (48×48, 32×32…), ép về bảng màu Endesga 32, alpha nhị phân, xuất vào `Assets/_Game/Art/Pixel/<nhóm>/`; `--preview` ghép bảng soát. Đã thêm `ArtRaw/` vào `.gitignore`.
- [x] Sửa `AGENTS.md`: lộ trình trỏ sang file này; làn LOGIC được sửa `Tools/Art/`; test chỉ cho luật lõi và AI.

## M1 – Lưới lục giác và mô hình dữ liệu (tuần 6)
- [x] [LOGIC] `Cell` (offset odd-r + axial `Q`): 6 láng giềng theo thứ tự cố định, khoảng cách, `ForSide` đổi toạ độ phe B. Ô trong bán kính / đường thẳng để M4 làm khi cần.
- [x] [LOGIC] `HexPathfinder.TryNextStep(from, isGoal, isBlocked, out step)` – BFS (mọi bước cùng chi phí) trên bàn 7×8, tất định.
- [x] [LOGIC] `ChampionDef`, `TraitDef`, `ItemDef`, `CreepDef`, `ChampionInstance` (sao, trang bị, chỉ số hiển thị); `TftCatalog.Default` là nguồn số liệu duy nhất cho 30 tướng / 12 tộc/hệ / 20 trang bị / 3 quái + `Combine` ghép đồ.
- [x] [LOGIC] `TftRules` (hằng số, bảng EXP, kho, tỉ lệ shop, hệ số sao), `TftPlayer`, `Location`.
- [x] [DATA] `ChampionData`/`TraitData`/`ItemData`/`CreepData` (id + sprite, số liệu đọc từ `TftCatalog`) + database – task C1 của Codex.
- [x] [LOGIC] Test: toạ độ/láng giềng/khoảng cách, tìm đường (vòng tường, không có đường), danh mục (30 tướng 8/7/6/5/4, mỗi tộc/hệ 5 tướng, 15 công thức ghép), tỉ lệ shop. 10/10 pass trong Unity 6000.3.21f1.

## M2 – Cửa hàng, kinh tế, nâng sao (tuần 6–7)
- [x] [LOGIC] `ChampionPool` dùng chung phòng (29/22/18/12/10 bản; tướng đang bày cũng bị rút khỏi kho), bảng tỉ lệ theo cấp, cửa hàng 5 ô, đổi tướng, khoá. `UidSource` cấp Uid.
- [x] [LOGIC] `TftShop`: mua vào hàng chờ, bán (hoàn tiền theo sao, trả trang bị), mua EXP, lên cấp, xếp/đổi chỗ sân ↔ hàng chờ, giới hạn số tướng theo cấp, lắp + tự ghép trang bị (M3 dùng tiếp).
- [x] [LOGIC] Tự gộp sao 3 → 2★ → 3★ trên cả sân + hàng chờ (giữ con trên sân, gom trang bị); cho mua khi hàng chờ đầy nếu tạo ra gộp.
- [x] [LOGIC] `TftEconomy`: thu nhập (cơ bản, lãi, chuỗi, thắng PvP), giá bán; `TftShop.StartRound(income)` cộng vàng + 2 EXP + làm mới cửa hàng.
- [x] [LOGIC] Mọi thao tác trả `ShopResult` (`ShopError`), không throw.
- [x] [LOGIC] Test: kho + tỉ lệ cấp 1, mua, gộp 2★/3★ (cả lúc đầy hàng chờ), bán, giới hạn sân, ghép đồ, kinh tế, đổi tướng. Unity 20/20 pass.

## M3 – Tộc/hệ và trang bị (tuần 7)
- [x] [LOGIC] Đếm tộc/hệ theo tướng **khác nhau** trên sân, mốc kích hoạt, mốc kế tiếp (`TraitCounter`, `TraitStatus`).
- [x] [LOGIC] Hiệu ứng 12 tộc/hệ áp vào giao tranh (`Combat/TraitEffects.cs`): máu/giáp/kháng phép/AP/tốc đánh, hồi máu, khiên Người Lùn, Tử Linh trừ giáp địch, Xạ Thủ cộng dồn, Sát Thủ nhảy ra sau + chí mạng, Trợ Thủ hồi năng lượng.
- [x] [LOGIC] Trang bị: lắp (tối đa 3), tự ghép 2 thành phần, chỉ số cộng dồn (trong `TftShop.Equip`, M2).
- [x] [LOGIC] 14 hiệu ứng trang bị qua móc `OnBattleStart / OnAttackHit / OnDamaged / OnCast` + mỗi giây (`ItemEffects`); `origin_gem` chỉ có chỉ số.
- [x] [LOGIC] Test: đếm tộc/hệ trùng tướng, ghép đồ, khiên Người Lùn, máu Vương Quốc, Bùa Hộ Mệnh.

## M4 – Engine giao tranh (tuần 7–9)
- [x] [LOGIC] `CombatSimulator.Run(teamA, teamB, brainA, brainB, IRandom, recordEvents)` → `CombatResult` (sự kiện, phe thắng, số tướng và số sao còn sống). Tick 50 ms, số nguyên, không sửa dữ liệu gốc; `CombatSetup.FromBoard(player)` / `Add(creep, cell)`.
- [x] [LOGIC] Trạng thái tướng: rảnh / đi / vung đòn / niệm phép / choáng; hồi đòn theo tốc đánh; đạn bay theo khoảng cách; chiếm ô đích ngay khi bắt đầu đi.
- [x] [LOGIC] Sát thương vật lý/phép/chuẩn, giáp/kháng phép, chí mạng, khiên, choáng, khiêu khích, thiêu đốt, hồi máu, hút máu; năng lượng. Hiệp phụ: sau 30 giây sát thương +25% mỗi giây, hồi máu giảm nửa.
- [x] [LOGIC] 30 kỹ năng (3 mức theo sao) trong `AbilityBook`; mỗi kỹ năng có `AbilityTargeting` (đơn, vùng, hàng, máu thấp nhất, xa nhất, đông nhất, đồng minh thấp máu, bản thân) để AI dùng.
- [x] [LOGIC] `IUnitBrain` + `RuleBrain` (L0); thứ tự hành động xen kẽ hai phe, thứ tự hướng xoay theo phe → trận gương công bằng.
- [x] [LOGIC] Nhật ký sự kiện cho View: Spawn, Move, Attack, Projectile, Damage, Heal, Shield, Mana, Cast, StatusOn, Death, End.
- [x] [LOGIC] Test: cùng seed → cùng nhật ký; không hai tướng chung ô (20 seed); trận luôn kết thúc; 3★ thắng 1★; cả 30 kỹ năng đều được dùng. Unity 28/28 pass.
- [x] [LOGIC] Đo (8v8, 2★, đội ngẫu nhiên gương, RuleBrain): ~4.600 trận/giây/nhân (mục tiêu 100); phe A 47–49% / B 48–52%, hoà 2–3%, trận trung bình ~20 giây. Chỉ số gốc giảm máu ×0.7, tăng công ×1.35 để đạt độ dài này.

## M5 – Ván đấu 8 người và bot (tuần 8–9)
- [x] [LOGIC] `TftMatch`: các pha, vòng PvE (quái + rơi đồ), ghép cặp 8 người (tránh lặp, bóng khi lẻ), sát thương khi thua, loại và xếp hạng, trả tướng về kho.
- [x] [LOGIC] `TftBot` heuristic (đội hình theo tộc/hệ, đường cong cấp, giữ lãi, gộp đồ cho tướng chủ lực, xếp tank trước/ranged sau), 3 mức khó. Đo 2000 ván mixed: top-4 Hard 61.5% · Normal 57.2% · Easy 24.2%.
- [x] [LOGIC] `BalanceSim run` chuyển sang ván 8 bot: tỉ lệ top-4 theo tướng/tộc/hệ, độ dài ván, số trận hoà. Bỏ autobalance khỏi quy trình. ~170 ván/giây, ván TB 26.6 vòng, hoà 0.3% (`Tools/Balance/reports/tft-m5-normal.md`).
- [x] [LOGIC] Ghi `HANDOFF.md`: API `TftMatch`, `TftShop`, sự kiện giao tranh cho làn VIEW. Test: 4 test ván đấu, dotnet 134/134 pass.

## M6 – Giao diện pixel 2D (tuần 8–11)
- [x] [VIEW/ART] Tách scenery thành component: 12 sprite 128px độc lập; sân và menu ghép tile/props qua `TftScenery`, không dùng nền nguyên khối. Chi tiết `SCENERY_COMPONENTS.md`; chờ duyệt Play Mode.
- [x] [VIEW] Hỗ trợ import art mật độ cao nguyên ×2/×3/×4: tự tăng PPU và nine-slice theo kích thước ảnh nguồn, giữ nguyên kích thước hiển thị.
- [x] [ART/LOGIC] Xuất art HD ×2 theo yêu cầu 27/10: 184 ảnh, tướng 96px, icon 48–64px, nền 1920×1080; thêm tinh chỉnh contour, mắt, đường ghép giáp, nếp áo và vật liệu trong `Tools/Art/pixelgen/detail.py`; PPU/nine-slice giữ kích thước hiển thị.
- [x] [VIEW] Scene mới `Tft.unity`, màn ngang, Pixel Perfect Camera tham chiếu 960×540; import art pixel (Point, không nén, PPU 48), sửa `ArtAutoImporter` cho thư mục `Art/Pixel/`.
- [x] [VIEW] Vẽ bàn lục giác 7×8 + hàng chờ 9; tướng địch ở nửa trên, lật ngang.
- [x] [VIEW] Kéo thả (chuột + chạm): hàng chờ ↔ sân, kéo lên cửa hàng để bán, kéo trang bị lên tướng.
- [x] [VIEW] Thanh cửa hàng 5 thẻ (khung màu theo giá, icon tộc/hệ), nút đổi tướng / mua EXP / khoá, vàng–cấp–EXP.
- [x] [VIEW] Bảng tộc/hệ (số đang có / mốc), hàng trang bị, bảng thông tin tướng/trang bị/tộc khi chạm giữ.
- [x] [VIEW] Danh sách 8 người chơi (máu, hạng), đồng hồ pha, xem bàn người khác khi bấm tên (nếu kịp).
- [x] [VIEW] Phát lại giao tranh từ nhật ký: đi từng ô, lao đánh + đổi sprite đánh, đạn, số sát thương, thanh máu/năng lượng, nháy khi dùng kỹ năng, choáng, chết; tốc độ ×1/×2.
- [x] [VIEW] Animation bằng code (`Feel`): nhún khi đứng, nảy khi đi, nháy trắng khi trúng đòn.
- [x] [VIEW] Menu, chơi với máy (chọn mức AI), kết quả hạng 1–8, cài đặt âm lượng, tiếng Việt/Anh.
- [x] [VIEW] C9.6 nghiệm thu: sửa guid 33 ký tự làm `Game.View` không biên dịch được (từ `f80cfc3`); `TftPreviewTests` chụp 48 ảnh (8 trạng thái × 3 kích thước × VI/EN) vào `.utmp/tft-screens/`; `PrepRegionsStayInsideAndDoNotOverlap` khoá bố cục prep; sửa thẻ cửa hàng đè chữ, nút Mua EXP đè Khoá và tràn thanh, số vàng đè dòng lãi; bỏ id thô trên UI bằng `Localization.AbilityName`. `Game.View.Tests` 54/55 (1 fail có sẵn ở `OnlineFlowTests`, đã xác nhận fail cả ở `HEAD`). Còn lại: tự chơi hết một ván bằng tay để soát Console.
- [ ] [VIEW] **C9 – Hoàn thiện giao diện** (ưu tiên trước online): sửa lỗi trạng thái giữa các pha, hình tạm đọc được khi chưa có art, thay toàn bộ `OnGUI` bằng uGUI, chỉnh màn chuẩn bị/giao tranh/kết quả, nghiệm thu bằng ảnh render 3 kích thước × 2 ngôn ngữ – chi tiết `CODEX_TASKS_TFT.md` mục C9.
- [x] [LOGIC] Cân bằng offline lượt 1 (5000 ván 8 bot): tộc/hệ mốc 4 từ 39–80% về 51–63% top-4, mốc 2 trong 47–58%; chỉnh số Tử Linh/Hộ Vệ/Sát Thủ/Người Lùn/Rừng Thiêng/Thú Nhân/Đấu Sĩ và kỹ năng 9 tướng lệch (`Tools/Balance/reports/tft-balance-v1.md`).
- [x] [LOGIC] Cân bằng lượt 2 với 8 bot Khó (2000 ván, có đội 3★): nâng Sát Thủ 2 / Người Lùn 2 / Thú Nhân 4 / Báo Đen / Pháp Sư Thú, giảm nhẹ Hộ Vệ 4 / Trợ Thủ 4 / Đại Tư Tế Rừng. Tộc/hệ thấp nhất 38,6% → 42,3%, Thú Nhân 4 41,6% → 49,2%; tướng 5 vàng 76–80% (lệch do cách đo: đội cuối ván mạnh hay có tướng đắt) – `tft-balance-v2-hard.md`.
- [x] [LOGIC] Số kỹ năng / tộc-hệ / hiệu ứng trang bị thành bảng `AbilityNumbers` / `TraitNumbers` / `ItemNumbers` (`EffectNumbers.cs`) – nguồn duy nhất cho engine và mô tả UI (C9.3 bubble, bảng tộc/hệ); mô phỏng cùng seed giống hệt trước khi tách.
- [x] [LOGIC] Tách 3 mức khó bot: Khó soi bàn đối thủ (thử phương án đội hình bằng mô phỏng), Dễ bớt lỗi lên cấp sớm. Ghế bot Thường giữa 7 bot Dễ / Thường / Khó vào top-4 75,7% / 50% / 30,7% (trước: 89,6% / 50% / 43,3%).
- [x] [LOGIC] Avatar + tên bot cố định cho ván offline: `TftRules.Avatars`, `TftPlayer.AvatarId`, `TftMatchSettings.PlayerName/PlayerAvatar` (bot không còn "Bot 2").
- [x] [LOGIC] API truy vấn cho UI: `TftShop.Check*`, `SellValue`, `PreviewCombine`, `WouldStarUp` (không đổi trạng thái; thao tác thật dùng lại cùng hàm kiểm tra) + test.
- [ ] [ART] Order ChatGPT nhóm H (khung + icon giao diện bổ sung) và I (ô sáng kéo thả, nền menu) trước tuần 8 theo `ART_PROMPTS_PIXEL.md`.
- [ ] [ART] Order nhóm J (15 hiệu ứng kỹ năng) và K (8 avatar người chơi) trong tuần 9.
- [ ] [ART] Nhóm M – 30 icon kỹ năng cho bảng thông tin tướng (nếu kịp, tuần 10).

## M7 – AI tướng (tuần 9–13) – *đóng băng từ 2026-11-12: không phải lõi đồ án, không làm thêm việc nào. Adapter TFT dùng bot Dễ/Thường/Khó + L1 cố định làm chính sách chơi thử (`AUTO_BALANCE.md` §6)*
- [x] [LOGIC] `UtilityBrain` (L1): cây hành vi nhỏ chọn chế độ + chấm điểm mục tiêu/ô đứng theo vai trò; trọng số theo vai trò trong data. Thắng L0 58.1% (Wilson 54.7–61.5%), Elo +57, 15 µs/quyết định; số hạng quyết định là ưu tiên hạ gục (sát thương/giây ÷ máu hiệu dụng).
- [x] [LOGIC] L1 dùng **Behavior Tree tường minh** như phiếu giao nhiệm vụ yêu cầu (Nội dung 4, tuần 9): tập nút `BtSelector` / `BtSequence` / `BtInverter` / `BtGuard` / `BtCondition` / `BtAction` trong `Combat/BehaviorTree.cs`, mỗi vai trò một cây (`UtilityBrain.TreeFor`), `Describe()` in cây cho báo cáo. Utility AI giữ nguyên vai trò chấm điểm mục tiêu/ô. Đã chứng minh **không đổi hành vi**: 1200 trận (275.292 event, L1vL0 / L0vL1 / L1vL1, đội 1–8 tướng, sao 1–3) cho nhật ký giống hệt bản trước khi tách nút → mọi số đo L1/L2 cũ còn giá trị.
- [x] [LOGIC] Khoá tính tối ưu của tìm đường: phiếu ghi "A* trên lưới lục giác", bàn chi phí đều nên BFS = A* heuristic 0; `Pathfinder_StepLiesOnAShortestPath_SameAsAStar` so trực tiếp với một A* tham chiếu trên 400 bàn ngẫu nhiên (có cả bàn bị chặn hẳn).
- [x] [LOGIC] `BalanceSim combat-eval`: chạy brain A vs B trên bộ đề ~200 cặp đội hình, đánh đối xứng; xuất `report.md` (tỉ lệ thắng + Wilson CI, Elo, µs/quyết định, độ dài trận). Bản đã chạy: `Tools/Balance/reports/combat-eval-rule-utility.md`.
- [x] [LOGIC] `BalanceSim combat-serve` + `py/combat/env.py`: môi trường học tăng cường nhiều tướng, quan sát/mask/thưởng theo `GAME_DESIGN_TFT.md` mục 7. Mỗi env một luồng trận, ~10.000 bước/giây khi huấn luyện; trả kèm hành động UtilityBrain để học bắt chước.
- [x] [LOGIC] Huấn luyện PPO chia sẻ tham số, giáo trình 1v1 → 3v3 → đủ đội, đối thủ L0/L1/checkpoint cũ; lưu đường cong học vào `Tools/Balance/runs/combat-*` (bản commit: `Tools/Balance/reports/combat-curves/`). PPO từ số 0 kẹt dưới L0 (38.6%); khởi tạo bằng học bắt chước L1 + DAgger rồi PPO tinh chỉnh → L2 ngang L1 (51.6% trước L1, 54.7% trước L0, bộ đề kiểm lại) – chi tiết `Tools/Balance/reports/combat-l2.md`.
- [x] [LOGIC/VIEW] L2 v7 (2026-10-26): học trên đội hình thật từ ván bot (`--real-share`) + thưởng theo số sao còn sống (`--margin`, đúng cách game trừ máu); chọn model theo ván 8 người (`ai-experiments --only full`). Ghế L2 top-4 66% (v5) → 77,6%, ngang L1; thắng L1 59%. Model v7 đã được chép vào `Assets/_Game/Data/Tft/combat-l2.json`, giữ nguyên GUID scene.
- [x] [LOGIC] L2 v5 (2026-10-26): sửa tầm nhìn phần thưởng (γ 0.99 → 0.998), đối thủ chủ yếu L1, cỡ đội 2–8 và sao 1–3 khi học, 20M bước → thắng L1 59.4% (trước là 55%), Elo 1092 (`Tools/Balance/reports/combat-l2.md`). Cần VIEW chép `models/combat-l2.json` vào `Assets/_Game/Data/Tft/`.
- [x] [LOGIC] `RlBrain` (L2): đọc trọng số JSON, forward MLP bằng C# thuần; so khớp với ONNX trên 1000 quan sát ngẫu nhiên. Lệch logit ≤ 6.7e-6, cùng hành động 1000/1000 (`BalanceSim rl-check`). Model: `Tools/Balance/models/combat-l2.json`.
- [x] [LOGIC] Ghi `HANDOFF.md`: cách chọn brain cho từng phe, sự kiện `Decision` (tuỳ chọn) để View vẽ đường nhắm khi demo.
- [x] [VIEW] Lớp phủ debug: vẽ đường từ tướng tới mục tiêu, nhãn chế độ (dùng cho video demo và báo cáo).

## M8 – Online 8 người (tuần 10–12)
- [x] [LOGIC] Giao thức v2 (`Game.Net/TftProtocol.cs`, endpoint `/tft`, chạy song song `/ws` bản SAP): sân lục giác, hàng chờ, trang bị, EXP, nhật ký giao tranh dạng mảng số phẳng (~22 KB/trận); `TftNet.ToResult/ToSetup/ToPlayer` dựng lại đối tượng Logic cho View.
- [x] [LOGIC] Server: `TftRoom` 8 người dùng `TftMatch`, server mô phỏng và gửi nhật ký; kết nối lại bằng token, xem trận khi bị loại, Elo (rank TFT lưu riêng), chống spam, phòng riêng bằng mã, telemetry `tft-games-*.jsonl`; brain cấu hình `--tft-brain` (RL đọc `combat-l2.json`).
- [x] [LOGIC] `TestClient tft*`: 8 người giả chơi hết ván (~2000 thao tác, 0 bị từ chối, 0 lỗi, mọi trận giải mã đúng); rớt mạng/vào lại, phòng riêng, brain RL đều pass. 4 phòng × 8 người song song (ván dồn nhanh, ~44 giây): 6,4 giây CPU server ≈ 1,6 giây CPU mỗi ván – với ván thật (~25 phút) tải không đáng kể.
- [ ] [VIEW] Màn tìm trận/phòng riêng 8 người, kết quả hạng 1–8 + điểm. *(tạm dừng – sau offline)*
- [ ] [LOGIC] Deploy server có `wss://` (VPS hoặc Render). *(tạm dừng – sau offline)*

## M9 – Android và Google Play (tuần 11–13)
> **2026-11-03: giữ lại phần Google Play** (huỷ quyết định bỏ ngày 2026-10-25). Đường tới hạn: kênh thử kín
> phải bật trước **09/12** và giữ liên tục 14 ngày, nên mọi việc [STORE] phải xong trong tuần 7–11.
> Hồ sơ đã soạn: `Store/privacy/`, `Docs/store/data-safety.md`, `Docs/store/listing-vi.md`, `listing-en.md`.

- [ ] [VIEW] Build Android APK/AAB (IL2CPP, ARM64), khoá màn ngang, vùng an toàn, chạm/kéo thả mượt, 60 fps trên máy tầm trung.
- [x] [ART] Order nhóm L: `app_icon.png` (512 × 512, `Store/app_icon.png`) làm icon cho bản APK. Sinh lại: `python Tools/Art/gen_app_icon.py`.
- [ ] [STORE] Đặt tên gói **`com.sonnn.pixelbeasttactics`** (`ProjectSettings` chưa có khoá `Android`, `productName` vẫn là `Prototype` – xem `HANDOFF.md` 2026-11-03), keystore + Play App Signing. **Tên gói vĩnh viễn sau lần upload đầu.**
- [ ] [STORE] Trang chính sách quyền riêng tư (GitHub Pages) – bắt buộc vì có chơi online và telemetry.
- [ ] [STORE] Khai báo An toàn dữ liệu, phân loại nội dung (IARC), đối tượng 13+.
- [x] [STORE] Trang cửa hàng: icon `Store/app_icon.png`, ảnh bìa `Store/feature_graphic.png` (`Tools/Art/gen_feature_graphic.py`), 8 ảnh chụp mỗi ngôn ngữ ở `Store/screenshots/{vi,en}/` (`Tools/Art/pick_store_screenshots.py`), mô tả ngắn/dài Việt + Anh ở `Docs/store/listing-*.md`. Tên chốt: **Pixel Beast Tactics**. *(Còn: chụp lại màn chính sau khi đổi tên.)*
- [ ] [STORE] **Đưa lên kênh thử kín trước 09/12**, mời ≥ 12 người thử, giữ liên tục 14 ngày.
- [ ] [STORE] Khoảng 23/12: xin phát hành chính thức; xử lý phản hồi duyệt.
- [ ] [VIEW] Bản web (WebGL) cho máy tính – giữ nếu kịp.

## M10 – Thử nghiệm, đánh giá, báo cáo (tuần 12–16)
- [x] [LOGIC] Chạy thí nghiệm AI đầy đủ (L0 vs L1 vs L2, theo vai trò, cỡ đội, sao, hành vi, đội hình thật, ván 8 người), xuất bảng và biểu đồ cho báo cáo: `BalanceSim ai-experiments` + `py/combat/plots.py` → `Tools/Balance/reports/m10-ai/` (seed 4: Elo L1 1080, L2 1129; L2 thắng L1 59% / 55% trên đội thật; ván 8 người ghế L1 / L2 top-4 77,9% / 77,6%, đối chứng 50%).
- [ ] Chơi thử với người thật: phiếu khảo sát (Google Form) về độ khó, độ vui, đội hình nào thấy mạnh/yếu (để đối chiếu nhãn của BalanceKit – G9); câu hỏi so AI L1/L2 chỉ giữ nếu phiếu đã phát.
- [ ] Telemetry trận online: so tỉ lệ top-4 thực tế với mô phỏng.
- [ ] Viết báo cáo đồ án, slide, video demo.

## M11 – BalanceKit: bộ công cụ tự cân bằng dùng chung – **trọng tâm đồ án** (tuần 8–13)
Thiết kế, hợp đồng adapter, câu hỏi nghiên cứu, ngưỡng và tiêu chí đạt: `AUTO_BALANCE.md` (mục số trong ngoặc).
Lõi ở `Tools/Balance/py/balancekit/` (Python, không biết game nào); adapter C# trong `BalanceSim`. Làn LOGIC trừ khi ghi khác.
- [x] [LOGIC] G0 – Hợp đồng adapter: `py/balancekit/ADAPTER_SPEC.md` (bk_version 1: gọi qua tiến trình con, seed S+i cho ván i, `effective` để kiểm override), `schema/records/overrides/adapter/conformance.py`, `python -m balancekit check-adapter` (C1–C8), adapter **Toy** 3 cấu hình `pick/deck/ffa` có đáp án (`truth()`), `projects/toy-*.toml`. Lõi chỉ cần numpy; test `unittest` 14/14 (cả 3 cấu hình qua C1–C7; `ffa` tái hiện bẫy thiên lệch sống sót: β = 0 mà quân giá 5 vào top-4 > 58%; quét lõi không chứa gì riêng game). Toy ~750 ván/giây (`ffa`) – ~1900 (`deck`). (§3, §4)
- [x] [LOGIC] G1 – Đo: `balancekit/measure.py` + `stats.py` (Bradley–Terry so cặp theo khối, duel + ffa, biến kiểm soát, CI cụm theo ván, Benjamini–Hochberg, nhãn, chỉ số hệ thống + đa dạng), `python -m balancekit measure`. Nghiệm thu `reports/bk-g1/` (20.000 ván/cấu hình): tương quan Δ–đáp án `pick` 0,96 · `deck` 0,99 · `ffa` 0,95 (có trọng số 0,99) trong khi tỉ lệ **thô** ở `ffa` chỉ 0,11 (RQ1); độ phủ CI 91–100%; nhãn 15 đúng / 1 oan / 0 bỏ sót. Ablation co rút Bayes thực nghiệm (0 oan nhưng 4 bỏ sót) → giữ λ = 1 mặc định. Sửa quy ước seed (khối không chồng nhau, `seeds.py`). Test 22/22. (§5.1)
- [x] [LOGIC] G2 – Adapter **TFT**: AB0 bảng số theo catalog của trận (`TftCatalog` giữ `AbilityNumbers/TraitNumbers/ItemNumbers`, engine hết dùng `*.Default`, `CatalogOverrides` từ JSON; test: mặc định cho nhật ký giống hệt bản cũ, override đổi đúng số, hai catalog song song không lẫn) + `BalanceSim adapter tft describe|simulate`. (§3, §4)
  - Kết quả (2026-11-13): `projects/tft.toml`, `check-adapter` đạt C1–C8 (74 thành phần, 690 tham số, 463 mở khoá, 55 ràng buộc tie giữa các sao). ~33 ván/giây, ~73 record duel/ván. Schema thêm `kinds[].baseline` (mean/absent/auto); tướng so với tướng **cùng giá** (`champion_c1..5`), mốc tộc/hệ so với cùng mốc, đồ thường/đồ ghép tách riêng. Đo 2000 ván (`report(0)`): 32 nhãn, lệch lớn nhất ở mốc @4 (brawler@4 +31, mystic@4 +20, dragonkin@4 −18); tướng lệch ≤ ±8. Chưa kiểm định: chờ V1–V10 (G3). `pvp_draw_rate` 6,1% > mục tiêu 3% (mục tiêu đặt thời L0). Biến `level` âm vì trùng với tổng trọng số tướng: chỉ là biến kiểm soát, không diễn giải.
  - [x] AB0 xong 13/11: `TftCatalog.AbilityNumbers/TraitNumbers/ItemNumbers`, `CombatSimulator.Run(..., catalog)`, `CatalogOverrides.Parse/Apply/Enumerate`; 150 ván (17.247 trận) cho `games.jsonl` giống hệt từng byte; 7 test `CatalogOverridesTests`. Còn: `adapter tft describe|simulate`.
- [ ] [LOGIC] G3 – Kiểm định chung V1–V10 (chạy trên mọi adapter, bỏ qua mục adapter không hỗ trợ) → `Tools/Balance/reports/bk-validate/`. (§5.4)
  - Tiến độ (2026-11-17): `validate.py` V1–V10 chạy trên Toy (3 cấu hình, 8000 ván/lần). Chưa tick: còn chạy lại trên TFT (lần thử trước V6 trượt: precision 0,67, 3 nhãn oan – cần xem lại) và dựng `reports/bk-validate/README.md` mới có V7/V8.
- [ ] [LOGIC] G4 – Quy trách nhiệm: tương tác thành phần × tag, độ đàn hồi tham số bằng CRN. V6 đạt trên Toy + TFT. (§5.2)
  - Tiến độ (2026-11-17): `balancekit/attribute.py` + `measure(interactions=...)` + `python -m balancekit attribute`; test `test_bk_optimize.py`; RQ2 trên Toy ở `experiments/bk_g7_rq.py`. Chưa tick: V6 trên TFT chưa đạt (xem G3).
- [ ] [LOGIC] G5 – Tối ưu greedy có hãm / CMA-ES / Bayes cùng giao diện, ràng buộc lấy từ schema. V7 đạt trên Toy + TFT. (§5.3)
  - Tiến độ (2026-11-17): `balancekit/optimize/` (hàm lỗi, `constraints.project`, greedy, CMA-ES, Bayes GP+EI bằng numpy, kiểm chứng holdout A1–A7), `python -m balancekit balance`, V7/V8 trong `validate.py`. Toy: V7/V8 đạt. TFT: greedy cải thiện max|Δ|/độ lệch chuẩn nhưng chưa qua đủ A1–A7 (số thành phần OP/Yếu không giảm) – chưa tick; số liệu TFT ở `runs/tft-balance-*` chờ nghiệm thu.
- ~~G6 – Adapter SAP~~ – bỏ (2026-11-13), không làm game thật thứ hai.
- [ ] [LOGIC] G7 – Thực nghiệm: V6/V7 trên TFT + 3 cấu hình Toy (RQ4), so 3 bộ tối ưu (RQ3), đề xuất + holdout cho TFT (RQ1, RQ5) → `reports/bk-rq*/`; người duyệt quyết định chép số TFT, ghi nhật ký cuối `GAME_DESIGN_TFT.md`.
  - Tiến độ (2026-11-17): `experiments/bk_g7_rq.py` (RQ2/RQ3 trên Toy theo đáp án thật) đã viết; kết quả → `reports/bk-rq/`. Nhóm chỉ số cảm nhận (`AUTO_BALANCE.md` §5.5: diversity, top_share, counter_coverage, healthy_share + snowball, comeback_rate, combat_p10_s/p90_s, first_elim_round ở adapter TFT) đã vào schema, hàm lỗi và tiêu chí A5.
- [ ] [LOGIC] G8 – `report.html` chung cho mọi game + hướng dẫn viết adapter. (§7)
  - Tiến độ (2026-11-17): `balancekit/report.py` (report.md + report.html tự chứa, dựng lại bằng `python -m balancekit report DIR`), hướng dẫn viết adapter ở `ADAPTER_SPEC.md` mục 8 (có bước chỉ số cảm nhận). Chưa tick: chưa có báo cáo TFT được duyệt.
- [ ] [LOGIC] G9 – (nếu kịp) surrogate lọc ứng viên; đối chiếu telemetry online TFT.
- [ ] Báo cáo: viết lại chương 2, 3, 5, 6, 7 theo trọng tâm mới (chương 1 đã sửa theo bản 2 ngày 2026-11-13) – sườn ở `Docs/report/outline.md`.

> Bỏ khỏi M11 so với bản 1 (2026-11-12): AB1–AB7 gắn riêng TFT (gộp vào G1–G7 dạng chung), ma trận kỹ năng L0/L1/L2,
> màn "Balance report" trong Unity (thay bằng `report.html`).

## Ngoài phạm vi (chỉ làm nếu dư thời gian)
- Lõi nâng cấp (augment), băng chuyền tướng, trang phục/hiệu ứng trang trí, iOS, 3D.
