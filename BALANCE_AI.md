# BALANCE_AI – Hệ thống tự cân bằng (thiết kế, 2026-10-12)

Mục tiêu: thay vòng "chạy giải bot → đọc bảng → tự sửa số" trong `PLAYTEST.md` bằng một vòng lặp tự động:
**mô phỏng → đo → tối ưu → đề xuất → người duyệt → áp vào Data**.
ML/AI dùng ở 3 chỗ: (1) bot chơi giỏi hơn để số liệu đáng tin, (2) mô hình đo "sức mạnh thật" của từng quân,
(3) bộ tối ưu + LLM đề xuất thay đổi.

---

## 0. Vấn đề của cách hiện tại

| Vấn đề | Hậu quả |
|---|---|
| `BotPlayer.Score = atk + hp + tier*3` – không hiểu kỹ năng | Vịt, Rái cá, Sao la bị đánh giá thấp; Chuột/Cá chép lăn cầu tuyết được bot "vô tình" tận dụng |
| Tỉ lệ thắng "khi có mặt" bị nhiễu bởi quân đi cùng và vòng xuất hiện | Quân tier 6 / quân mua muộn trông mạnh vì đội lúc đó đã mạnh |
| Chỉnh tay từng ±1, chạy lại thủ công | Chậm, dễ chỉnh quá tay, không có lịch sử |
| Chỉ một mức kỹ năng bot | Không phân biệt quân "mạnh với mọi người" (cần nerf) và quân "mạnh khi chơi giỏi" (chấp nhận được) |
| Hoà 21% | Không có chỉ số nào ngoài win rate được tối ưu |

---

## 1. Kiến trúc tổng thể

```mermaid
flowchart LR
  D[UnitData .asset] -->|export| C[balance_config.json]
  C --> S[BalanceSim .NET<br/>dùng lại code Logic]
  A[Agents: Heuristic / Search / RL] --> S
  S -->|games.jsonl| M[Metrics + ML models<br/>Python]
  M --> R[Report]
  R --> O[Optimizer<br/>CMA-ES / Bayesian]
  O -->|θ mới| C
  R --> L[LLM Advisor<br/>Claude]
  L --> P[Đề xuất + PR]
  O --> P
  P -->|người duyệt| D
```

Thư mục đề xuất (ngoài `Assets/`, Unity không compile):

```
Tools/Balance/
  BalanceSim/          # .NET 8 console, <Compile Include="../../../Assets/_Game/Scripts/Logic/**/*.cs" Link=...>
  py/                  # metrics, surrogate, optimizer, RL (uv/pip, requirements.txt)
  configs/             # balance_config.json theo version
  runs/                # output (gitignore), chỉ commit report .md
```

**Nguồn sự thật duy nhất:** sim link trực tiếp file `.cs` trong `Logic` – không viết lại luật bằng Python. Logic đã là C# thuần, tất định, có `IRandom` nên chạy ngoài Unity ngay được.

---

## 2. Tầng 1 – Simulation harness (`BalanceSim`)

- Input: `balance_config.json` (chỉ số + tham số kỹ năng + hằng số kinh tế), loại agent, số ván, seed.
- Chạy **ván đầy đủ** (không chỉ trận lẻ): lobby 8 agent, ghép cặp như ghost SAP, đến khi đủ cúp/hết máu.
- Song song bằng `Parallel.For`, mỗi ván một `SeededRandom` riêng → tái lập được.
- **Common Random Numbers:** khi so 2 config, dùng cùng danh sách seed → giảm phương sai, phát hiện khác biệt 1–2% với ít ván hơn nhiều.
- Output `games.jsonl`, mỗi dòng một trận:
  `{ config_ver, seed, round, agent_type, boardA:[{id,lvl,atk,hp}], boardB:[...], gold_spent, rerolls, winner, turns }`
  + mỗi ván: thứ hạng cuối, số vòng, quân mua/bán/gộp theo vòng.
- Chế độ **server** (stdin/stdout, JSON-lines hoặc MessagePack): `reset(seed)`, `observe()`, `legal_actions()`, `step(action)` – dùng cho tầng RL.

Ước lượng: một trận ~vài chục µs → 1 triệu trận / vài phút trên CPU 8 nhân. Đủ cho tối ưu nhiều vòng.

