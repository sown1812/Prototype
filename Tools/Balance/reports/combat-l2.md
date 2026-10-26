# AI giao tranh L2 (RlBrain) – thí nghiệm huấn luyện, 2026-10-26

Môi trường: `BalanceSim combat-serve` (đúng engine giao tranh), một bước = một quyết định của một tướng, một chính sách
dùng chung cho mọi tướng. Quan sát 218 số (bản thân + 4 đồng minh + 4 địch gần nhất, toạ độ quay theo phe, chỉ số
máu/công/tốc đánh/giáp/AP), 20 hành động có mask (`CombatObs`). MLP 2 × 128 tanh, MaskablePPO. Thưởng: ½ × Δ(phần máu địch
mất − phần máu mình mất) mỗi bước, cuối trận +1 / −1 / −0.5 (hoà).

Đánh giá: `combat-eval`, cặp đội ngẫu nhiên 8 tướng 2★, 4 trận đối xứng mỗi cặp (đổi đội, đổi phe), hoà tính ½.

## Kết quả

| Bản | Cách học | vs L0 (RuleBrain) | vs L1 (UtilityBrain) | Elo (L0 = 1000) | Bộ đề |
|---|---|---|---|---|---|
| v1 | PPO từ số 0, 5M bước, giáo trình 1v1 → 3v3 → 8v8 | 38.6% | 28.9% | 913 | seed 1, 200 cặp |
| bc1 | Học bắt chước L1, 1M mẫu | 51.6% | 41.5% | 1006 | seed 1, 200 cặp |
| bc2 | + 2 vòng DAgger (3M mẫu) | 55.2% | 45.0% | 1032 | seed 1, 200 cặp |
| v2 cuối | bc2 + PPO 5M bước (lr 1e-4, entropy 0.003, tự đấu 20%) | 52.8% | 46.8% | 1024 | seed 1, 200 cặp |
| **L2 = v2 @ 2.1M bước** | checkpoint tốt nhất của v2 | **54.7%** (51.9–57.5) | **51.6%** (48.8–54.4) | **1042** (L1: 1041) | **seed 2, 300 cặp (kiểm lại)** |

Trên bộ đề kiểm lại, L2 hơn bc2 58.3% (55.5–61.1%): PPO cải thiện thật so với chỉ bắt chước. L2 ngang L1 (chênh không
có ý nghĩa thống kê) và hơn L0 rõ rệt. Forward C# (`RlPolicy`) khớp ONNX: lệch logit tối đa 6.7e-6, cùng hành động
1000/1000 quan sát ngẫu nhiên (`BalanceSim rl-check`). Chi phí ~27 µs mỗi quyết định (L1 ~8 µs, L0 ~0.5 µs).

## Nhận xét
- **PPO từ số 0 kẹt dưới L0.** Đường cong (`combat-curves/v1-scratch.jsonl`) chững ở ~43% thắng đối thủ trộn từ 500k bước.
  Chính sách v1 đi lại gấp 6 lần L0 (0.74 so với 0.12 bước/giây mỗi tướng) mà số đòn đánh không tăng: nó học "lượn" lúc hồi
  đòn. Thêm nữa quan sát bản đầu (173 số) thiếu công/tốc đánh/giáp nên không học được kiểu nhắm "ưu tiên hạ gục" của L1.
- **Sửa:** thêm chỉ số tuyệt đối vào quan sát; "giữ" kéo dài tới lúc đòn đánh hồi xong (không trễ nhịp đánh); khởi tạo bằng
  học bắt chước L1 (khớp thầy 85%) + DAgger để sửa lệch phân phối, rồi PPO tinh chỉnh với learning rate nhỏ.
- **PPO tinh chỉnh tốt lên ở 1–3M bước rồi trôi xuống** (`combat-curves/v2-bc-dagger-ppo.jsonl`; checkpoint 2.1M và 3.3M
  tốt nhất). Khả năng do pool tự đấu toàn checkpoint gần nhau và learning rate cố định – hướng tiếp: giảm dần learning rate,
  giữ L1 làm đối thủ chính, chọn checkpoint bằng combat-eval định kỳ.

## Tinh chỉnh sau lượt cân bằng 1 (2026-10-26) – không thay model
Sau khi đổi số tộc/hệ và 9 kỹ năng (`tft-balance-v1.md`), thử học tiếp L2 3M bước trên số mới: actor khởi tạo từ `combat-l2.json`,
value net của v2, lr 1e-4 giảm tuyến tính về 2e-5, entropy 0.003, giáo trình từ 0.25 (`--init-policy`, `--lr-final`).
Đường cong phẳng 49–52% trước đối thủ trộn (`combat-curves/v3-finetune-balance1.jsonl`).

