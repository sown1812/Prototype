# AUTO_BALANCE – BalanceKit: bộ công cụ tự cân bằng dùng chung cho nhiều game (trọng tâm đồ án)

> **Tài liệu gốc của đồ án, chốt phạm vi 2026-11-12 (bản 2).**
> - **Lõi của đồ án là tự cân bằng**, không phải AI điều khiển tướng đánh nhau. AI tướng (L0/L1/L2, RL) **dừng phát triển**;
>   hệ thống không cần nó để chạy (mục 6).
> - **Sản phẩm chính là một bộ công cụ hoàn chỉnh, không gắn với game nào** (tên làm việc: **BalanceKit**). Mọi thứ riêng của
>   một game nằm trong **adapter**; lõi chỉ biết dữ liệu dạng chung (thành phần, tham số, trận, kết quả).
> - Tính tổng quát phải **chứng minh bằng thực nghiệm**: cùng lõi, không sửa một dòng, chạy trên game thật Pixel Beast Tactics
>   (`GAME_DESIGN_TFT.md`) **và** game Toy có đáp án ở 3 cấu hình cấu trúc khác nhau (mục 4).
>   **Không làm game thật thứ hai** (quyết định 2026-11-13: bỏ adapter Super Auto Pets).
>
> Thay bản 1 cùng ngày (6 tầng gắn riêng TFT, AI tướng làm người chơi giả bắt buộc). Bản Super Auto Pets: `Docs/legacy-sap/BALANCE_AI.md`
> (bộ V1–V10, greedy + đồng thuận đã kiểm định ở đó – dùng lại ý). Nghiên cứu liên quan: `Docs/report/related-work-balance.md`.
>
> ⚠️ Tên đề tài trên phiếu giao nhiệm vụ (ký 29/10/2026) vẫn là "game + Behavior Tree, Utility AI, học tăng cường điều khiển tướng".
> Đổi trọng tâm cần thầy hướng dẫn đồng ý. Xem mục 10.

---

## 1. Bài toán

### 1.1 Vì sao cân bằng khó (chung cho game đối kháng có nhiều lựa chọn)
Game đối kháng (auto-battler, thẻ bài, chọn tướng, chiến thuật theo lượt) có **hàng trăm tham số liên kết**: sức mạnh của một
thành phần phụ thuộc thành phần đi cùng, thời điểm trong ván, tài nguyên và trình độ người chơi.

| Khó khăn | Hệ quả nếu cân bằng bằng tay |
|---|---|
| Không gian tổ hợp lớn | Chơi thử bằng người không phủ được; lỗi lộ ra sau khi phát hành |
| Tỉ lệ thắng thô bị nhiễu: thiên lệch sống sót, thành phần đi cùng, tài nguyên | Kết luận sai (TFT của đồ án: tướng 5 vàng "OP" 76–80% top-4 chỉ do cách đo – `tft-balance-v2-hard.md`) |
| Lệch nằm ở tương tác (tướng × tộc/hệ, combo) | Sửa nhầm thành phần |
| Không biết chỉnh bao nhiêu; meta dịch chuyển sau khi chỉnh | "Balance thrashing" (Riot, TFT Reckoning) |
| Mỗi lần đổi số phải đánh giá lại, đắt | Ít vòng lặp, chỉnh theo cảm tính |
| **Mỗi studio/game tự viết lại công cụ riêng** | Nhóm nhỏ không có công cụ; nghiên cứu hiện có gắn chặt một game (Hearthstone, cờ, màn chơi) |

### 1.2 Phát biểu (không phụ thuộc game)
Cho một game bất kỳ có **mô phỏng tất định** M(θ, chính sách, seed), trong đó θ là vector tham số thiết kế có khai báo
(giá trị gốc θ₀, biên, bước làm tròn, ràng buộc), và mỗi trận cho biết **mỗi phe gồm những thành phần nào** cùng **kết quả**.
Tìm θ* gần θ₀ sao cho đóng góp sức mạnh đã khử nhiễu Δ của mọi thành phần ≈ 0, chỉ số hệ thống nằm trong mục tiêu,
không tạo lệch mới, và đứng vững trên seed chưa dùng. Công cụ chỉ **đề xuất**; người thiết kế duyệt.

