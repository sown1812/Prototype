# Phân tích cân bằng `base` – 3000 ván, 59565 trận, agents search

Sinh bởi `Tools/Balance/py` (B3 + B6). Chỉ số chính **Elo hiệu dụng**: quân ở cấp trung bình thực tế, so với trung bình các quân **cùng tier**, sau khi khử nhiễu quân đi cùng (hồi quy Bradley–Terry, CI 95% cluster-robust theo ván). +35 Elo ≈ 55% khi thay một quân trung bình cùng tier.

## Tóm tắt

- **Mạnh:** Chuột (Tý) (T1, +52), Cá chép (T2, +59), Hổ (Dần) (T5, +47)
- **Yếu:** Khỉ (Thân) (T3, -53), Lân (T5, -67), Voi (T5, -74)
- **Win rate thô đánh giá sai** (đừng chỉnh theo bảng `summary.md` cho các quân này): Muỗi (thô 45% → Elo -17), Vịt (thô 44% → Elo -31), Chó (Tuất) (thô 60% → Elo +25), Dê (Mùi) (thô 56% → Elo +13), Lợn (Hợi) (thô 44% → Elo -27), Chim Lạc (thô 60% → Elo +27), Rồng (Thìn) (thô 63% → Elo +17)
- **Mạnh nhờ gộp/lên cấp** (trung vị +18 Elo/cấp): Chuột (Tý) (+194/cấp), Cá chép (+124/cấp), Dê (Mùi) (+131/cấp), Khỉ (Thân) (+140/cấp) → cân nhắc giảm hệ số nhân theo cấp của kỹ năng thay vì giảm chỉ số gốc.
- Hoà 18.7% (mục tiêu ≤ 10%) · số lượt TB/trận 6.2 · lợi thế bên A -5.0 ± 2.5 Elo
- Đa dạng đội vô địch: 639 "lõi 3 quân" hiệu dụng (exp entropy); lõi phổ biến nhất chiếm 1.3% số ván ✓
- Win rate thô theo tier: T1 50.2% · T2 48.6% · T3 53.4% · T4 47.0% · T5 53.3% · T6 56.5%

## Sức mạnh từng quân

