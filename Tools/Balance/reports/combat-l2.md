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

## Tái lập
```bash
cd Tools/Balance/BalanceSim && dotnet build -c Release
cd ../py
uv run python -m combat.train --name v1 --steps 5000000 --envs 32                    # v1 (PPO từ số 0)
uv run python -m combat.bc --name bc2 --samples 1000000 --dagger 2                   # bc1 = --dagger 0
uv run python -m combat.train --name v2 --resume ../runs/combat-bc2/model.zip --lr 1e-4 --ent 0.003 \
    --steps 5000000 --start-progress 0.25
cd ../BalanceSim
dotnet run -c Release -- combat-eval --brains rule,utility,rl:../models/combat-l2.json --pairs 300 --seed 2
```