### Thay đổi cần ở làn LOGIC (ghi HANDOFF)
*(Đã làm – B0, 2026-10-13)*
1. **Tham số hoá kỹ năng:** `Ability.Value` / `Ability.Count`, chỉnh qua `AbilityRegistry.Get(id)` (không cần đổi `UnitDef`/`UnitData`).
2. **Kinh tế:** class `Economy`, gắn vào `ShopLogic`, `Match`, `GameSettings`; mặc định = `GameRules`.
3. **`IAgent.Act(ShopLogic)`:** `BotPlayer` implement; `MatchPlayer.Agent` thay được. Sim chạy thẳng `Match` 4 người (kho chung, ghost) – đúng chế độ online duy nhất.

---

## 3. Tầng 2 – Agent nhiều mức kỹ năng (AI chơi game)

Cân bằng chỉ đúng nếu "người chơi giả" chơi đủ giỏi và đủ đa dạng.

| Agent | Cách hoạt động | Vai trò |
|---|---|---|
| **Heuristic** (có sẵn) | Luật cố định | Đại diện người mới, rất nhanh |
| **Search** | Mỗi lượt sinh ~20–50 kế hoạch mua/bán/xếp hợp lệ; chấm mỗi kế hoạch bằng cách đánh thử với 30 đội "ghost" lấy từ pool vòng đó (dùng chính `BattleSimulator`); chọn kế hoạch thắng nhiều nhất. Có thể thêm 1 bước nhìn trước (giá trị vàng đóng băng / exp). | Người chơi khá. Tự hiểu kỹ năng mà không cần code luật – vì nó **đánh thử**. Khắc phục ngay lỗi "bot không biết Sao la/Rái cá" |
| **RL (PPO self-play)** | Python + `sb3-contrib MaskablePPO` qua chế độ server. Observation: shop, board (id embedding, atk, hp, lvl, exp), vàng, máu, vòng. Action rời rạc có mask: Buy(s→b), Sell(b), Merge(a→b), Swap(a,b), Food(f→b), Freeze(s), Reroll, EndTurn. Reward: +1 thắng ván / thứ hạng, phụ +0.1 thắng trận. Self-play với pool checkpoint cũ (chống "quên"). | Người chơi giỏi, phát hiện combo/khai thác mà người thiết kế không nghĩ ra |

Gợi ý thêm: RL policy export **ONNX** → chạy bằng Unity Inference Engine (Sentis) ở làn VIEW làm đối thủ "Khó". Logic không đụng Unity nên chỉ cần adapter.

**Diễn giải theo mức kỹ năng:**
- Quân mạnh ở cả 3 agent → cần nerf.
- Quân yếu ở Heuristic nhưng ổn ở Search/RL → "quân kỹ thuật", giữ nguyên (có thể chỉ sửa mô tả cho dễ hiểu).
- Quân mạnh chỉ ở Heuristic → bẫy người mới, cân nhắc nhẹ.

---

## 4. Tầng 3 – Đo sức mạnh bằng ML (không chỉ win rate thô)

### 4.1 Chỉ số "sức mạnh đã khử nhiễu" – hồi quy logistic
Mỗi trận → vector đặc trưng `x = φ(boardA) − φ(boardB)`, `φ` = số lượng mỗi quân (tách theo cấp), cộng biến vòng.
`P(A thắng) = σ(w·x + b)` với L2. Hệ số `w_u` = đóng góp riêng của quân `u` khi đã kiểm soát quân đi cùng và vòng.
Đây là cách Bradley–Terry/“Elo cho quân” – rẻ, dễ hiểu, chạy trong vài giây.
Chia theo dải vòng (1–4, 5–8, 9+) để thấy quân mạnh sớm / mạnh muộn.

### 4.2 Surrogate model + SHAP
LightGBM dự đoán kết quả trận từ đặc trưng giàu hơn (chỉ số thực tế, vị trí ô, cấp, cặp quân đứng cạnh nhau).
- **SHAP value** theo quân và **theo cặp quân** → phát hiện **combo** quá mạnh (vd Chuột + gộp, Cá chép + Khỉ) mà win rate từng quân không thấy.
- Theo vị trí ô: quân nào chỉ mạnh khi đứng đầu/cuối.
- Surrogate còn dùng làm **hàm đánh giá nhanh** cho Search agent (thay vì đánh thử 30 trận).

### 4.3 Chỉ số sức khoẻ meta (cấp ván)
| Chỉ số | Mục tiêu khởi điểm |
|---|---|
| Sức mạnh đã khử nhiễu mỗi quân | `|w_u|` nhỏ; win rate tương đương 45–55% |
| Trung bình theo tier | đều nhau ±2% |
| Tỉ lệ hoà | ≤ 10% (hiện 21%) |
| Pick rate của RL agent | không quân nào < 2% hay > 40% khi có trong shop |
| Đa dạng đội cuối ván | entropy đội hình cao; top-1 comp < 15% số ván thắng |
| Độ dài ván, tỉ lệ lật kèo | theo chế độ (Standard/Blitz) |
| Độ tin cậy | Wilson CI 95% – bỏ qua kết luận khi CI rộng > ±3% (Khỉ, Chim Lạc hiện tại) |