| | vs L0 | vs L1 | Bộ đề |
|---|---|---|---|
| L2 hiện tại | 56.3% | 53.2% | seed 1, 200 cặp (bộ chọn checkpoint) |
| v3 @ 3M (tốt nhất trên seed 1) | 60.8% | 55.8% | seed 1, 200 cặp |
| L2 hiện tại | 56.0% | 55.3% | **seed 3, 300 cặp (kiểm lại)** |
| v3 @ 3M | 57.7% | 54.6% | **seed 3, 300 cặp** |

Đấu trực tiếp trên seed 3: v3 51.4% (48.6–54.2%) trước L2; Elo 1065 so với 1058. Phần hơn ở seed 1 không lặp lại trên bộ độc lập
(thiên lệch do chọn checkpoint trên chính bộ đó) → giữ `combat-l2.json` (lúc đó là v2, nay ở `combat-l2-v2.json`). Kết luận: L2 không nhạy với đợt cân bằng này; muốn mạnh
hơn cần đổi cách học (đối thủ/thưởng/quan sát), không chỉ học thêm.

## L2 v6 → v7 – học trên đội hình thật, thưởng theo thắng đậm (2026-10-26) – **model hiện dùng (v7)**
Sau lượt cân bằng 2. Vấn đề còn lại của v5: đấu trận hơn L1 nhưng **trong ván 8 người ghế L2 vào top-4 kém ghế L1** (66% so với 77%).

**v6** – từ v5, thêm đối thủ L0 (38% L0 / 47% L1 / 15% tự đấu), lr 5e-5 → 1e-5, 12M bước. Kiểm lại seed 3 (đội ngẫu nhiên): thắng L0 62.4%,
L1 60.5%, Elo 1099, thắng v5 55.3% (52.5–58.1%). Nhưng ván 8 người chỉ lên 71.5%.

**Chẩn đoán** (lệnh mới `combat-eval --real N`: cặp đội của trận PvP trong N ván 8 bot – có đồ, 3★, lệch số tướng):
- Trên đội thật L1 thắng L0 ~70% (đội ngẫu nhiên ~59%): bộ đề cũ đánh giá thấp AI. L2 v6 thắng L1 56% nhưng trước L0 chỉ ngang L1.
- Ván thật trừ máu người thua = mốc vòng + **số sao bên thắng còn sống** → thắng đậm quan trọng; thưởng của L2 chỉ có ±1. L1 giữ quân sống nên thắng đậm hơn.
- Không phải vòng PvE: cả ba brain thắng quái ở mọi vòng.

**v7** – từ v6: 50% trận lấy cặp đội thật (40.000 cặp từ 400 ván bot, `CombatEpisode.Real`), thưởng cuối trận thêm ±0.5 × phần sao còn sống
của bên thắng (`--margin 0.5`), 12M bước. Chọn checkpoint bằng `combat.select --real 200` (seed 1) rồi đo **đúng chỉ số mục tiêu** – ván 8 người
(`ai-experiments --only full`, seed 3, 1500 ván):

| Model | Ván 8 người: ghế L2 top-4 | Đội thật seed 1: vs L0 / vs L1 |
|---|---|---|
| v6 | 71.5% | 68.3% / 54.5% |
| **v7 @ 5M** | **77.3%** | 73.2% / 54.2% |
| v7 @ 11M | 74.8% | 72.0% / 56.4% |
| v7 @ 12M (cuối) | 73.6% | – |

Số báo cáo (seed 4, chưa dùng để chọn – `m10-ai/README.md`): Elo 1129 (L1 1080), thắng L1 58.9% (đội ngẫu nhiên) / 55.3% (đội thật),
ván 8 người 77.6% so với L1 77.9% – **L2 ngang L1 ở chỉ số ván thật và hơn L1 khi đấu trực tiếp**. Nhận xét: checkpoint tốt nhất theo ván 8 người
(5M) không phải checkpoint tốt nhất theo đấu trận (11M) → chọn model phải đo bằng chỉ số của game, không chỉ tỉ lệ thắng trận.
Model cũ: `combat-l2-v6.json`, `combat-l2-v5.json`, `combat-l2-v2.json`. Đường cong: `combat-curves/v6-more-l0-balance2.jsonl`, `v7-real-boards-margin.jsonl`.