| Quân | Tier | Elo hiệu dụng ± CI | Elo Lv1 | Elo/cấp | Vòng 1-4 | Vòng 5-8 | Vòng 9+ | Thô (chỉ 1 bên) | Dùng | Hạng TB | | Ghi chú |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Chuột (Tý) | 1 | +52 ± 5 | -28 | +194 | +8 | +160 | +112 | 60.7% | 26.0% | 1.77 | MẠNH | lên cấp quá mạnh (+194 Elo/cấp); mạnh vòng 5-8, yếu vòng 1-4 |
| Cóc | 1 | +14 ± 2 | +18 | +16 | +24 | +8 | -9 | 52.9% | 79.6% | 2.53 |  |  |
| Kiến | 1 | +2 ± 3 | +8 | +13 | +4 | -5 | +15 | 51.6% | 58.7% | 2.57 |  |  |
| Muỗi | 1 | -17 ± 2 | -1 | -33 | -3 | -35 | -29 | 44.9% | 67.7% | 2.82 |  | win rate thô lệch do quân đi cùng / cấp / vòng |
| Vịt | 1 | -31 ± 3 | -22 | +8 | -34 | -24 | -18 | 44.2% | 61.9% | 2.79 |  | win rate thô lệch do quân đi cùng / cấp / vòng |
| Cá chép | 2 | +59 ± 15 | +6 | +124 | -43 | +67 | +157 | 57.0% | 3.2% | 2.20 | MẠNH | lên cấp quá mạnh (+124 Elo/cấp); mạnh vòng 9+, yếu vòng 1-4 |
| Nhím | 2 | +3 ± 3 | +7 | -15 | +60 | -5 | -24 | 46.7% | 48.1% | 2.77 |  | mạnh vòng 1-4, yếu vòng 9+ |
| Gà (Dậu) | 2 | -5 ± 9 | -16 | +73 | -51 | +3 | +92 | 50.3% | 7.0% | 2.59 |  | mạnh vòng 9+, yếu vòng 1-4 |
| Mèo (Mão) | 2 | -5 ± 4 | -3 | +1 | -30 | +3 | +2 | 49.9% | 30.0% | 2.69 |  |  |
| Rái cá | 2 | -24 ± 9 | -17 | -48 | -33 | -18 | -35 | 45.9% | 5.6% | 2.95 |  |  |
| Chó (Tuất) | 3 | +25 ± 4 | +26 | +54 | – | +33 | -1 | 59.8% | 25.5% | 2.39 |  | win rate thô lệch do quân đi cùng / cấp / vòng |
| Dê (Mùi) | 3 | +13 ± 9 | +1 | +131 | – | +0 | +99 | 55.7% | 8.0% | 2.78 |  | lên cấp quá mạnh (+131 Elo/cấp); mạnh vòng 9+, yếu vòng 5-8; win rate thô lệch do quân đi cùng / cấp / vòng |
| Hạc | 3 | -15 ± 6 | -14 | +37 | – | -22 | +8 | 50.7% | 17.8% | 2.69 |  |  |
| Rùa | 3 | -19 ± 5 | -16 | +12 | – | -11 | -38 | 47.7% | 21.2% | 2.78 |  |  |
| Khỉ (Thân) | 3 | -53 ± 21 | -67 | +140 | – | -70 | +105 | 47.6% | 1.0% | 3.00 | YẾU | lên cấp quá mạnh (+140 Elo/cấp); mạnh vòng 9+, yếu vòng 5-8 |
| Gấu | 4 | +30 ± 7 | +30 | +24 | – | +37 | +19 | 50.8% | 13.6% | 2.33 |  |  |
| Cá sấu | 4 | +4 ± 8 | +5 | +16 | – | +15 | -3 | 45.2% | 10.7% | 2.55 |  |  |
| Ngựa (Ngọ) | 4 | +4 ± 9 | +3 | +19 | – | -9 | +11 | 49.7% | 8.9% | 2.43 |  |  |
| Rắn (Tỵ) | 4 | -12 ± 8 | -13 | +18 | – | -0 | -10 | 45.0% | 9.8% | 2.52 |  |  |
| Lợn (Hợi) | 4 | -27 ± 7 | -27 | +36 | – | -45 | -18 | 44.2% | 13.6% | 2.42 |  | win rate thô lệch do quân đi cùng / cấp / vòng |
| Hổ (Dần) | 5 | +47 ± 7 | +48 | -69 | – | – | +46 | 63.2% | 9.7% | 1.70 | MẠNH |  |
| Trâu (Sửu) | 5 | -20 ± 13 | -22 | +58 | – | – | -23 | 49.8% | 3.4% | 1.95 |  |  |
| Lân | 5 | -67 ± 15 | -66 | -34 | – | – | -62 | 42.7% | 2.5% | 2.01 | YẾU |  |
| Voi | 5 | -74 ± 22 | -72 | -58 | – | – | -69 | 43.0% | 1.1% | 2.09 | YẾU |  |
| Sao la | 5 | -132 ± 46 | -132 | +46 | – | – | -125 | 35.6% | 0.1% | 2.22 | ít mẫu |  |
| Chim Lạc | 6 | +27 ± 28 | +26 | +113 | – | – | +20 | 59.7% | 0.6% | 1.52 |  | win rate thô lệch do quân đi cùng / cấp / vòng |
| Rồng (Thìn) | 6 | +17 ± 25 | +19 | -78 | – | – | +20 | 62.8% | 0.8% | 1.46 |  | win rate thô lệch do quân đi cùng / cấp / vòng |
| Kim Quy | 6 | -14 ± 36 | -15 | +103 | – | – | -21 | 53.4% | 0.3% | 1.59 |  |  |
| Phượng hoàng | 6 | -26 ± 28 | -27 | +139 | – | – | -32 | 49.5% | 0.5% | 1.65 |  |  |
| Thỏ Ngọc | 6 | -110 ± 71 | -109 | +0 | – | – | – | 41.7% | 0.0% | 1.89 | ít mẫu |  |

## Surrogate LightGBM (B6)

Đánh giá trên 21446 dòng test (tách theo ván, không trùng ván với train). Mô hình càng hơn Bradley–Terry thì kết quả càng phụ thuộc **tương tác** (vị trí, combo, chỉ số đã buff) chứ không chỉ tổng sức mạnh từng quân.

