# Phân tích cân bằng `base` – 3000 ván, 59799 trận, agents search

Sinh bởi `Tools/Balance/py` (B3 + B6). Chỉ số chính **Elo hiệu dụng**: quân ở cấp trung bình thực tế, so với trung bình các quân **cùng tier**, sau khi khử nhiễu quân đi cùng (hồi quy Bradley–Terry, CI 95% cluster-robust theo ván). +35 Elo ≈ 55% khi thay một quân trung bình cùng tier.

## Tóm tắt

- **Mạnh:** Chuột (Tý) (T1, +54), Cá chép (T2, +66), Hổ (Dần) (T5, +47), Chim Lạc (T6, +35)
- **Yếu:** Khỉ (Thân) (T3, -53), Lân (T5, -60), Voi (T5, -78), Sao la (T5, -119), Phượng hoàng (T6, -58)
- **Win rate thô đánh giá sai** (đừng chỉnh theo bảng `summary.md` cho các quân này): Chó (Tuất) (thô 59% → Elo +25), Dê (Mùi) (thô 56% → Elo +17), Cá sấu (thô 44% → Elo +7), Rắn (Tỵ) (thô 45% → Elo -10), Lợn (Hợi) (thô 44% → Elo -28), Kim Quy (thô 56% → Elo +19), Rồng (Thìn) (thô 62% → Elo +19)
- **Mạnh nhờ gộp/lên cấp** (trung vị +23 Elo/cấp): Chuột (Tý) (+197/cấp), Cá chép (+126/cấp), Dê (Mùi) (+133/cấp), Khỉ (Thân) (+162/cấp), Chim Lạc (+174/cấp) → cân nhắc giảm hệ số nhân theo cấp của kỹ năng thay vì giảm chỉ số gốc.
- Hoà 19.3% (mục tiêu ≤ 10%) · số lượt TB/trận 6.1 · lợi thế bên A -6.6 ± 2.5 Elo
- Đa dạng đội vô địch: 645 "lõi 3 quân" hiệu dụng (exp entropy); lõi phổ biến nhất chiếm 1.1% số ván ✓
- Win rate thô theo tier: T1 50.8% · T2 48.0% · T3 53.0% · T4 46.9% · T5 52.6% · T6 55.9%

## Sức mạnh từng quân