```bash
uv run python -m combat.train --name v7 --resume ../runs/combat-v6/model.zip --init-policy ../models/combat-l2-v6.json \
    --lr 5e-5 --lr-final 1e-5 --ent 0.003 --gamma 0.998 --self-play 0.15 --rule-share 0.45 --late-sizes "8:0.4,5:0.25,3:0.2,2:0.15" \
    --max-star 3 --real-share 0.5 --margin 0.5 --steps 12000000 --pool-every 1000000 --start-progress 0.25 --eval-pairs 0
uv run python -m combat.select ../runs/combat-v7 --baseline ../models/combat-l2-v6.json --pairs 400 --real 200 --every 2
cd ../BalanceSim && dotnet run -c Release -- ai-experiments --only full --rl ../runs/combat-v7/pool/ckpt_5000000.json --games 1500 --seed 3
```

## L2 v5 – sửa tầm nhìn phần thưởng và giáo trình (2026-10-26)
Chẩn đoán: mỗi trận phe học ra ~172 quyết định (đội 8 tướng nhiều hơn) nhưng γ = 0.99 chỉ có nửa đời ~69 quyết định → thưởng thắng/thua
cuối trận còn ~18% trọng số ở đầu trận; L2 chủ yếu tối ưu đổi máu ngắn hạn. Thêm ba lệch giữa lúc học và lúc đánh giá: 40% đối thủ là L0
(mục tiêu là vượt L1), đội 3–5 tướng chỉ ~30% số trận (đúng cỡ L2 thua L1), chỉ học tới 2★.

| Lần học | Thay đổi (từ actor L2 v2, value net v2) | Bước | Kết quả |
|---|---|---|---|
| v3 | lr 1e-4 → 2e-5 | 3M | ngang L2 v2 trên bộ kiểm lại (mục trên) |
| v4 | + γ 0.998 | 3M | tốt nhất 59.7% / 56.6% trước L0 / L1 trên seed 1, cùng mức v3 |
| **v5** | + γ 0.998, lr 1e-4 → 1e-5, đối thủ 70% L1 / 15% L0 / 15% tự đấu, cỡ đội 8/5/3/2 = 40/25/20/15%, sao 1–3 | 20M (~32 phút) | xem bảng dưới |

Chọn checkpoint bằng `combat.select` (400 cặp, seed 1, mỗi 2M bước): tốt nhất 17M và 19M (~60% / 59% trước L0 / L1). Kiểm lại seed 3, 300 cặp:

| | vs L0 | vs L1 | Elo (L0 = 1000) |
|---|---|---|---|
| L2 v2 (cũ) | 56.0% | 55.3% | 1051 |
| **v5 @ 17M (L2 mới)** | **60.0%** (57.2–62.7) | **59.4%** (56.6–62.2) | **1090** |
| v5 @ 19M | 60.8% | 57.7% | 1084 |
| v5 @ 20M (cuối) | 58.0% | 56.6% | 1059 |

Đấu trực tiếp: v5 @ 17M thắng L2 v2 55.7% (52.8–58.5%). Bản cuối kém hơn 17M → vẫn trôi nhẹ ở cuối dù lr giảm; chọn checkpoint bằng đánh giá
định kỳ là cần thiết. Đường cong: `combat-curves/v5-gamma998-l1heavy.jsonl`. L2 v2 giữ ở `models/combat-l2-v2.json`.

```bash
uv run python -m combat.train --name v5 --resume ../runs/combat-v2/model.zip --init-policy ../models/combat-l2-v2.json     --lr 1e-4 --lr-final 1e-5 --ent 0.003 --gamma 0.998 --self-play 0.15 --rule-share 0.18     --late-sizes "8:0.4,5:0.25,3:0.2,2:0.15" --max-star 3 --steps 20000000 --pool-every 1000000 --start-progress 0.25 --eval-pairs 0
uv run python -m combat.select ../runs/combat-v5 --baseline ../models/combat-l2-v2.json --pairs 400 --every 2
cp ../runs/combat-v5/pool/ckpt_17000000.json ../models/combat-l2-v5.json
```

## Tái lập
```bash
cd Tools/Balance/BalanceSim && dotnet build -c Release
cd ../py
uv run python -m combat.train --name v1 --steps 5000000 --envs 32                    # v1 (PPO từ số 0)
uv run python -m combat.bc --name bc2 --samples 1000000 --dagger 2                   # bc1 = --dagger 0
uv run python -m combat.train --name v2 --resume ../runs/combat-bc2/model.zip --lr 1e-4 --ent 0.003 \
    --steps 5000000 --start-progress 0.25
cd ../BalanceSim
dotnet run -c Release -- combat-eval --brains rule,utility,rl:../models/combat-l2-v2.json --pairs 300 --seed 2   # số bảng đầu (v2)
```
