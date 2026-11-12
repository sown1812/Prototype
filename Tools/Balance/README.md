# Tools/Balance – công cụ tự cân bằng

Thiết kế tổng hiện hành: **`AUTO_BALANCE.md`** – BalanceKit, bộ công cụ tự cân bằng dùng chung nhiều game (lõi `py/balancekit/`, adapter TFT trong `BalanceSim`, Toy trong Python; đang xây theo `ROADMAP_TFT.md` M11). Bắt đầu nhanh: `cd py && python -m balancekit check-adapter --project ../projects/toy-deck.toml`; test lõi `python -m unittest discover -s tests -p "test_bk_*.py"`; đo `python -m balancekit measure --project ../projects/toy-ffa.toml --n 10000` (nghiệm thu: `python -m experiments.bk_g1_toy` → `reports/bk-g1/`); viết adapter cho game mới: `py/balancekit/ADAPTER_SPEC.md`. Các lệnh dưới đây là công cụ cũ, sẽ thành phần ruột của adapter TFT. Thiết kế bản SAP cũ: `Docs/legacy-sap/BALANCE_AI.md`. Làn sở hữu: LOGIC.

## Bản TFT (M5) – `run`
Chạy ván 8 bot (`TftMatch` + `TftBot`) song song bằng đúng code Logic; ván i dùng seed `seed + i`, cùng tham số → cùng kết quả.

```bash
cd Tools/Balance/BalanceSim
dotnet run -c Release -- run --games 2000 --bots normal        # ~170 ván/giây
#   --bots mixed            (ghế Easy, Normal, Hard, Normal lặp lại – so mức khó)
#   --bots easy,hard        (danh sách theo ghế, lặp lại cho đủ 8)
#   --seed 1 --out ../runs/tft-<bots>
```
Output `runs/tft-<bots>/`: `summary.md` (số vòng TB, tỉ lệ trận PvP hoà, độ dài giao tranh; top-4 / nhất / hạng TB theo mức bot, tộc/hệ theo mốc, tướng – tính theo đội trên sân lúc bị loại hoặc kết thúc ván) và `games.jsonl` (mỗi ván: hạng, cấp, đội, tộc/hệ từng ghế). Bản đã chạy: `reports/tft-m5-normal.md`.

## Bản TFT (M7) – `combat-eval`
Đấu các brain giao tranh trên bộ đề cố định theo seed (cặp đội ngẫu nhiên 8 tướng, xếp như bot). Mỗi cặp đội (X, Y) và mỗi cặp brain đánh 4 trận: đổi đội, đổi phe – loại lệch đội hình và lệch phe; cùng seed trận cho mọi cặp brain.

```bash
dotnet run -c Release -- combat-eval --brains rule,utility --pairs 200 --seed 1
#   --size 8 --star 2   (cỡ đội, số sao)   --out ../runs/combat-eval-<brains>
```
`report.md`: Elo (Bradley–Terry, brain đầu neo 1000), µs mỗi quyết định, điểm từng cặp + Wilson CI 95%, tỉ lệ hoà, độ dài trận. Bản đã chạy: `reports/combat-eval-rule-utility.md`. Thử trọng số: `CombatEval.Evaluate(new Func<IUnitBrain>[] { … }, CombatEval.MakeSet(300, seed), seed)` với `new UtilityBrain(role => …) { HoldMs = … }`.

## Bản TFT (M10) – `ai-experiments`
Bộ thí nghiệm cho báo cáo: L0/L1/L2 vòng tròn, theo cỡ đội, theo sao, nâng AI cho một vai trò, hành vi theo vai trò, ván 8 người (4 ghế brain thử, 4 ghế L0).
```bash
dotnet run -c Release -- ai-experiments --seed 4 --pairs 300 --games 1000      # ~3 phút → runs/ai-experiments/ (report.md + CSV)
dotnet run -c Release -- ai-experiments --only full --rl <policy.json> --games 1500   # chỉ ván 8 người – chọn model L2
dotnet run -c Release -- combat-eval --brains rule,utility,rl:<policy.json> --real 150 --pairs 300   # bộ đề cặp đội thật từ ván bot
cd ../py && uv run python -m combat.plots ../runs/ai-experiments ../reports/m10-ai   # hình PNG cho báo cáo
```
Bản đã chạy + nhận xét: `reports/m10-ai/README.md`.

