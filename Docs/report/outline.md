# Sườn báo cáo đồ án

Mỗi mục ghi **tài liệu nào trong repo cấp dữ liệu cho mục đó**, để lúc viết không phải đi tìm lại.
Trọng tâm đồ án là **AI điều khiển tướng trong giao tranh (3 mức)** — chương 4 và 5 là phần chính,
các chương còn lại phục vụ chúng.

---

## Chương 1 — Mở đầu

| Mục | Nguồn trong repo |
|---|---|
| 1.1 Bối cảnh: thể loại auto-battler | — (viết mới, trích dẫn ngoài) |
| 1.2 Lý do chọn đề tài, câu hỏi nghiên cứu | — |
| 1.3 Mục tiêu và phạm vi | `ROADMAP_TFT.md` (mục tiêu từng tuần theo phiếu giao nhiệm vụ) |
| 1.4 Đóng góp | `Tools/Balance/reports/m10-ai/README.md` (kết quả 3 mức AI, bộ đề seed 4) |

**Câu hỏi nghiên cứu nên phát biểu thẳng:** *AI học tăng cường có đạt được mức chơi của AI luật viết tay
trong giao tranh auto-battler không, và người chơi có phân biệt được hai lối đánh đó không?*
Đây là câu hỏi mà số liệu hiện có **trả lời được**. Câu “AI nào mạnh hơn” đã có đáp án, nhưng đáp án
**phụ thuộc thước đo**: L2 hơn L1 ở từng trận giao tranh (58,9%) mà hoà ở hạng cuối ván 8 người
(top-4 77,9% vs 77,6%). Chính chỗ lệch đó là nội dung đáng viết — xem chương 5.

## Chương 2 — Cơ sở lý thuyết

| Mục | Nguồn trong repo |
|---|---|
| 2.1 Luật auto-battler: kinh tế, nâng sao, tộc/hệ, trang bị | `GAME_DESIGN_TFT.md` mục 1–5 |
| 2.2 Lưới lục giác và tìm đường | `Assets/_Game/Scripts/Logic/Tft/Cell.cs`, `HexPathfinder` |
| 2.3 Behavior Tree | `Assets/_Game/Scripts/Logic/Tft/Combat/BehaviorTree.cs` |
| 2.4 Utility AI (chấm điểm) | `Assets/_Game/Scripts/Logic/Tft/Combat/UtilityBrain.cs` |
| 2.5 Học tăng cường: PPO, action masking | `Tools/Balance/reports/combat-l2.md` (phần môi trường) |
| 2.6 Học bắt chước và DAgger | `combat-l2.md` (bảng bc1 / bc2) |

## Chương 3 — Phân tích và thiết kế hệ thống

| Mục | Nguồn trong repo |
|---|---|
| 3.1 Kiến trúc tổng thể, tách Logic / View | `AGENTS.md` mục “Phân làn”; `CLAUDE.md` |
| 3.2 Logic là C# thuần, tất định, không phụ thuộc Unity | `AGENTS.md` mục “Quy tắc code” (`IRandom`, không `UnityEngine`) |
| 3.3 Hợp đồng API giữa Logic và View | `CODEX_TASKS_TFT.md` mục 3 |
| 3.4 Mô hình dữ liệu: tướng, trang bị, tộc/hệ | `Assets/_Game/Scripts/Logic/Tft/TftCatalog.cs` |
| 3.5 Vòng lặp ván và pha chuẩn bị | `Assets/_Game/Scripts/Logic/Tft/TftMatch.cs` |
| 3.6 Giao tranh tất định và nhật ký sự kiện | `Combat/CombatSimulator.cs`, `CombatTypes.cs` |
| 3.7 Giao thức mạng | `Assets/_Game/Scripts/Net/TftProtocol.cs`; `Server/README.md` |

**Luận điểm đáng nhấn:** giao tranh **tất định** và phát lại từ nhật ký sự kiện. Nhờ đó mô phỏng hàng nghìn
trận không cần Unity, và View chỉ phát lại chứ không tính luật — đó là thứ làm chương 5 khả thi.
Bằng chứng: `HANDOFF.md` 2026-11-01 (1200 trận / 275.292 event cho nhật ký **giống hệt** sau khi tái cấu trúc L1).