### 1.3 Câu hỏi nghiên cứu (khung thực nghiệm chương 5–6)
- **RQ1 – Đo:** Bradley–Terry có biến kiểm soát phát hiện thành phần lệch chính xác hơn tỉ lệ thắng / top-4 thô bao nhiêu?
- **RQ2 – Quy trách nhiệm:** công cụ có chỉ đúng thành phần và tham số gốc khi lệch được cài có chủ đích không?
- **RQ3 – Tối ưu:** cùng ngân sách mô phỏng, greedy có hãm / CMA-ES / tối ưu Bayes đạt hàm lỗi bao nhiêu, đổi bao nhiêu tham số?
- **RQ4 – Tổng quát:** cùng lõi, không sửa code lõi, có đạt bộ kiểm định (cài lệch V6, khôi phục V7) trên TFT và cả 3 cấu hình Toy không?
  Viết một adapter tốn bao nhiêu (số dòng, số giờ – đo trên adapter TFT và Toy)?
- **RQ5 – Kiểm chứng:** bản đề xuất cho Pixel Beast Tactics có giảm lệch trên holdout mà không hỏng chỉ số hệ thống?
  (Phụ, nếu adapter có nhiều mức chính sách: kết luận có giữ nguyên giữa mức yếu / chuẩn / giỏi không.)

---

## 2. Kiến trúc – lõi chung + adapter

```
            ┌──────────────────────────── BalanceKit (lõi, Python, KHÔNG biết game nào) ───────────────────────────┐
 project ─► │ [Đo] Bradley–Terry + biến kiểm soát, CI cụm, BH, nhãn  →  Δ từng thành phần + chỉ số hệ thống         │
 .toml      │ [Quy trách nhiệm] tương tác thành phần × nhãn (tag), độ đàn hồi tham số (CRN)                          │
            │ [Tối ưu] greedy có hãm | CMA-ES | Bayes – cùng giao diện, cùng ngân sách, ràng buộc khai báo           │
            │ [Kiểm định] V1–V10, cài lệch/khôi phục, holdout                                                        │
            │ [Báo cáo] report.md + report.html + proposal.json                                                       │
            └───────────────▲──────────────────────────────┬────────────────────────────────────────────────────────┘
                            │ schema.json, records.jsonl,   │ overrides.json, seeds, policy
                            │ metrics.json                  ▼
            ┌───────────── Giao thức adapter (tiến trình con, JSON – viết bằng ngôn ngữ nào cũng được) ──────────────┐
            │  TFT: BalanceSim adapter tft (C#, game thật)    │    Toy: python (đáp án biết trước, 3 cấu hình)        │
            └────────────────────────────────────────────────────────────────────────────────────────────────────────┘
```

Nguyên tắc:
- **Lõi không import code game, không có tên tướng/tộc/hệ nào trong code lõi.** Có test kiểm tra (quét import + chạy toàn bộ
  test lõi chỉ với adapter Toy).
- **Một nguồn luật duy nhất cho mỗi game:** adapter gọi đúng code của game (TFT: link thẳng `Logic`), không viết lại luật.
- **Tất định + CRN:** cùng θ + seed → cùng `records.jsonl` từng byte; so hai θ luôn dùng cùng bộ seed. Adapter phải đảm bảo.
- Lõi viết bằng Python (tận dụng `py/balance/stats.py`, `optimize.py`; Optuna, `cma`). Mô phỏng nặng nằm ở adapter.

---

## 3. Hợp đồng adapter (cái gì game phải cung cấp)

Spec đầy đủ viết ở `Tools/Balance/py/balancekit/ADAPTER_SPEC.md` khi làm G0; tóm tắt:

| Lệnh | Vào | Ra | Bắt buộc |
|---|---|---|---|
| `describe` | – | `schema.json` | ✔ |
| `simulate` | `--overrides f.json --seed s --n N [--policy p]` | `records.jsonl`, `metrics.json` | ✔ |
| `simulate --pairs f.json` | danh sách ghép cặp cố định | như trên | tuỳ chọn (tăng tốc đo độ đàn hồi, kiểu `combat-eval --real`) |
| `clone <component>` | – | thêm bản sao thành phần (cho V4) | tuỳ chọn |

**`schema.json`** – mọi khái niệm game được quy về 4 thứ:
- `components[]`: thứ có thể lệch (tướng, mốc tộc/hệ, trang bị, lá bài, nhân vật…): `id`, `kind`, `tags[]` (vd tướng mang tag tộc/hệ của nó).
- `params[]`: `id`, `component`, `value` (θ₀), `min`/`max`, `step` (làm tròn), `locked`, `group`.
- `constraints[]` (kiểu có sẵn trong lõi): `max_step_pct` mỗi vòng, `max_drift_pct` tổng, `order` (giữ thứ tự một nhóm tham số,
  vd máu theo hệ), `tie` (đổi cùng tỉ lệ, vd 3 mức sao của một kỹ năng), `max_components_per_round`.
- `metrics[]`: chỉ số hệ thống + khoảng mục tiêu (vd số vòng TB, tỉ lệ hoà). `policies[]` (≥ 1) và `default_policy`.

**`records.jsonl`** – một dòng một cuộc đấu:
```json
{"group": "g000123", "kind": "duel|ffa",
 "sides": [{"x": {"champ:ari": 3, "trait:mage@4": 1}, "cov": {"value": 34, "level": 7, "round": 15}, "policy": "normal"}, ...],
 "outcome": {"winner": 0} | {"draw": true} | {"ranks": [3, 1, 2, ...]}}
```
`x` = thành phần (có trọng số, vd 1/3/9 theo sao); `cov` = biến kiểm soát do game tự chọn; `group` = cụm (ván) cho CI.
Lõi xử lý cả 1v1 (`duel`) và nhiều người (`ffa` → tách cặp theo hạng, CI theo cụm).

**Kiểm tra hợp chuẩn:** `balancekit check-adapter <lệnh>` chạy tất định (V1), đúng schema, override đổi đúng số,
mỗi thành phần xuất hiện đủ. Adapter mới qua được lệnh này là dùng được với toàn bộ lõi.

---

## 4. Game thử nghiệm (bằng chứng tổng quát – RQ4)

| Adapter | Cấu trúc | Thành phần | Kết quả | Vì sao chọn |
|---|---|---|---|---|
| **Toy `pick`** (Python, `balancekit/adapters/toy.py`) | 1v1, mỗi phe chọn 1 nhân vật (kiểu game đối kháng/MOBA chọn tướng) | 16 nhân vật | duel | **Có đáp án**; dạng đơn giản nhất |
| **Toy `deck`** | 1v1, mỗi phe một bộ 8 thành phần từ 24 (kiểu thẻ bài) + tag tương tác | 24 thành phần + 6 tag | duel | Có đáp án; có tương tác, có biến kiểm soát |
| **Toy `ffa`** | 8 người, đội theo tag, có biến tài nguyên gây thiên lệch sống sót | 30 thành phần + 8 tag | ffa (hạng) | Có đáp án; tái hiện cái bẫy của TFT ở quy mô nhỏ |
| **TFT** (`BalanceSim adapter tft`, Pixel Beast Tactics) | 8 người, bàn lục giác, tộc/hệ, trang bị | 30 tướng, 24 mốc tộc/hệ, 15 đồ ghép | duel theo trận PvP, ffa theo ván | Game chính, khó nhất, dùng cho RQ1–RQ3, RQ5 |

Đo chi phí viết adapter (dòng code, giờ) cho TFT và Toy để trả lời "áp dụng cho game mới tốn bao nhiêu".
Giới hạn ghi trong báo cáo: chỉ có **một game thật**; Toy chứng minh lõi không phụ thuộc cấu trúc game, không thay được game thật thứ hai.

