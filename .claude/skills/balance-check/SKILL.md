---
name: balance-check
description: "Kiểm tra cân bằng TFT: tướng/tộc hệ/trang bị/kinh tế lệch, chiến thuật áp đảo. Đối chiếu GAME_DESIGN_TFT.md với số liệu mô phỏng BalanceSim. 'Check balance', 'tướng nào quá mạnh'."
argument-hint: "[economy|units|traits|items|bots|<đường dẫn summary.md>]"
---

# Balance Check (TFT)

Đọc số liệu thật, so với mục tiêu thiết kế, báo cáo chỗ lệch. Không đoán.

## 0. Không có dữ liệu thì nói "không đánh giá được"
Liệt kê đầu vào cần đọc, ghi FOUND / ABSENT cho từng cái. Phần nào thiếu dữ liệu ghi **NOT ASSESSED – thiếu dữ liệu** kèm lệnh tạo ra nó. Không suy số từ chỗ khác, không tô xanh khi chưa đo.

## 1. Xác định phạm vi từ `$ARGUMENTS`
- `economy` – vàng, lãi, chuỗi thắng/thua, XP, giá reroll (GAME_DESIGN_TFT.md mục 2)
- `units` – 30 tướng, giá 1–5, sao (mục 5)
- `traits` – 12 tộc/hệ, mốc 2/4 (mục 4)
- `items` – 5 thành phần, 15 đồ ghép (mục 6)
- `bots` – độ khó bot (mục 8)
- đường dẫn file – đọc thẳng file đó
Không có tham số → hỏi người dùng.

## 2. Nguồn dữ liệu
- Mục tiêu: `GAME_DESIGN_TFT.md` (tìm heading bằng Grep `^#`, đọc đúng đoạn) và "Nhật ký thay đổi số liệu" cuối file.
- Số liệu trong code: `Assets/_Game/Scripts/Logic/Tft/` (`TftCatalog.cs`, `Defs.cs`, `TftRules.cs`, `EffectNumbers.cs`), `Assets/_Game/Data/Tft/`, `Assets/_Game/Data/Balance/`.
- Kết quả mô phỏng: `Tools/Balance/runs/tft-*/summary.md`, `games.jsonl`, báo cáo cũ trong `Tools/Balance/reports/` (`tft-m5-normal.md`, `tft-balance-v*.md`).
- Chưa có lần chạy mới phù hợp → đề nghị chạy (hỏi trước vì mất vài phút):
  ```bash
  cd Tools/Balance/BalanceSim && dotnet run -c Release -- run --games 2000 --bots normal --seed 1
  ```

## 3. Phân tích
- So từng số trong code với số trong tài liệu. Lệch giữa code và tài liệu là một dòng riêng (chạy `/consistency-check` nếu nhiều).
- **Tướng/tộc hệ:** tỉ lệ top-4 và hạng trung bình theo đội cuối ván. Mức tham chiếu: 8 ghế cùng mức → top-4 kỳ vọng 50%. Đánh dấu chênh > ±10 điểm % khi mẫu ≥ 300 đội; ghi cỡ mẫu và khoảng tin cậy (Wilson) cho mọi kết luận.
- **Áp đảo:** một tộc/hệ hay tướng xuất hiện ở > 40% đội top-1; một món đồ luôn được chọn.
- **Vô dụng:** tướng/tộc hệ/đồ hầu như không xuất hiện hoặc top-4 < 35%.
- **Kinh tế:** độ dài ván (số vòng TB), vàng tích luỹ theo vòng, có vòng lặp vàng vô hạn không, reroll có đáng không ở các mốc cấp.
- **Giao tranh:** tỉ lệ hoà PvP, độ dài trận (quá ngắn → sát thương quá cao; chạm giới hạn thời gian → hồi/giáp quá cao).
- Mô phỏng tất định theo seed: khi so hai cấu hình phải chạy cùng seed.

## 4. Báo cáo
```
## Balance Check: <phạm vi> – <YYYY-MM-DD>
### Nguồn dữ liệu (file, seed, số ván)
### Kết luận: NOT ASSESSED / ỔN / CẦN CHỈNH / NGHIÊM TRỌNG
### Lệch so với thiết kế
| Mục | Mục tiêu | Thực tế | Mẫu | Vấn đề |
### Chiến thuật áp đảo / thứ vô dụng
### Đề xuất (ưu tiên) | Vấn đề | Sửa gì (số cụ thể) | Ảnh hưởng dự kiến |
```
Chọn kết luận theo phát hiện tệ nhất: NGHIÊM TRỌNG (áp đảo, ván không kết thúc, vòng lặp vàng) > CẦN CHỈNH > NOT ASSESSED > ỔN.

## 5. Sau báo cáo
Hỏi người dùng: sửa mục ưu tiên cao nhất / lưu vào `Tools/Balance/reports/balance-check-<phạm vi>-<ngày>.md` / dừng.
Khi sửa số: chỉ sửa trong làn được phép (Logic, Tools/Balance); số trong `Assets/_Game/Data/` thuộc làn VIEW → ghi đề xuất vào `HANDOFF.md`. Mọi thay đổi số liệu ghi vào "Nhật ký thay đổi số liệu" của `GAME_DESIGN_TFT.md`, chạy lại mô phỏng cùng seed để so trước/sau, và chạy test Logic.
