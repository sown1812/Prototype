# Đồng tiến hoá `v3-coevo` – 2026-10-13

_B9 `balance.optimize coevolve`: tối ưu bằng heuristic (2000 ván, ≤ 150 lượt/vòng, cmaes); giữ vòng khi search (600 ván × 3 seed, tự gom bóng theo meta mới) giảm lỗi > 0.003 và cận dưới 2 SE > 0._

| Vòng | Lỗi agent nhanh | Agent mạnh: trước → sau (giảm ± 2SE) | Thay đổi |
|---|---|---|---|
| 0 (gốc) |  |  | – |
| 1 | 0.1083 | 0.0865 → 0.1350 (-0.0485 ± 0.0082) | (bỏ) `Chuột (Tý).công` 1 → **2**<br>(bỏ) `Hổ (Dần).máu` 6 → **7**<br>(bỏ) `Chó (Tuất).máu` 4 → **5**<br>(bỏ) `Dê (Mùi).công` 2 → **1**<br>(bỏ) `Dê (Mùi).máu` 4 → **6**<br>(bỏ) `Cóc.máu` 2 → **1**<br>(bỏ) `Vịt.máu` 2 → **3**<br>(bỏ) `Sao la.công` 5 → **4**<br>(bỏ) `Sao la.máu` 7 → **8** |

Không có vòng nào được giữ – giữ nguyên bản cân bằng.