| Quân | Tier | Elo hiệu dụng ± CI | Elo Lv1 | Elo/cấp | Vòng 1-4 | Vòng 5-8 | Vòng 9+ | Thô (chỉ 1 bên) | Dùng | Hạng TB | | Ghi chú |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Chuột (Tý) | 1 | +54 ± 5 | -26 | +197 | +8 | +166 | +111 | 62.1% | 28.2% | 1.78 | MẠNH | lên cấp quá mạnh (+197 Elo/cấp); mạnh vòng 5-8, yếu vòng 1-4 |
| Cóc | 1 | +14 ± 2 | +19 | +14 | +27 | +8 | -11 | 52.1% | 77.1% | 2.55 |  |  |
| Kiến | 1 | -1 ± 3 | +7 | +7 | +1 | -8 | +12 | 51.6% | 62.0% | 2.56 |  |  |
| Muỗi | 1 | -16 ± 2 | -2 | -24 | -3 | -32 | -31 | 46.0% | 68.2% | 2.78 |  |  |
| Vịt | 1 | -32 ± 3 | -22 | -3 | -35 | -30 | -5 | 45.3% | 59.5% | 2.75 |  |  |
| Cá chép | 2 | +66 ± 16 | +14 | +126 | -34 | +66 | +172 | 57.9% | 2.9% | 2.15 | MẠNH | lên cấp quá mạnh (+126 Elo/cấp); mạnh vòng 9+, yếu vòng 1-4 |
| Nhím | 2 | +3 ± 3 | +8 | -14 | +67 | -6 | -20 | 45.9% | 48.0% | 2.79 |  | mạnh vòng 1-4, yếu vòng 9+ |
| Gà (Dậu) | 2 | -0 ± 9 | -17 | +97 | -58 | +28 | +67 | 50.3% | 7.0% | 2.57 |  | mạnh vòng 9+, yếu vòng 1-4 |
| Mèo (Mão) | 2 | -9 ± 4 | -7 | +8 | -38 | -1 | -1 | 48.8% | 30.0% | 2.74 |  |  |
| Rái cá | 2 | -20 ± 9 | -16 | -4 | -35 | -9 | -41 | 46.7% | 5.7% | 2.83 |  |  |
| Chó (Tuất) | 3 | +25 ± 4 | +28 | +34 | – | +32 | +5 | 58.8% | 25.5% | 2.41 |  | win rate thô lệch do quân đi cùng / cấp / vòng |
| Dê (Mùi) | 3 | +17 ± 9 | +3 | +133 | – | +2 | +100 | 56.2% | 8.2% | 2.75 |  | lên cấp quá mạnh (+133 Elo/cấp); mạnh vòng 9+, yếu vòng 5-8; win rate thô lệch do quân đi cùng / cấp / vòng |
| Rùa | 3 | -17 ± 5 | -15 | +23 | – | -8 | -41 | 48.2% | 20.6% | 2.78 |  |  |
| Hạc | 3 | -19 ± 6 | -18 | +37 | – | -25 | -1 | 49.8% | 18.0% | 2.70 |  |  |
| Khỉ (Thân) | 3 | -53 ± 22 | -69 | +162 | – | -71 | +66 | 45.5% | 1.0% | 3.08 | YẾU | lên cấp quá mạnh (+162 Elo/cấp); mạnh vòng 9+, yếu vòng 5-8 |
| Gấu | 4 | +31 ± 7 | +32 | +13 | – | +27 | +27 | 51.6% | 13.5% | 2.32 |  |  |
| Cá sấu | 4 | +7 ± 7 | +7 | +37 | – | +24 | -7 | 44.4% | 11.0% | 2.53 |  | win rate thô lệch do quân đi cùng / cấp / vòng |
| Ngựa (Ngọ) | 4 | -4 ± 9 | -4 | +28 | – | -11 | -3 | 49.1% | 8.7% | 2.44 |  |  |
| Rắn (Tỵ) | 4 | -10 ± 8 | -12 | +54 | – | +1 | -8 | 45.0% | 9.8% | 2.55 |  | win rate thô lệch do quân đi cùng / cấp / vòng |
| Lợn (Hợi) | 4 | -28 ± 7 | -26 | +36 | – | -43 | -15 | 44.3% | 13.5% | 2.41 |  | win rate thô lệch do quân đi cùng / cấp / vòng |
| Hổ (Dần) | 5 | +47 ± 7 | +48 | +45 | – | – | +45 | 62.1% | 10.1% | 1.74 | MẠNH |  |
| Trâu (Sửu) | 5 | -24 ± 13 | -27 | +83 | – | – | -25 | 48.3% | 3.4% | 1.95 |  |  |
| Lân | 5 | -60 ± 15 | -59 | -17 | – | – | -54 | 44.2% | 2.6% | 2.05 | YẾU |  |
| Voi | 5 | -78 ± 22 | -75 | -67 | – | – | -73 | 41.1% | 0.9% | 2.08 | YẾU |  |
| Sao la | 5 | -119 ± 40 | -119 | -13 | – | – | -115 | 37.4% | 0.1% | 2.19 | YẾU |  |
| Chim Lạc | 6 | +35 ± 26 | +32 | +174 | – | – | +31 | 60.9% | 0.6% | 1.55 | MẠNH | lên cấp quá mạnh (+174 Elo/cấp) |
| Kim Quy | 6 | +19 ± 36 | +19 | +6 | – | – | +12 | 56.1% | 0.4% | 1.59 |  | win rate thô lệch do quân đi cùng / cấp / vòng |
| Rồng (Thìn) | 6 | +19 ± 24 | +19 | -24 | – | – | +22 | 62.2% | 0.7% | 1.52 |  | win rate thô lệch do quân đi cùng / cấp / vòng |
| Thỏ Ngọc | 6 | -16 ± 66 | -15 | +0 | – | – | – | 56.3% | 0.0% | 1.62 | ít mẫu |  |
| Phượng hoàng | 6 | -58 ± 23 | -55 | -125 | – | – | -54 | 44.9% | 0.8% | 1.68 | YẾU |  |

## Surrogate LightGBM (B6)

Đánh giá trên 21830 dòng test (tách theo ván, không trùng ván với train). Mô hình càng hơn Bradley–Terry thì kết quả càng phụ thuộc **tương tác** (vị trí, combo, chỉ số đã buff) chứ không chỉ tổng sức mạnh từng quân.