## Chương 4 — Ba mức AI điều khiển tướng ★ chương chính

| Mục | Nguồn trong repo |
|---|---|
| 4.1 L0 — AI luật cố định | `Combat/RuleBrain.cs` |
| 4.2 L1 — Behavior Tree + Utility | `Combat/BehaviorTree.cs`, `Combat/UtilityBrain.cs`; `HANDOFF.md` 2026-11-01 |
| 4.2.1 Tập nút: Selector, Sequence, Inverter, Guard, Condition, Action | `BehaviorTree.cs` |
| 4.2.2 Cây riêng cho 4 vai trò | `UtilityBrain.TreeFor(role)`; `BtNode.Describe()` in cây thụt lề **để chèn thẳng vào báo cáo** |
| 4.2.3 Vì sao Tank/Assassin 20 nút còn Ranged/Support 23 nút | `HANDOFF.md` 2026-11-01 (nhánh “LùiMộtÔ”) |
| 4.3 L2 — Học tăng cường | `Tools/Balance/reports/combat-l2.md` |
| 4.3.1 Không gian quan sát 218 số, 20 hành động có mask | `Combat/CombatObs.cs`; `combat-l2.md` |
| 4.3.2 Hàm thưởng | `combat-l2.md` (½ × Δ phần máu, cuối trận ±1 / −0.5) |
| 4.3.3 PPO từ số 0 **thất bại** — và vì sao | `combat-l2.md` mục Nhận xét; `combat-curves/v1-scratch.jsonl` |
| 4.3.4 Học bắt chước → DAgger → PPO tinh chỉnh | `combat-l2.md` bảng v1 / bc1 / bc2 / v2 |
| 4.3.5 Triển khai suy luận trong C#, khớp ONNX | `combat-l2.md` (`RlPolicy`, lệch logit 6.7e-6, 1000/1000 cùng hành động) |
| 4.4 Tìm đường và quan hệ với A* | `Combat/HexPathfinder.cs`; `TftHexTests.Pathfinder_StepLiesOnAShortestPath_SameAsAStar` |

**Mục 4.3.3 là chỗ đắt nhất của cả báo cáo.** “PPO từ số 0 kẹt dưới cả AI luật đơn giản nhất, phải học bắt
chước trước mới vượt lên” là một kết quả âm tính có thật, đo được, và giải thích được. Hội đồng đánh giá cao
loại kết quả này hơn hẳn một bảng toàn số đẹp.

**Mục 4.4 trả lời sẵn câu “A* ở đâu?”:** lưới chi phí đều nên A* với heuristic 0 chính là BFS; đã có test so
với A* tham chiếu trên 400 bàn ngẫu nhiên.

## Chương 5 — Thực nghiệm và đánh giá ★ chương chính

| Mục | Nguồn trong repo |
|---|---|
| 5.1 Phương pháp: cặp đội ngẫu nhiên, trận đối xứng, hoà tính ½, Elo | `combat-eval-rule-utility.md`; `combat-l2.md` |
| 5.2 L0 vs L1 | `combat-eval-rule-utility.md` (Elo 1000 vs 1057; 800 trận) |
| 5.3 L1 vs L2 | **`m10-ai/README.md` bảng A** (seed 4, L2 = v7): L2 thắng L1 **58,9%** (56,1–61,7); Elo L1 1080, L2 1129 |
| 5.4 Chi phí tính toán | `m10-ai/README.md` bảng A: **0,49 / 7,06 / 33,95 µs** mỗi quyết định (L0/L1/L2) |
| 5.5 Đường cong huấn luyện | `combat-curves/*.jsonl` (6 lần chạy) |
| 5.6 Thí nghiệm bổ trợ M10 | `Tools/Balance/reports/m10-ai/README.md` + 7 hình |
| 5.7 Cân bằng game | `tft-balance-v1.md`, `tft-balance-v2-hard.md`, `tft-m5-normal.md`, `validation-full.md` |
| 5.8 Khảo sát người chơi thật | `Docs/survey/ai-survey.md` — **chưa thu số liệu** |
| 5.9 Bàn luận | — |