---

## 5. Các mô-đun lõi

### 5.1 Đo sức mạnh đã khử nhiễu
- **Không dùng tỉ lệ thắng thô để kết luận** (chỉ làm đường cơ sở cho RQ1).
- P(phe i thắng j) = σ(β·(xᵢ − xⱼ) + γ·(covᵢ − covⱼ)). Phạt L2, sai số cụm theo `group`. Quy β → **Δ = điểm % tỉ lệ thắng**
  so với phe trung bình cùng biến kiểm soát.
- Nhãn mặc định (sửa được trong `project.toml`; dải không đối xứng kiểu LoL, phía yếu chặt hơn):

| Nhãn | Điều kiện |
|---|---|
| OP | Δ > +5, hoặc Δ > +3 khi tỉ lệ dùng ≥ 2× trung bình cùng `kind` |
| Theo dõi | +3 < Δ ≤ +5 hoặc −4 ≤ Δ < −2 (chỉ báo cáo) |
| Yếu | Δ < −4 |

  Điều kiện dán nhãn: ≥ 300 lượt, CI 95% không chứa 0 **sau hiệu chỉnh Benjamini–Hochberg**.
- Đã cài (G1): nhóm `kind` có tổng trọng số cố định mỗi phe (vd luôn 6 quân) chỉ xác định tới một hằng số → Δ so với trung bình
  theo tỉ lệ dùng; lệch đồng đều theo biến kiểm soát (mọi quân đắt cùng mạnh) bị coi là thiết kế. Phạt L2 mặc định λ = 1;
  co rút Bayes thực nghiệm là tuỳ chọn (ablation trong `reports/bk-g1/`: ít nhãn oan hơn nhưng bỏ sót nhiều hơn).
- Chỉ số hệ thống: lấy từ `metrics.json` của adapter + **độ đa dạng** do lõi tính = exp(entropy) của thành phần/tag chiếm ưu thế ở phe thắng.

### 5.2 Quy trách nhiệm
- **Thành phần:** số hạng tương tác thành phần × tag của chính nó (tag do schema khai báo). Thành phần chỉ lệch khi tag bật → sửa tag-thành phần.
- **Tham số:** độ đàn hồi e = ΔWR / Δp, đổi ±10% từng tham số của thành phần bị gắn nhãn, chạy CRN (cùng seed) qua `simulate`
  (hoặc `--pairs` nếu adapter hỗ trợ). Chọn tham số |e| lớn mà không vi phạm ràng buộc.

### 5.3 Tối ưu (so sánh 3 phương pháp – RQ3)
- Hàm lỗi chung: L(θ) = Σ wᵢ·Δᵢ² + λ₁·max(0, D₀ − D) + λ₂·Σ|θ − θ₀|/θ₀ + phạt chỉ số hệ thống ngoài mục tiêu (wᵢ ∝ số lượt).
- Ràng buộc chỉ lấy từ `schema.json` (mục 3). Chạm giới hạn mà vẫn lệch → nhãn **"cần sửa thiết kế"**.
- Cùng giao diện `Optimizer.propose(state) → θ`, cùng ngân sách **số trận mô phỏng**:
  1. **Greedy có hãm (đường cơ sở):** Δp = −0,6·Δ/e; giữ nếu L giảm ≥ min-gain trên cùng seed; đồng thuận 3 lần chạy khác seed.
     Chuyển ý từ `BalanceSim/AutoBalance.cs` (bản SAP cũ) sang Python, bỏ phần riêng SAP.
  2. **CMA-ES** trên vector tham số của các thành phần bị gắn nhãn (khung ở `py/balance/optimize.py`).
  3. **Tối ưu Bayes** (Optuna TPE): mỗi lần đánh giá đắt → mô hình thay thế chọn điểm thử tiếp.
- Hai tầng đánh giá nếu adapter có `--pairs`: vòng trong nhanh (chỉ trận ghép sẵn), vòng ngoài ván đầy đủ đo Δ.