| Mô hình | Log-loss | AUC | Brier | ECE |
|---|---|---|---|---|
| LightGBM đầy đủ (1154 cây) | 0.5214 | 0.817 | 0.1748 | 0.006 |
| LightGBM combo (chỉ đội hình) | 0.6318 | 0.694 | 0.2211 | 0.002 |
| Bradley–Terry cộng tính | 0.6503 | 0.664 | 0.2293 | 0.020 |
| Hằng số | 0.6931 | 0.500 | | |

Đặc trưng quan trọng nhất (mean |SHAP|, gộp hai bên): `sum_hp` 1.42, `sum_atk` 0.92, `s4_unit` 0.52, `s2_unit` 0.40, `s3_unit` 0.37, `s1_unit` 0.36, `s0_unit` 0.35, `s4_lvl` 0.23, `s3_hp` 0.22, `s4_hp` 0.22

### Combo cùng đội

SHAP interaction của mô hình combo; kiểm chứng bằng dữ liệu thật: đội có đủ cả hai quân thắng nhiều/ít hơn mức Bradley–Terry (cộng tính, không biết về cặp) dự đoán bao nhiêu điểm %.

| Cặp | SHAP (Elo) | n trận thật | Thắng thật | BT dự đoán | Lệch ± CI | Kết luận |
|---|---|---|---|---|---|---|
| Nhím + Rắn (Tỵ) | +27 | 3530 | 42.8% | 43.6% | -0.8 ± 1.6 điểm % | chưa rõ |
| Mèo (Mão) + Chó (Tuất) | +23 | 5360 | 59.8% | 54.9% | +4.9 ± 1.3 điểm % | xác nhận |
| Kiến + Hổ (Dần) | +9 | 1955 | 63.7% | 57.9% | +5.8 ± 2.1 điểm % | xác nhận |
| Chó (Tuất) + Ngựa (Ngọ) | +9 | 1976 | 57.1% | 56.0% | +1.1 ± 2.2 điểm % | chưa rõ |
| Kiến + Chuột (Tý) | +7 | 9340 | 62.3% | 58.6% | +3.7 ± 1.0 điểm % | xác nhận |
| Gấu + Vịt | +7 | 2138 | 53.7% | 47.6% | +6.0 ± 2.1 điểm % | xác nhận |
| Mèo (Mão) + Chuột (Tý) | +7 | 2678 | 69.3% | 63.4% | +5.9 ± 1.7 điểm % | xác nhận |
| Nhím + Cóc | +6 | 17310 | 48.6% | 47.3% | +1.3 ± 0.7 điểm % | xác nhận |
| Kiến + Lợn (Hợi) | +6 | 3127 | 49.0% | 45.6% | +3.4 ± 1.8 điểm % | xác nhận |
| Kiến + Hạc | +5 | 4818 | 52.0% | 49.7% | +2.3 ± 1.4 điểm % | xác nhận |
| Gấu + Muỗi | +4 | 2790 | 49.5% | 47.8% | +1.7 ± 1.9 điểm % | chưa rõ |
| Vịt + Chuột (Tý) | +4 | 8937 | 56.3% | 55.3% | +1.0 ± 1.0 điểm % | chưa rõ |

Cặp **kỵ nhau** (cùng đội lại yếu hơn tổng hai quân):

| Cặp | SHAP (Elo) | n trận thật | Thắng thật | BT dự đoán | Lệch ± CI | Kết luận |
|---|---|---|---|---|---|---|
| Chó (Tuất) + Nhím | -10 | 4057 | 47.2% | 54.8% | -7.6 ± 1.5 điểm % | xác nhận |
| Nhím + Chuột (Tý) | -9 | 2741 | 68.8% | 62.9% | +5.8 ± 1.7 điểm % | mâu thuẫn |
| Nhím + Lợn (Hợi) | -9 | 2146 | 33.6% | 41.4% | -7.8 ± 2.0 điểm % | xác nhận |
| Kiến + Rái cá | -7 | 2318 | 43.9% | 47.1% | -3.2 ± 2.0 điểm % | xác nhận |
| Dê (Mùi) + Nhím | -7 | 2141 | 48.5% | 53.3% | -4.9 ± 2.1 điểm % | xác nhận |
| Hạc + Nhím | -5 | 3261 | 43.8% | 47.6% | -3.8 ± 1.7 điểm % | xác nhận |
| Muỗi + Gà (Dậu) | -5 | 2503 | 43.3% | 47.4% | -4.1 ± 1.9 điểm % | xác nhận |
| Kiến + Nhím | -4 | 8819 | 47.1% | 48.2% | -1.1 ± 1.0 điểm % | xác nhận |