| Mô hình | Log-loss | AUC | Brier | ECE |
|---|---|---|---|---|
| LightGBM đầy đủ (955 cây) | 0.5244 | 0.815 | 0.1757 | 0.004 |
| LightGBM combo (chỉ đội hình) | 0.6356 | 0.687 | 0.2229 | 0.002 |
| Bradley–Terry cộng tính | 0.6539 | 0.658 | 0.2308 | 0.011 |
| Hằng số | 0.6931 | 0.500 | | |

Đặc trưng quan trọng nhất (mean |SHAP|, gộp hai bên): `sum_hp` 1.28, `sum_atk` 0.88, `s4_unit` 0.47, `s3_unit` 0.35, `s2_unit` 0.34, `s0_unit` 0.33, `s1_unit` 0.32, `s3_hp` 0.24, `s0_hp` 0.22, `s4_lvl` 0.20

### Combo cùng đội

SHAP interaction của mô hình combo; kiểm chứng bằng dữ liệu thật: đội có đủ cả hai quân thắng nhiều/ít hơn mức Bradley–Terry (cộng tính, không biết về cặp) dự đoán bao nhiêu điểm %.

| Cặp | SHAP (Elo) | n trận thật | Thắng thật | BT dự đoán | Lệch ± CI | Kết luận |
|---|---|---|---|---|---|---|
| Mèo (Mão) + Chó (Tuất) | +22 | 5620 | 60.5% | 55.8% | +4.7 ± 1.3 điểm % | xác nhận |
| Chó (Tuất) + Chuột (Tý) | +17 | 2683 | 75.9% | 72.4% | +3.5 ± 1.6 điểm % | xác nhận |
| Nhím + Rắn (Tỵ) | +11 | 3405 | 43.1% | 43.7% | -0.5 ± 1.7 điểm % | chưa rõ |
| Nhím + Cóc | +8 | 17438 | 49.8% | 47.9% | +1.9 ± 0.7 điểm % | xác nhận |
| Gấu + Muỗi | +7 | 2901 | 49.3% | 46.3% | +3.0 ± 1.8 điểm % | xác nhận |
| Kiến + Rùa | +7 | 5771 | 50.0% | 48.1% | +1.9 ± 1.3 điểm % | xác nhận |
| Kiến + Dê (Mùi) | +5 | 2876 | 58.0% | 54.5% | +3.5 ± 1.8 điểm % | xác nhận |
| Chó (Tuất) + Vịt | +4 | 4188 | 57.3% | 54.5% | +2.8 ± 1.5 điểm % | xác nhận |
| Kiến + Chuột (Tý) | +4 | 8188 | 61.5% | 57.9% | +3.6 ± 1.1 điểm % | xác nhận |
| Cá sấu + Nhím | +3 | 3200 | 40.7% | 44.1% | -3.4 ± 1.7 điểm % | mâu thuẫn |
| Chó (Tuất) + Ngựa (Ngọ) | +3 | 2088 | 58.5% | 56.5% | +2.0 ± 2.1 điểm % | chưa rõ |
| Vịt + Chuột (Tý) | +3 | 8902 | 54.3% | 54.7% | -0.4 ± 1.0 điểm % | chưa rõ |

Cặp **kỵ nhau** (cùng đội lại yếu hơn tổng hai quân):

| Cặp | SHAP (Elo) | n trận thật | Thắng thật | BT dự đoán | Lệch ± CI | Kết luận |
|---|---|---|---|---|---|---|
| Nhím + Lợn (Hợi) | -20 | 2018 | 33.4% | 42.0% | -8.6 ± 2.1 điểm % | xác nhận |
| Dê (Mùi) + Nhím | -10 | 2278 | 48.9% | 53.7% | -4.8 ± 2.1 điểm % | xác nhận |
| Chó (Tuất) + Nhím | -10 | 4319 | 50.2% | 56.3% | -6.1 ± 1.5 điểm % | xác nhận |
| Nhím + Rùa | -6 | 4783 | 43.3% | 47.2% | -3.9 ± 1.4 điểm % | xác nhận |
| Chó (Tuất) + Cóc | -6 | 7296 | 55.3% | 58.1% | -2.8 ± 1.1 điểm % | xác nhận |
| Kiến + Muỗi | -6 | 15564 | 45.9% | 48.0% | -2.1 ± 0.8 điểm % | xác nhận |
| Chó (Tuất) + Lợn (Hợi) | -5 | 2954 | 51.2% | 52.9% | -1.7 ± 1.8 điểm % | chưa rõ |
| Chó (Tuất) + Muỗi | -5 | 4900 | 52.5% | 54.3% | -1.8 ± 1.4 điểm % | xác nhận |