### 5.4 Kiểm định (bắt buộc trước khi tin bất kỳ con số nào) – chạy được cho mọi adapter

| # | Kiểm tra | Đạt khi | Cần gì ở adapter |
|---|---|---|---|
| V1 | Tất định | cùng θ + seed → `records.jsonl` giống từng byte | – |
| V2 | Công bằng ghế | mọi ghế cùng chính sách → mỗi ghế ngang nhau ± CI | ffa/duel có ghế |
| V3 | A/A | hai lần chạy khác seed cùng θ → dương tính giả ≈ 5%; đo nhiễu nền của L | – |
| V4 | Nhân bản | bản sao y hệt một thành phần → cùng Δ | `clone` (bỏ qua nếu không có) |
| V5 | Hai thước đo | Δ hồi quy khớp hướng với tỉ lệ thắng thô ở thành phần ít nhiễu | – |
| V6 | **Cài lệch** | lõi tự tăng/giảm 6 thành phần ±20% qua overrides → gắn nhãn đúng hướng; precision/recall, AUC | – |
| V7 | **Khôi phục** | tối ưu đưa 6 thành phần bị cài về trong ±5% số gốc, không đổi oan thành phần khác | – |
| V8 | Ổn định | 3 lần chạy khác seed → cùng đề xuất | – |
| V9 | Thang chính sách | chính sách khai báo yếu < chuẩn < giỏi khi đấu chung | ≥ 2 `policies` (bỏ qua nếu không có) |
| V10 | Theo chính sách | bảng Δ thành phần × chính sách | ≥ 2 `policies` |

V6/V7 do lõi tự sinh lệch bằng overrides nên **chạy được trên mọi game không cần viết thêm gì** – đây là phép đo chính cho RQ4.
Tiêu chí chấp nhận một bản đề xuất (holdout seed chưa dùng, so với gốc): số thành phần OP/Yếu giảm, **không có nhãn mới**,
max |Δ| và độ lệch chuẩn Δ giảm, đa dạng không giảm quá 10%, chỉ số hệ thống trong mục tiêu, cải thiện vượt nhiễu nền V3.

---

## 6. Người chơi giả – không phải phần nghiên cứu

- Lõi chỉ cần **chính sách do adapter cung cấp**, có thể là bot luật đơn giản. BalanceKit không chứa, không huấn luyện AI.
- TFT adapter: bot pha chuẩn bị Dễ / Thường / Khó (`TftBot`) + AI giao tranh **L1 cố định** cho mọi phe. Chuẩn = Thường.
- **Dừng phát triển AI tướng:** không huấn luyện lại L2/RL, không thêm brain, không chạy thêm thí nghiệm L0/L1/L2. Kết quả M7/M10
  đã có giữ nguyên và chỉ trình bày ngắn (phụ lục / một mục) vì phiếu giao nhiệm vụ có yêu cầu.
- Giới hạn ghi trong báo cáo: bot không chơi giống người; kết luận cần đối chiếu chơi thử khi có điều kiện.

---

## 7. Đầu ra và lệnh (G0 đã có `check-adapter`, `describe`, `simulate`; các lệnh khác là đề xuất)

```bash
cd Tools/Balance/py                                         # lõi chỉ cần Python ≥ 3.11 + numpy (không cần uv)
python -m balancekit check-adapter --project ../projects/toy-deck.toml   # C1–C8 hợp chuẩn adapter   [G0 ✔]
python -m balancekit simulate --project ../projects/toy-ffa.toml --seed 1000 --n 2000 --out ../runs/x  [G0 ✔]
python -m balancekit measure  --project ../projects/tft.toml --n 2000 --seed 4   # Δ + nhãn + chỉ số hệ thống (G1)
python -m balancekit validate --project ../projects/toy-ffa.toml --suite all     # V1–V10 (G3)
python -m balancekit balance  --project ../projects/tft.toml --optimizer greedy|cmaes|bayes --budget 20000 --seed 1  (G5)
python -m balancekit report   ../runs/tft-balance-b1          # report.md + report.html (G8)
python -m unittest discover -s tests -p "test_bk_*.py"       # test lõi
```
Game khai báo trong `Tools/Balance/projects/<game>.toml` (lệnh adapter, ngưỡng nhãn, trọng số hàm lỗi, seed).
Đầu ra `runs/<game>-<lệnh>-<tên>/`: `report.md`, `report.html`, `proposal.json` (overrides đề xuất), `records.jsonl`.
Bản commit vào `Tools/Balance/reports/bk-*/`.