## Bản TFT (M7) – AI giao tranh L2: `combat-serve` + `py/combat/`
Môi trường RL dùng đúng engine giao tranh: mỗi env chạy trận trên một luồng, phe học dùng brain proxy dừng ở mỗi quyết định; một bước RL = một quyết định của một tướng, mọi tướng chung một chính sách. Quan sát (218 số: bản thân + 4 đồng minh + 4 địch gần nhất, toạ độ quay theo phe, chỉ số máu/công/tốc đánh/giáp/AP), mask và 20 hành động nằm trong Logic (`Combat/CombatObs.cs`) để `RlBrain` trong game dùng đúng mã hoá lúc huấn luyện. Thưởng: ½ × Δ(phần máu địch mất − phần máu mình mất) mỗi bước, cuối trận +1 thắng / −1 thua / −0.5 hoà.

```bash
cd Tools/Balance/BalanceSim && dotnet build -c Release          # py gọi thẳng bin/Release/.../BalanceSim.exe
cd ../py
uv run python -m combat.train --name v1 --steps 5000000 --envs 32   # PPO từ số 0 (~10.000 bước/giây) – kẹt dưới L0
uv run python -m combat.bc --name bc2 --samples 1000000 --dagger 2   # học bắt chước UtilityBrain + DAgger
uv run python -m combat.train --name v2 --resume ../runs/combat-bc2/model.zip --lr 1e-4 --ent 0.003 --steps 5000000 --start-progress 0.25
uv run python -m combat.train --eval ../runs/combat-v2/policy.json  # chỉ đánh giá
uv run python -m combat.train --name v3 --resume ../runs/combat-v2/model.zip --init-policy ../models/combat-l2.json     --lr 1e-4 --lr-final 2e-5 --ent 0.003 --steps 3000000 --start-progress 0.25 --eval-pairs 0   # học tiếp từ policy JSON, lr giảm dần
cd ../BalanceSim && dotnet run -c Release -- rl-check --policy ../runs/combat-v1/policy.json   # C# so với ONNX
```
Đối thủ trong lúc học: RuleBrain, UtilityBrain và checkpoint cũ (`rl:<ckpt.json>`, 20%). Đầu ra `runs/combat-<name>/`: `train.jsonl` (đường cong học), `pool/`, `model.zip`, `policy.json` (trọng số MLP cho `RlPolicy.FromJson`), `policy.onnx`, `eval.md`; bản dùng trong game: `models/combat-l2.json` (checkpoint 2.1M bước của v2, chọn bằng combat-eval rồi kiểm lại trên bộ đề khác). `combat-eval --brains rule,utility,rl:<policy.json>` đánh giá bất kỳ checkpoint nào. Kết quả và nhận xét: `reports/combat-l2.md`.

Chỉnh tham số bot (`BotProfile`) để thử: tạo `new TftBot(diff, rng, profile)` – cách đo đã dùng ở M5 là 4 ghế gốc vs 4 ghế biến thể, 600 ván.

**Đóng băng (bản kiểu Super Auto Pets cũ):** các mục dưới đây (`run-legacy`, `autobalance`, `compare`, `validate`, `serve`, phân tích LightGBM/LLM/CMA-ES) không còn trong quy trình TFT; giữ để tham khảo và cho báo cáo.

## BalanceSim (B2)
.NET console, link thẳng code `Assets/_Game/Scripts/Logic` – luật chơi giống hệt game/server.
Chạy `Match` 4 người (kho chung, ghost) toàn bot, song song; ván i dùng seed `seed + i` nên hai config chạy cùng seed được so trên cùng bộ ván (Common Random Numbers). Cùng config + seed → output giống hệt.

```bash
cd Tools/Balance/BalanceSim
dotnet run -c Release -- export-config                       # UnitData .asset + số mặc định → configs/base.json
dotnet run -c Release -- run-legacy --config ../configs/base.json --games 4000 --seed 1
#   --agents heuristic,heuristic0   (luân phiên theo ghế; heuristic0 = không reroll)
#   --agents search                 (SearchAgent – nên dùng cho số liệu cân bằng; ~8 ván/giây)
#   --warmup 400 --ghost-iters 2    (search: số ván gom bóng; lượt 1 bóng = heuristic, lượt sau = chính agent)
#   --out ../runs/<tên>             (mặc định runs/<version>)
#   --battles                       (ghi cả từng trận vào games.jsonl – file lớn)
```

Sửa số để thử: copy `configs/base.json` → `configs/v2.json`, đổi `version`, `units[].attack/health`, `abilities.<id>.value/count`, `economy.*`; `enabled: false` để bỏ quân khỏi pool. Chưa tự áp ngược vào `.asset` (B1).