### Khắc chế (quân trái gặp quân phải)

| Cặp | SHAP (Elo) | n trận thật | Thắng thật | BT dự đoán | Lệch ± CI | Kết luận |
|---|---|---|---|---|---|---|
| Rắn (Tỵ) → Nhím | +26 | 868 | 62.6% | 50.9% | +11.7 ± 3.2 điểm % | xác nhận |
| Chó (Tuất) → Nhím | +18 | 4475 | 67.2% | 61.2% | +6.0 ± 1.4 điểm % | xác nhận |
| Rùa → Nhím | +13 | 2850 | 56.0% | 51.0% | +4.9 ± 1.8 điểm % | xác nhận |
| Nhím → Kiến | +13 | 7690 | 49.4% | 47.8% | +1.6 ± 1.1 điểm % | xác nhận |
| Nhím → Hạc | +10 | 3061 | 45.1% | 46.9% | -1.8 ± 1.8 điểm % | mâu thuẫn |
| Dê (Mùi) → Nhím | +10 | 1471 | 64.5% | 57.5% | +7.1 ± 2.4 điểm % | xác nhận |
| Vịt → Dê (Mùi) | +10 | 1355 | 44.6% | 40.0% | +4.6 ± 2.6 điểm % | xác nhận |
| Vịt → Lợn (Hợi) | +10 | 1607 | 58.0% | 51.4% | +6.6 ± 2.4 điểm % | xác nhận |
| Gấu → Chó (Tuất) | +9 | 2019 | 45.9% | 42.4% | +3.4 ± 2.2 điểm % | xác nhận |
| Nhím → Vịt | +8 | 6222 | 52.6% | 52.0% | +0.6 ± 1.2 điểm % | chưa rõ |
| Nhím → Chuột (Tý) | +8 | 3683 | 32.4% | 33.7% | -1.3 ± 1.5 điểm % | chưa rõ |
| Cá sấu → Nhím | +8 | 1026 | 59.3% | 50.9% | +8.4 ± 3.0 điểm % | xác nhận |

### Vị trí đứng (ô 0 = đầu hàng)

Elo theo ô đã khử sức mạnh chung của quân và hiệu ứng chung của ô: dương = quân này hợp ô đó hơn các quân khác. Chênh lệch lớn = quân phụ thuộc vị trí (cần mô tả rõ cho người chơi, hoặc bot/người đang xếp sai).

| Quân | Ô tốt nhất | Ô tệ nhất | Chênh | Ô 0 | Ô 1 | Ô 2 | Ô 3 | Ô 4 |
|---|---|---|---|---|---|---|---|---|
| Cóc | 4 | 0 | 94 | -30 | -14 | -13 | -7 | +64 |
| Kiến | 0 | 4 | 91 | +32 | +14 | +12 | +0 | -59 |
| Rắn (Tỵ) | 3 | 1 | 59 | – | -29 | +3 | +30 | -4 |
| Ngựa (Ngọ) | 4 | 0 | 57 | -25 | -9 | -14 | +16 | +32 |
| Cá sấu | 4 | 1 | 47 | -13 | -18 | +10 | -8 | +29 |
| Gà (Dậu) | 1 | 2 | 43 | – | +26 | -17 | -15 | +5 |
| Nhím | 0 | 4 | 43 | +19 | +10 | +11 | -17 | -23 |
| Hạc | 1 | 2 | 40 | – | +17 | -22 | +5 | – |
| Mèo (Mão) | 3 | 4 | 38 | -1 | -3 | +10 | +16 | -22 |
| Vịt | 1 | 4 | 33 | +7 | +13 | +0 | -1 | -20 |
| Rái cá | 2 | 3 | 29 | – | +7 | +11 | -18 | – |
| Muỗi | 1 | 4 | 29 | -2 | +15 | +3 | -3 | -13 |

_SHAP trên 3000 dòng test, interaction trên 2000 dòng. Mô hình đầy đủ lưu ở `surrogate_model.txt` (định dạng LightGBM, có thể dùng làm hàm đánh giá nhanh cho SearchAgent)._