---

## 8. Danh sách việc (theo thứ tự phụ thuộc)

Làn LOGIC trừ khi ghi khác. Mỗi mục xong: test, đánh dấu ở `ROADMAP_TFT.md` M11, kết quả vào `Tools/Balance/reports/`.

| # | Việc | File chính | Xong khi |
|---|---|---|---|
| G0 | Hợp đồng adapter: `ADAPTER_SPEC.md`, đọc/kiểm `schema.json` + `records.jsonl`, `check-adapter`, adapter **Toy** có đáp án, khung CLI `balancekit` | `py/balancekit/` (mới) | Toy qua `check-adapter`; test quét import: lõi không chứa gì riêng game |
| G1 | Đo 5.1: Bradley–Terry + biến kiểm soát, duel + ffa, CI cụm, BH, nhãn, chỉ số hệ thống | `balancekit/measure.py`, dùng lại `py/balance/stats.py` | trên Toy: Δ ước lượng khớp đáp án (tương quan ≥ 0,95), V3 + V5 đạt |
| G2 | Adapter **TFT**: AB0 (bảng số theo catalog của trận – `TftCatalog` giữ `AbilityNumbers/TraitNumbers/ItemNumbers`, engine hết dùng `*.Default`, `CatalogOverrides` từ JSON) + `describe` / `simulate` | `Logic/Tft/EffectNumbers.cs`, `TftCatalog.cs`, `Combat/*`; `BalanceSim/Adapters/Tft*.cs` | test Logic: mặc định cho nhật ký giống hệt bản cũ (1200 trận), override đổi đúng số, hai catalog song song không lẫn; `check-adapter` đạt |
| G3 | Kiểm định 5.4 V1–V10 chung | `balancekit/validate.py` | chạy trên Toy + TFT, báo cáo `reports/bk-validate/` |
| G4 | Quy trách nhiệm 5.2 | `balancekit/attribute.py` | V6 đạt trên Toy + TFT (precision/recall) |
| G5 | Tối ưu 5.3: greedy + CMA-ES + Bayes, ràng buộc từ schema | `balancekit/optimize/` | V7 đạt trên Toy + TFT; bảng RQ3 |
| G7 | Thực nghiệm: V6/V7 trên TFT + 3 cấu hình Toy (RQ4), so 3 bộ tối ưu (RQ3), đề xuất + holdout cho TFT (RQ1, RQ5) | – | `reports/bk-rq*/`; người duyệt quyết định chép số TFT, ghi nhật ký cuối `GAME_DESIGN_TFT.md` |
| G8 | Báo cáo HTML chung (bảng Δ, trước/sau, hội tụ, nhãn "cần sửa thiết kế") + hướng dẫn viết adapter | `balancekit/report.py`, `ADAPTER_SPEC.md` | mở được `report.html` cho TFT và Toy |
| G9 | (nếu kịp) Surrogate lọc ứng viên; đối chiếu telemetry online TFT | `balancekit/surrogate.py` | có/không surrogate cùng ngân sách |

**Ngoài phạm vi:** mọi việc thêm cho AI tướng (RL, brain mới, huấn luyện lại L2); LLM advisor; tự chép số vào code;
cân bằng kinh tế / tỉ lệ cửa hàng (chỉ theo dõi qua chỉ số hệ thống); tự đổi luật/cơ chế; adapter cho game ngoài repo
(chỉ viết hướng dẫn); màn "Balance report" trong Unity (thay bằng `report.html`).