### Khắc chế (quân trái gặp quân phải)

| Cặp | SHAP (Elo) | n trận thật | Thắng thật | BT dự đoán | Lệch ± CI | Kết luận |
|---|---|---|---|---|---|---|
| Rắn (Tỵ) → Nhím | +30 | 782 | 61.0% | 50.4% | +10.6 ± 3.4 điểm % | xác nhận |
| Chó (Tuất) → Nhím | +22 | 4591 | 68.0% | 61.6% | +6.5 ± 1.3 điểm % | xác nhận |
| Nhím → Chuột (Tý) | +20 | 3968 | 32.1% | 32.5% | -0.4 ± 1.5 điểm % | chưa rõ |
| Chuột (Tý) → Chó (Tuất) | +14 | 1483 | 69.1% | 61.7% | +7.5 ± 2.3 điểm % | xác nhận |
| Nhím → Kiến | +14 | 7957 | 47.7% | 47.0% | +0.6 ± 1.1 điểm % | chưa rõ |
| Rùa → Nhím | +14 | 2845 | 58.6% | 52.5% | +6.1 ± 1.8 điểm % | xác nhận |
| Cá sấu → Nhím | +12 | 1061 | 59.1% | 50.3% | +8.8 ± 3.0 điểm % | xác nhận |
| Nhím → Hạc | +11 | 3248 | 44.9% | 47.1% | -2.2 ± 1.7 điểm % | mâu thuẫn |
| Dê (Mùi) → Nhím | +11 | 1631 | 64.1% | 58.4% | +5.7 ± 2.3 điểm % | xác nhận |
| Nhím → Ngựa (Ngọ) | +8 | 1748 | 41.9% | 46.3% | -4.4 ± 2.3 điểm % | mâu thuẫn |
| Nhím → Vịt | +8 | 5945 | 50.8% | 51.3% | -0.5 ± 1.3 điểm % | chưa rõ |
| Cóc → Nhím | +8 | 3051 | 56.1% | 54.2% | +2.0 ± 1.8 điểm % | xác nhận |

### Vị trí đứng (ô 0 = đầu hàng)

Elo theo ô đã khử sức mạnh chung của quân và hiệu ứng chung của ô: dương = quân này hợp ô đó hơn các quân khác. Chênh lệch lớn = quân phụ thuộc vị trí (cần mô tả rõ cho người chơi, hoặc bot/người đang xếp sai).

| Quân | Ô tốt nhất | Ô tệ nhất | Chênh | Ô 0 | Ô 1 | Ô 2 | Ô 3 | Ô 4 |
|---|---|---|---|---|---|---|---|---|
| Kiến | 2 | 4 | 95 | +22 | +17 | +24 | +8 | -71 |
| Cóc | 4 | 1 | 95 | -16 | -30 | -8 | -12 | +66 |
| Hổ (Dần) | 2 | 1 | 59 | -10 | -32 | +28 | +14 | – |
| Lợn (Hợi) | 1 | 4 | 52 | +8 | +22 | -1 | +1 | -30 |
| Vịt | 1 | 4 | 49 | +10 | +14 | -1 | +12 | -35 |
| Ngựa (Ngọ) | 4 | 1 | 43 | – | -15 | – | -13 | +28 |
| Dê (Mùi) | 4 | 1 | 41 | – | -16 | -10 | – | +26 |
| Mèo (Mão) | 2 | 4 | 39 | +1 | -12 | +24 | +3 | -15 |
| Rắn (Tỵ) | 4 | 2 | 31 | – | – | -16 | +1 | +15 |
| Nhím | 0 | 4 | 29 | +12 | +10 | +4 | -8 | -18 |
| Chó (Tuất) | 0 | 3 | 27 | +13 | -11 | +1 | -13 | +9 |
| Muỗi | 1 | 4 | 26 | +4 | +9 | +2 | +2 | -17 |

_SHAP trên 3000 dòng test, interaction trên 2000 dòng. Mô hình đầy đủ lưu ở `surrogate_model.txt` (định dạng LightGBM, có thể dùng làm hàm đánh giá nhanh cho SearchAgent)._