## Output (`runs/<version>/`)
- `summary.md` – bảng đọc nhanh. Chỉ số chính **Thắng trận**: tỉ lệ thắng ở các trận chỉ một bên có quân đó (bỏ hoà), mục tiêu 45–55%. Cột **Hạng** chỉ so trong cùng tier (tier cao bị lệch vì người sống lâu mới có).
- `games.jsonl` – mỗi dòng một ván: hạng, máu, đội cuối, số vòng mỗi quân ra sân (+ từng trận nếu `--battles`). Đầu vào cho phân tích Python (B3).
- `config.json` – bản config đã chạy.

## Auto-balance (B5)
```bash
dotnet run -c Release -- autobalance --config ../configs/base.json --version v2-auto --iters 6 --games 600
#   --agents search (mặc định) | heuristic (thử nhanh, vài giây – số liệu kém tin cậy hơn)
#   --max-delta 2 (mỗi chỉ số đổi tối đa ±2 so với gốc) · --units-per-step 4
```
Mỗi vòng: chọn tối đa 4 quân bị đánh dấu MẠNH/YẾU lệch nhất → mạnh: giảm chỉ số lớn hơn, yếu: tăng chỉ số nhỏ hơn; hết biên thì chỉnh `abilities.<id>.value`. Chạy lại cùng seed; hàm lỗi (Σ(wr−50%)² theo quân + theo tier + phạt hoà > 10%) giảm thì giữ, không thì thử riêng thay đổi lệch nhất, vẫn không thì bỏ và không thử lại thay đổi đó.
Khoá quân/kỹ năng không cho đổi: `"locked": true` trong config.

Chỉ giữ thay đổi khi hàm lỗi giảm ≥ `--min-gain` (0.003); cuối lần chạy kiểm định gốc vs mới trên `--holdout` (1000) ván seed khác. Kiểm định riêng: `compare --config A.json --against B.json`.

Kết quả: `configs/<version>.json` + `runs/<version>/autobalance.md` (bảng trước/sau, quân **cần sửa thiết kế** vì hết biên chỉnh số, nhật ký từng vòng). Người duyệt rồi mới chép số vào UnitData (B1 sẽ tự động hoá bước chép).

## Phân tích ML (B3 + B6) – `py/`
Python (uv). Cần chạy sim với `--battles` (ghi từng trận).

```bash
cd Tools/Balance/BalanceSim
dotnet run -c Release -- run-legacy --config ../configs/base.json --games 3000 --agents search --battles --out ../runs/b3-search
cd ../py
uv sync                                         # lần đầu: numpy, pandas, lightgbm, shap...
uv run python -m balance ../runs/b3-search      # ~2 phút; --no-surrogate = chỉ B3 (vài giây)
uv run python -m balance ../runs/b3-search --publish   # chép report sang reports/<run>-analysis.md (commit)
uv run pytest -q
```

Output trong thư mục run: `report.md`, `report.json` (cho optimizer / LLM advisor B7), `surrogate_model.txt` (LightGBM).

**B3 – `metrics.py`.** Hồi quy logistic Bradley–Terry trên `φ(A) − φ(B)`: mỗi quân có hệ số "số con" và "mỗi cấp thêm", phạt L2, Newton + line search, sai số **cluster-robust theo ván** (các trận trong một ván không độc lập). Hệ số quy ra **Elo so với trung bình cùng tier** (trọng số theo tần suất):
- `Elo hiệu dụng` (chỉ số chính, ở cấp TB thực tế), `Elo Lv1`, `Elo/cấp` – tách được quân "mạnh vì gộp" (Chuột, Cá chép) khỏi quân mạnh sẵn.
- Fit riêng theo dải vòng 1–4 / 5–8 / 9+ → mạnh sớm / mạnh muộn.
- Đánh dấu MẠNH/YẾU khi |Elo| > 35 (≈55%) và CI không chứa 0; ghi chú khi win rate thô (`summary.md`) kết luận khác – lệch do quân đi cùng / cấp / vòng.
- Meta: tỉ lệ hoà, lợi thế bên A, đa dạng đội vô địch (exp entropy "lõi 3 quân"), tỉ lệ dùng, hạng TB.

**B6 – `surrogate.py`.** Dữ liệu nhân đôi đối xứng (A,B,y)+(B,A,1−y), hoà = hai dòng trọng số 0.5, chia train/valid/test **theo seed ván**.
- Mô hình đầy đủ (107 đặc trưng: số con mỗi quân, từng ô – quân (categorical)/công/máu/cấp, tổng chỉ số, vòng) → so log-loss/AUC/Brier/ECE với Bradley–Terry; SHAP → **ô đứng ưa thích** (khử hai chiều quân × ô).
- Mô hình combo (chỉ số con mỗi quân) → **SHAP interaction**: cộng hưởng cùng đội và khắc chế đối đầu.
- Mỗi cặp được **kiểm chứng trên dữ liệu thật** bằng phần dư Bradley–Terry (thắng thật − BT dự đoán, Wilson CI): `xác nhận` / `mâu thuẫn` / `chưa rõ`. Chỉ hành động trên cặp `xác nhận`.