Output: `Tools/Balance/runs/<ver>/report.md` + JSON để optimizer và LLM đọc.

---

## 5. Tầng 4 – Bộ tối ưu tự động

**Biến tối ưu θ:** atk/hp mỗi quân, `AbilityParams`, (tuỳ chọn) hằng số kinh tế. Có thể khoá từng quân/tham số trong config (`"locked": true`).

**Ràng buộc thiết kế:**
- Số nguyên, atk ≥ 1, hp ≥ 1.
- Ngân sách theo tier: `atk + hp` trong khoảng cho phép của tier (vd T1: 2–5, T6: 10–18).
- Mỗi lần chạy, mỗi quân đổi tối đa ±2 điểm (tránh "đập đi xây lại").

**Hàm mục tiêu (nhỏ hơn = tốt):**
```
L(θ) = Σ_u (wr_u − 0.5)² · trọng_số_mẫu_u
     + α · max(0, draw_rate − 0.10)²
     + β · Σ_tier (wr_tier − 0.5)²
     + γ · Σ_u |θ_u − θ0_u|              # giữ gần thiết kế gốc, ít thay đổi nhất
     − δ · entropy_đội_hình
```

**Thuật toán theo 2 cấp:**
1. **Bộ điều khiển nhanh (mặc định):** mỗi vòng chọn k quân lệch nhất (theo §4.1, CI không chứa 0.5), đề xuất ±1 vào chỉ số có độ nhạy cao nhất (đo bằng sim hoặc surrogate), chạy lại với cùng seed (CRN), giữ nếu L giảm. Giống hệt cách đã làm tay ở M8 nhưng tự động, 5–15 phút.
2. **Tìm kiếm toàn cục:** Optuna (TPE) hoặc CMA-ES trên θ (làm tròn số nguyên), surrogate lọc trước ứng viên, chỉ ứng viên tốt mới chạy sim đầy đủ. Dùng khi thêm nhiều quân mới hoặc đổi kinh tế.

**Đồng tiến hoá meta:** sau mỗi lần θ đổi lớn, fine-tune RL agent vài triệu bước từ checkpoint cũ rồi đo lại – vì meta thay đổi thì cách chơi tối ưu cũng đổi. Dừng khi L ổn định qua 2 vòng.

**Chống overfit vào bot:** một config chỉ được "chấp nhận" khi tốt ở **cả 3 agent** và ở cả Standard lẫn Blitz; bộ seed kiểm định tách riêng khỏi seed tối ưu.

---

## 6. Tầng 5 – LLM Advisor (Claude)

Số liệu chỉ chỉnh được con số. Một số lệch cần **sửa thiết kế** (vd PLAYTEST ghi: Chuột mạnh vì kỹ năng khi mua cộng dồn mỗi lần gộp). Phần này dùng LLM.

Quy trình (script Python gọi Claude API có tool use):
1. **Input:** `report.md`, top SHAP combo, mô tả kỹ năng (từ `Localization`/`AbilityRegistry`), 3–5 replay trận cực đoan (vd thắng áp đảo nhờ quân X), lịch sử thay đổi trước.
2. **Tools cho LLM:** `run_sim(config_patch, n_games)`, `get_metrics(unit)`, `get_replay(seed)`. LLM tự kiểm chứng giả thuyết trước khi đề xuất.
3. **Output:** `proposals/<ver>.md` – mỗi đề xuất gồm: vấn đề, nguyên nhân (dẫn số liệu), thay đổi (số hay luật), kết quả sim sau thay đổi, rủi ro. Ví dụ: *"Chuột: đổi OnBuy +1 máu cho 1 đồng đội → chỉ kích hoạt khi mua mới (không khi gộp). Sim: 62% → 51%."*
4. Đề xuất số → optimizer kiểm tra rồi tạo patch `.asset`. Đề xuất đổi luật → ghi `HANDOFF.md` cho làn LOGIC, **không tự sửa code**.
5. Luôn có người duyệt; không auto-merge.

Phụ: LLM viết **patch notes** Việt/Anh cho người chơi từ diff config.

---

## 7. Tầng 6 – Dữ liệu người chơi thật (sau khi có online)