---

## 9. Lịch (hạn nộp 12/01/2027, số tuần theo `ROADMAP_TFT.md`)

| Tuần | Ngày | Việc |
|---|---|---|
| 8 | 12–17/11 | G0, bắt đầu G1 |
| 9 | 18–24/11 | G1, G2 |
| 10 | 25/11–01/12 | G3, G4 |
| 11 | 02–08/12 | G5 · **song song: game lên kênh thử kín Google Play trước 09/12** |
| 12 | 09–15/12 | G7 |
| 13 | 16–22/12 | G7, G8 (G9 nếu dư) |
| 14–16 | 23/12–12/01 | Viết báo cáo, slide, video demo |

Nếu trễ: cắt theo thứ tự G9 → G8 phần HTML (giữ `report.md`) → Bayes trong G5 (giữ greedy + CMA-ES).
(G6 – adapter SAP – đã bỏ ngày 2026-11-13; số G giữ nguyên để không lệch tham chiếu.)

---

## 10. Quy tắc cho agent khi code phần này
- `balancekit` (lõi) **không** đọc file trong `Assets/`, không chứa id/tên thành phần của game nào; mọi thứ qua adapter.
- Luật/engine nằm trong `Logic` (C# thuần, `IRandom`, có test). Adapter C# chỉ chuyển đổi dữ liệu, không thêm luật.
- Không sửa `TftCatalog.Default` / `EffectNumbers` / `configs/base.json` để thử; luôn dùng overrides. Chỉ chép số sau khi người duyệt.
- Mọi so sánh hai θ: cùng bộ seed. Ván i dùng seed S+i nên các lần chạy chỉ độc lập khi dải seed không chồng nhau: dùng khối
  `balancekit/seeds.py` – phát triển `dev(k)` = 1.000.000 + k·10⁶ (k < 3), báo cáo `report(k)` = 4.000.000 + k·10⁶,
  holdout `holdout(k)` = 100.000.000 + k·10⁶. (Quy ước cũ "1–3 / 4+ / 100+" sai: các lần chạy trùng gần hết ván.)
- Mọi con số đưa vào báo cáo kèm: game, bộ seed, số trận, chính sách, CI.
- Đổi luật giao tranh/ngẫu nhiên → `/smoke-check full`; đổi số liệu TFT → `/balance-check` trước và sau.

## 11. Liên hệ với phần đã làm
| Phần cũ | Vai trò mới |
|---|---|
| Engine tất định TFT, `BalanceSim run`, `combat-eval --real` | Nền của adapter TFT (`simulate`, `--pairs`) |
| Bản SAP: `AutoBalance.cs`, `Validation.cs`, `py/balance/*` (đóng băng) | Chỉ lấy ý/mã chuyển vào lõi (greedy + đồng thuận, sai số cụm); không làm adapter SAP |
| Bot Dễ/Thường/Khó, AI L1 | Chính sách của adapter TFT |
| AI L0/L2, RL, thí nghiệm M10 | Đóng băng; trình bày ngắn cho đúng phiếu giao nhiệm vụ |
| Cân bằng tay lượt 1–2 (`tft-balance-v1.md`, `-v2-hard.md`) | Đường cơ sở "cân bằng thủ công"; ví dụ thiên lệch sống sót cho RQ1 |
| Online + telemetry | Nguồn dữ liệu thật cho G9 |

## 12. Việc người làm đồ án phải tự quyết
- Xin ý kiến thầy hướng dẫn về đổi trọng tâm và tên đề tài. Gợi ý: *"Xây dựng bộ công cụ tự cân bằng tham số cho trò chơi đối kháng
  dựa trên mô phỏng và thống kê, thử nghiệm trên trò chơi auto-battler Pixel Beast Tactics"*.
- Phiếu giao nhiệm vụ còn yêu cầu Google Play và 3 mức AI: Google Play vẫn làm (kênh thử kín trước 09/12); 3 mức AI đã xong, chỉ trình bày ngắn.