## LLM Advisor (B7) – `py/balance/advisor.py`
Claude (`claude-opus-5-5`, adaptive thinking, effort `high`) đọc `report.md` của một run, tự điều tra bằng tool rồi ghi đề xuất sửa thiết kế cho người duyệt. Cần `ANTHROPIC_API_KEY` (hoặc `ant auth login`).

```bash
cd Tools/Balance/py
uv run python -m balance ../runs/b3-search                  # cần report.json trước
uv run python -m balance.advisor ../runs/b3-search          # --max-sims 10 --max-turns 40 --effort high
uv run python -m balance.advisor ../runs/b3-search --selftest   # chạy thử mọi tool, không gọi API
```

Tool của Claude: `get_unit` (mọi số liệu + combo/vị trí của một quân), `get_ability_source` (mã C# thật của kỹ năng), `get_battles` (trận thật bất ngờ nhất theo Bradley–Terry), `run_sim` (BalanceSim với bản vá số, so với gốc cùng seed rồi chạy B3; heuristic để sàng lọc, search để xác nhận; có giới hạn lượt), `record_proposal` (đề xuất có cấu trúc: loại số/luật/kinh tế, vấn đề, nguyên nhân, patch, bằng chứng, đã xác nhận chưa, rủi ro).

Sau phiên, code (không phải Claude) gộp các patch số thành `configs/<run>-advisor.json` và kiểm định trên **seed holdout** Claude chưa thấy (`--holdout-agents search --holdout-games 600`).
Output: `proposals/<run>.md` + `.json` (commit để duyệt), `runs/<run>/advisor-transcript.jsonl` (toàn bộ hội thoại). Đề xuất luật → làn LOGIC; không có gì tự áp vào game.
Chi phí: in ra cuối phiên (giá Opus 5.5 $4/$20 mỗi 1M token, có prompt caching). Model có thể chuyển sang model dự phòng nếu bị từ chối (`fallbacks: "default"`).

## Kiểm định tính đúng đắn (bắt buộc trước khi áp đề xuất)
```bash
dotnet run -c Release -- validate --config ../configs/base.json            # V1–V8, heuristic, ~6 phút
dotnet run -c Release -- validate --config ../configs/base.json --full     # + V9–V10 dùng SearchAgent
```
Báo cáo: `reports/validation*.md`. Chi tiết từng phép thử và lý do: `Docs/legacy-sap/BALANCE_AI.md` mục 10.

**Cấu hình khuyến nghị khi tạo đề xuất thật** (theo kết quả V7/V8): `autobalance --strategy greedy --restarts 3` – trên phép thử khôi phục, cấu hình này không đổi oan quân nào, còn `batch` một lần đổi oan 5 quân.

`reports/v2-auto.md` / `configs/v2-auto.json` được tạo **trước** khi sửa RNG và CI → không còn hiệu lực, giữ lại để đối chiếu.

## Unity ↔ config (B1)
Unity menu **Game ▸ Balance**:
- **Export config (Unity → JSON)** – UnitData + `Assets/_Game/Data/Balance/balance.json` → file config (định dạng ở trên) để chạy sim/autobalance/advisor.
- **Import config (JSON → Unity)** – hiện danh sách thay đổi để xác nhận → ghi công/máu vào UnitData (Undo được) + ghi toàn bộ config vào `balance.json` (kỹ năng, kinh tế, cờ `enabled`). Server đọc `balance.json` làm bản mặc định và gửi xuống client; build mới mang theo file này.

## Dữ liệu người chơi thật (B10) – `py/balance/telemetry.py`
Server ghi `<DATA_DIR>/telemetry/games-*.jsonl` cùng schema với sim (xem `Server/README.md`).
```bash
cd Tools/Balance/py
uv run python -m balance.telemetry collect <thư mục telemetry> --config ../configs/<bản đang chạy>.json --out ../runs/live-v1 --version v1 [--variant b]
uv run python -m balance ../runs/live-v1                       # B3/B6 trên dữ liệu thật
uv run python -m balance.telemetry compare ../runs/live-v1 ../runs/b3-search-v2   # → runs/live-v1/drift.md
```
`compare`: Elo thật vs sim, **Elo kết hợp** (sim làm prior + sai số mô hình τ, dữ liệu thật cập nhật theo độ chính xác) và cờ **lệch** khi |thật − sim| > 40 Elo ngoài CI (đủ ≥ 300 trận thật) – dấu hiệu bot thiếu chiến thuật hoặc người chơi chưa hiểu quân. A/B: `collect --variant a` và `--variant b` thành hai run rồi so meta (hoà, rms Elo) giữa chúng.

## Tối ưu toàn cục + đồng tiến hoá (B9) – `py/balance/optimize.py`
```bash
cd Tools/Balance/py
uv run python -m balance.optimize run --config ../configs/base.json --name v3-search --agents search8 --games 400 --trials 60
uv run python -m balance.optimize coevolve --config ../configs/base.json --name v3-coevo --rounds 3 --trials 150   # tối ưu heuristic ↔ kiểm định search
```
- Biến: δ nguyên ±2 cho công/máu các quân đang lệch (+ Value kỹ năng riêng của chúng, bỏ giá trị đặc biệt > 20). Mục tiêu = hàm lỗi của AutoBalance (đã trừ nhiễu mẫu) + γ·Σ|δ|. Mỗi lần đánh giá chạy đúng BalanceSim cùng bộ seed (CRN), có cache.
- `--sampler cmaes` (mặc định): CMA-ES có margin cho biến nguyên (`cmaes.CMAwM`), σ khởi đầu nhỏ quanh điểm gốc; mỗi thế hệ sinh `prescreen×λ` ứng viên, **surrogate** (ridge δ → tỉ lệ thắng từng quân, học từ các lần sim) chọn λ ứng viên để sim thật; dừng sớm khi CMA hội tụ. `--sampler tpe`: Optuna TPE, ứng viên bị surrogate loại báo PRUNED.
- **Kiểm định:** so cặp trên 3 seed chưa dùng (`--confirm-seeds`), đạt khi giảm lỗi > 0.003 **và** cận dưới 2 SE > 0, ở cả agent tối ưu lẫn agent mạnh. Không đạt → không ghi `configs/<name>.json`.
- **coevolve:** mỗi vòng tối ưu bằng agent nhanh từ điểm vòng trước, giữ vòng chỉ khi agent mạnh (SearchAgent tự gom bóng theo meta mới) xác nhận trên K seed; dừng khi bị bác hoặc meta ổn định.
- **Bài học đã đo (2026-10-13):** tối ưu bằng `heuristic` làm lỗi theo `search` *tăng* (0.087 → 0.135) – bot đơn giản dẫn sai hướng; một lần chọn theo 1 seed 600 ván search từng cho "cải thiện" giả (0.095 → 0.074, seed độc lập: 0.090 → 0.116). Vì vậy kiểm định nhiều seed là bắt buộc và nên tối ưu bằng agent mạnh (`search8`) hoặc RL.

## RL agent (B8) – `BalanceSim serve` + `py/balance/rl.py`
```bash
cd Tools/Balance/py
uv run python -m balance.rl train --name v1 --steps 3000000 --envs 32           # MaskablePPO, self-play với checkpoint ONNX
uv run python -m balance.rl train --name v2 --resume ../runs/rl/v1/model.zip --steps 7000000
uv run python -m balance.rl eval ../models/rl-v2.onnx --games 1000 [--vs search8]
# dùng như mọi agent khác:
cd ../BalanceSim && dotnet run -c Release -- run --agents rls:../models/rl-v2.onnx,heuristic --games 2000
```
- Môi trường: `BalanceSim serve` (Rl/RlServer.cs) chạy N ván song song trong một tiến trình, giao tiếp JSON-lines; ghế RL ngẫu nhiên, 3 đối thủ chọn mỗi ván (heuristic, bot yếu, checkpoint cũ của chính nó).
- Quan sát 383 số (bàn, shop, đồ ăn, vàng, máu, vòng, bộ đếm lượt) và 74 hành động có mặt nạ – mã hoá ở **một chỗ** (Rl/RlEnv.cs `RlSpec`) dùng cho cả huấn luyện lẫn `RlAgent` (ONNX Runtime) → không lệch giữa train và chạy. Thưởng: ±0.05 mỗi trận, cuối ván theo hạng (+1 / +0.35 / −0.35 / −1).
- ONNX xuất ra được kiểm tra cho cùng logits với PyTorch (onnx ReferenceEvaluator) trước khi dùng; `.json` đi kèm giữ từ vựng quân – đổi roster thì `RlAgent` báo lỗi thay vì chơi sai.
- `rl:` chọn hành động logit cao nhất, `rls:` lấy mẫu (cách policy được huấn luyện – thường mạnh hơn).