- Telemetry tối thiểu: board mỗi trận, kết quả, quân mua/bán/thấy trong shop, thứ hạng. Cùng schema `games.jsonl` → dùng lại toàn bộ §4.
- Kết hợp: sim cho **prior**, dữ liệu thật cập nhật (Bayes) – quân ít mẫu vẫn có ước lượng hợp lý.
- **Unity Remote Config:** đẩy bản cân bằng không cần cập nhật app; A/B test 2 bản số trên 2 nhóm người chơi; mode **Daily** (cùng seed) là môi trường so sánh rất sạch.
- Phát hiện lệch tự động: cảnh báo khi win rate thật của quân lệch > 5% so với sim → gợi ý bot đang thiếu chiến thuật nào đó.

---

## 8. Lộ trình triển khai

| # | Task | Làn | Ước lượng | Giá trị |
|---|---|---|---|---|
| B0 | `IAgent`, `AbilityParams`, kinh tế vào `GameSettings` | LOGIC | 0.5 ngày | Mở khoá mọi bước sau |
| B1 | Exporter `UnitData → balance_config.json` + importer ngược (Editor tool) | DATA | 0.5 ngày | Không sửa YAML tay |
| B2 | `BalanceSim` .NET (link code Logic), giải đấu ván đầy đủ, CRN, `games.jsonl` | Tools | 1 ngày | Thay script scratchpad |
| B3 | Metrics Python: win rate + CI, hồi quy logistic, report.md | Tools | 1 ngày | Số liệu đáng tin hơn ngay |
| B4 | **Search agent** (đánh thử ghost) | LOGIC/Tools | 1–2 ngày | Giải quyết lỗi bot không hiểu kỹ năng – **ưu tiên cao nhất** |
| B5 | Bộ điều khiển nhanh §5.1, lưu lịch sử config | Tools | 1 ngày | Auto-balance chạy được (MVP) |
| B6 | LightGBM + SHAP combo | Tools | 1 ngày | Thấy combo lỗi |
| B7 | LLM Advisor | Tools | 1–2 ngày | Đề xuất sửa thiết kế |
| B8 | RL MaskablePPO + chế độ server | Tools | 3–5 ngày | Agent giỏi nhất, đối thủ "Khó" |
| B9 | Optuna/CMA-ES, đồng tiến hoá | Tools | 2 ngày | Cân bằng lớn khi thêm roster |
| B10 | Telemetry + Remote Config | sau online | – | Dữ liệu thật |

**MVP = B0 → B5** (~5 ngày): đã có auto-balance thật sự, tốt hơn hẳn quy trình hiện tại.
RL (B8) là phần "ML nặng" nhất nhưng nên làm sau Search agent – Search agent rẻ hơn nhiều mà đã sửa được phần lớn sai lệch.

**Lưu ý phân làn:** `Tools/Balance/` chưa thuộc làn nào trong `AGENTS.md` – cần bổ sung (đề xuất: làn LOGIC sở hữu vì phụ thuộc trực tiếp vào code Logic).

---

## 9. Lệnh dự kiến

```bash
# chạy giải đấu, ghi games.jsonl
dotnet run --project Tools/Balance/BalanceSim -- tournament --config configs/v12.json --agents heuristic,search --games 20000 --seed 1

# báo cáo
python Tools/Balance/py/report.py runs/v12

# tự cân bằng (bộ điều khiển nhanh), tạo configs/v13.json + diff
python Tools/Balance/py/autobalance.py --from configs/v12.json --iters 10 --agents heuristic,search

# LLM đề xuất thiết kế
python Tools/Balance/py/advisor.py runs/v13

# áp vào Unity
Unity Editor: Tools ▸ Balance ▸ Import config...
```

---

## 10. Kiểm định tính đúng đắn (2026-10-13) – học theo Riot

**Riot làm gì (nguồn: GDC 2023, Ran Cao – "Simulating Teamfight Tactics Using Deep Learning for Fast RL AI Training"):**
- Mục tiêu: AI giúp quy trình thiết kế, vì playtest khó lặp lại tình huống và cần 8 người chơi ngang trình độ.
- Game TFT viết lại bằng Python ngoài engine; combat dự đoán bằng mạng nơ-ron (CNN + Transformer) để AI chơi một ván trong vài giây.
- Chia 2 agent: Shop AI (thưởng dài hạn: thắng ván) + Deployment AI (thưởng ngắn hạn: thắng trận vòng đó) – học nhanh hơn hẳn một agent làm cả.
- **Kiểm chứng bằng bản vá thật (12.17B):** AI phát hiện quân bị nerf "trong vài giờ"; quân khó chơi mất "vài ngày" để lộ ra.
- Dùng AI cho thí nghiệm không làm được trên người thật (đổi cách thưởng: thắng-ăn-cả / theo hạng / top 4).
- Hạn chế tự nêu: khó theo kịp game live; vẫn phải kiểm lại trên server thật.