**⚠️ Dùng đúng báo cáo.** `combat-l2.md` đo checkpoint **v2** trên seed 2 và kết luận L1 ≈ L2. Mô hình đang
chạy trong game là **v7**, đo ở `m10-ai/README.md` trên seed 4. **Trích số từ `m10-ai`**, nếu không báo cáo sẽ
mô tả một mô hình không còn tồn tại. Nhắc tới v2 chỉ khi kể quá trình huấn luyện ở mục 4.3.4.

**Kết quả thật có hai tầng, và đây là chỗ hay nhất của chương 5:**

| Thước đo | Kết quả | Nguồn |
|---|---|---|
| Một trận giao tranh | L2 thắng L1 **58,9%** (56,1–61,7) | `m10-ai` bảng A |
| Đội hình thật | L2 thắng L1 **55,3%** (52,5–58,1) | `m10-ai` điểm 1, hình G |
| **Ván đầy đủ 8 người** | top-4 **77,9% (L1) vs 77,6% (L2)** — **hoà** | `m10-ai` điểm 3, hình F |

Nghịch lý này **phải giải thích chứ đừng chỉ báo cáo**, và lời giải nằm ngay trong `m10-ai` điểm 3: ván thật
trừ máu theo **số sao bên thắng còn sống**, nên *thắng đậm* mới quan trọng chứ không phải *thắng nhiều*.
L2 thắng nhiều trận hơn nhưng không thắng đậm hơn → quy ra hạng cuối ván thì hoà.

Đó là một kết quả đắt: nó cho thấy **chọn hàm mục tiêu sai thì tối ưu đúng vẫn ra sai chỗ**. Các bản L2 trước
(v5 66,4%, v6 71,4% top-4) còn **kém hơn L1** ở ván thật dù thắng trận nhiều hơn; chỉ khi thêm thưởng theo
sao còn sống và huấn luyện trên đội thật (v7) mới xoá được khoảng cách. Viết kỹ đoạn này.

## Chương 6 — Xây dựng ứng dụng

| Mục | Nguồn trong repo |
|---|---|
| 6.1 Giao diện và các màn | `UI_ROADMAP.md` (lộ trình U0–U7), `CODEX_TASKS_TFT.md` mục C9 |
| 6.2 Hệ thiết kế, hỗ trợ đa kích thước, song ngữ | `UI_ROADMAP.md`; `Assets/_Game/Scripts/View/ScreenLayout.cs` |
| 6.3 Mỹ thuật pixel | `ART_PROMPTS_PIXEL.md`, `Tools/Art/pixelize.py` |
| 6.4 Kiểm thử | `Assets/_Game/Tests/`, `Assets/_Game/Scripts/View/Tests/` |
| 6.5 Phát hành lên Google Play | `Docs/store/data-safety.md`, `Docs/store/listing-vi.md`, `Store/privacy/` |

## Chương 7 — Kết luận và hướng phát triển

| Mục | Nguồn |
|---|---|
| 7.1 Kết quả đạt được | Chương 4, 5 |
| 7.2 Hạn chế | Cỡ mẫu khảo sát nhỏ (`ai-survey.md` mục 3.2); trực tuyến chưa deploy (`ROADMAP_TFT.md`) |
| 7.3 Hướng phát triển | — |

---

## Danh sách hình