**Áp dụng cho mình:** combat của mình tất định và rẻ (~µs/trận) nên không cần mạng nơ-ron thay combat – mô phỏng chính xác luôn.
Chưa có dữ liệu người chơi thật để làm "đáp án" như bản vá 12.17B → **cài đáp án** (buff/nerf có chủ đích) và kiểm tra hệ thống có phát hiện + sửa ngược được không.

**Bộ kiểm định `BalanceSim validate`** (báo cáo: `Tools/Balance/reports/validation-*.md`):

| # | Kiểm tra | Câu hỏi |
|---|---|---|
| V1 | Tất định | Cùng seed → cùng từng byte? |
| V2 | Công bằng ghế | Cùng bot ở 4 ghế → hạng ≈ 2.50? |
| V3 | A/A | CI có đúng 95%? nhiễu nền của hàm lỗi bao nhiêu? |
| V4 | Quân nhân bản | Hai quân giống hệt → cùng tỉ lệ thắng? |
| V5 | Hai thước đo | Tỉ lệ thắng trận có khớp hồi quy logistic (tách quân đi cùng)? |
| V6 | Cài lệch | Buff/nerf 6 quân → phát hiện đúng hướng? tách được khỏi lan truyền (AUC)? |
| V7 | Khôi phục | Optimizer có đưa 6 quân bị cài về đúng chỉ số gốc mà không đổi oan quân khác? |
| V8 | Ổn định | 3 lần chạy khác seed có đề xuất giống nhau? |
| V9 | Thang trình độ | random < heuristic < search? |
| V10 | Theo trình độ | Quân lệch ở cả 2 trình độ (vấn đề thật) hay chỉ 1 (quân kỹ thuật / bot kém)? |

**Lỗi bộ kiểm định đã tìm ra và sửa:**
1. `SeededRandom` dùng `System.Random`: seed liên tiếp cho dãy tương quan (Next(10) thứ hai là cấp số cộng) → ván mô phỏng không độc lập, ghế p0 lợi thế, "độ ổn định 100%" giả. Thay bằng SplitMix64 tự cài (giống nhau trên Unity và server).
2. `Match`: người bị loại cùng vòng đều bị kẹp máu về 0 rồi sort không ổn định → thứ tự ghế quyết định hạng; ai đổ shop / thao tác trước luôn là p0 (kho chung có hạn). Sửa: xếp theo máu trước khi kẹp → số trận thắng → bốc thăm; xáo thứ tự mỗi vòng.
3. CI nhị thức hẹp hơn thực tế 1.4× (các trận trong cùng ván không độc lập) → dùng sai số theo cụm ván.
4. Hệ số hồi quy không xác định được (cộng hằng số vào mọi β gần như không đổi mô hình) → thêm biến chênh số quân + trừ trung bình.
5. Optimizer kiểu "batch" sửa cả quân bị ảnh hưởng ké → thêm "greedy" (chọn thay đổi giảm tổng lỗi nhiều nhất = nguyên nhân gốc) + đồng thuận 3 lần chạy: 0 thay đổi oan trên phép thử khôi phục.

**Giới hạn đã đo được (không giấu):**
- Các quân liên kết mạnh: đổi 6 quân thì ~5/23 quân khác đổi ≥ 2% tỉ lệ thắng (meta thật, không phải lỗi đo).
- Nhiều bộ số khác nhau cho cùng một bảng tỉ lệ thắng "cân bằng" → hệ thống tìm được *một* bộ cân bằng, không đảm bảo là bộ ít thay đổi nhất; đồng thuận + giới hạn ±2 giảm rủi ro này.
- Quân mà sức mạnh nằm ở kỹ năng (vd Dê) gần như không nhạy với công/máu → phát hiện và sửa bằng số kém; cần người thiết kế.
- 1 điểm chỉ số ≈ 2–3% tỉ lệ thắng → không cân bằng mịn hơn ±2–3% bằng chỉ số nguyên.

**Quy tắc áp dụng vào game:** chỉ áp đề xuất khi (1) `validate` không có HỎNG trên đúng phiên bản code, (2) chạy `--strategy greedy --restarts 3`, (3) kiểm định seed chưa dùng cải thiện vượt nhiễu nền (V3), (4) người duyệt từng dòng. Đề xuất `v2-auto` (tạo trước các sửa trên) **không còn hiệu lực**.