| # | Hình | Tình trạng | Đường dẫn / việc phải làm |
|---|---|---|---|
| H1 | Kiến trúc Logic / View / Server | ❌ **phải vẽ** | Dựng từ `AGENTS.md` mục Phân làn |
| H2 | Bàn cờ lục giác và hệ toạ độ | ❌ **phải vẽ** | Dựng từ `Cell.cs` (pointy-top, `ForSide`) |
| H3 | Vòng lặp một ván | ❌ **phải vẽ** | Dựng từ `GAME_DESIGN_TFT.md` mục 1 |
| H4 | **Cây hành vi của 4 vai trò** | ⚠️ **sinh được** | Gọi `BtNode.Describe()` rồi vẽ lại cho đẹp — không phải vẽ tay từ đầu |
| H5 | Kiến trúc mạng nơ-ron L2 (218 → 2×128 → 20) | ❌ **phải vẽ** | Số liệu có sẵn ở `combat-l2.md` |
| H6 | Đường cong huấn luyện: PPO từ số 0 vs BC+DAgger+PPO | ⚠️ **phải vẽ từ dữ liệu có sẵn** | `combat-curves/v1-scratch.jsonl`, `v2-bc-dagger-ppo.jsonl` |
| H7 | Vòng tròn đối kháng L0/L1/L2 | ✅ **đã có** | `reports/m10-ai/fig_a_round_robin.png` |
| H8 | Ảnh hưởng của số quân mỗi đội | ✅ **đã có** | `m10-ai/fig_b_team_size.png` |
| H9 | Ảnh hưởng của bậc sao | ✅ **đã có** | `m10-ai/fig_c_stars.png` |
| H10 | Kết quả theo vai trò | ✅ **đã có** | `m10-ai/fig_d_roles.png` |
| H11 | Phân tích hành vi | ✅ **đã có** | `m10-ai/fig_e_behavior.png` |
| H12 | Kết quả trên ván đầy đủ | ✅ **đã có** | `m10-ai/fig_f_full_game.png` |
| H13 | Kết quả trên đội hình thật | ✅ **đã có** | `m10-ai/fig_g_real_boards.png` |
| H14 | Ảnh chụp các màn game | ⚠️ **phải chụp lại** | `TftPreviewTests` → `.utmp/tft-screens/`. **Chờ UI mới xong** (`UI_ROADMAP.md`) |
| H15 | Biểu đồ kết quả khảo sát | ❌ **phải vẽ sau khi thu số liệu** | `Docs/survey/ai-survey.md` |

**7 trong 15 hình đã có sẵn** ở `m10-ai/`. Đừng vẽ lại.

## Danh sách bảng

| # | Bảng | Tình trạng | Nguồn |
|---|---|---|---|
| B1 | Thông số vòng lặp ván | ✅ chép được | `GAME_DESIGN_TFT.md` mục 1 |
| B2 | Tỉ lệ cửa hàng theo cấp | ✅ chép được | `GAME_DESIGN_TFT.md` mục 2 |
| B3 | So sánh ba mức AI (Elo, µs/quyết định) | ✅ chép được | **`m10-ai/README.md` bảng A** (Elo 1000/1080/1129; 0,49/7,06/33,95 µs) |
| B4 | Tiến trình huấn luyện L2 (v1 → bc1 → bc2 → v2) | ✅ chép được | `combat-l2.md` bảng Kết quả |
| B5 | Số nút cây hành vi theo vai trò | ✅ chép được | `HANDOFF.md` 2026-11-01 (20 vs 23 nút) |
| B6 | Độ phủ kiểm thử | ⚠️ chạy rồi chép | Chạy EditMode, chép số pass |
| B7 | Kết quả khảo sát | ❌ chưa có | Sau khi thu số liệu |

---

## Thứ tự viết đề xuất

1. **Chương 4 và 5 trước.** Số liệu đã có đủ, viết được ngay, và là phần chiếm điểm.
2. Chương 2 sau — lúc đó đã biết chính xác cần nền lý thuyết nào.
3. Chương 3 và 6 — mô tả, viết nhanh.
4. Chương 1 và 7 cuối cùng — mở đầu viết sau khi đã biết mình kết luận gì.
5. Mục 5.8 (khảo sát) chèn vào khi có số liệu; **không chặn các phần khác**.

**Rủi ro lịch:** mục 5.8 và hình H14 phụ thuộc hai thứ chưa xong (buổi chơi thử và UI mới). Hai mục này
phải viết sau cùng, nên hãy dựng chương 4–5 thành bản hoàn chỉnh trước, chừa chỗ cắm vào.
