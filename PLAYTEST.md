# PLAYTEST – cân bằng bằng mô phỏng bot (2026-10-12)

**Cách đo:** giải đấu 8 `BotPlayer` × 12 vòng × 2000 lượt (96.000 trận), ghép cặp ngẫu nhiên, đọc chỉ số thật từ `Data/Units`. Tỉ lệ thắng = số trận thắng / số trận có quân đó trong đội (bỏ hoà). Mục tiêu: mọi quân 45–55%.

**Giới hạn:** bot không biết tận dụng kỹ năng bán / cộng exp (Vịt, Rái cá, Sao la), nên các quân này bị đánh giá thấp hơn thực tế. Số liệu tier 6 và Khỉ ít mẫu. **Vẫn cần người chơi thật** (task M8).

## Đã chỉnh
| Quân | Trước → Sau | Lý do (tỉ lệ thắng trước) |
|---|---|---|
| Cá chép | 2/2 → 1/2, kỹ năng cuối lượt **+1/+1 → +1 máu** | 73% – tăng chỉ số vĩnh viễn mỗi lượt, lăn cầu tuyết |
| Khỉ (Thân) | 2/3 → 1/3, kỹ năng **+2/+2 → +1/+1** | 77% – như trên |
| Chuột (Tý) | 1/3 → 1/1 | 58–62% |
| Dê (Mùi) | 2/5 → 2/4 | 56–58% |
| Vịt, Rái cá, Nhím, Hạc | +1 máu hoặc +1 công | 42–45% |
| Rắn, Lân, Sao la, Phượng hoàng | +1–2 chỉ số | 41–43% |
| Tier 4–5 (Gấu, Cá sấu, Lợn, Ngựa, Voi, Hổ, Trâu) | +1 máu (Gấu/Voi +1 công) | trung bình tier 4–5 chỉ 46% < tier 1–3 |

## Kết quả sau chỉnh (2000 lượt)
- Trung bình theo tier: T1 51.6 · T2 48.3 · T3 51.4 · T4 50.2 · T5 48.6 · T6 51.2.
- Trong khoảng 46–56%: 24/30 quân.
- Còn lệch: **Chuột 62%** (kỹ năng khi mua cộng dồn mỗi lần gộp – cần người chơi thử), **Khỉ 61% / Chim Lạc 62%** (ít mẫu), **Dê 58%**, **Sao la 43% / Rái cá 44%** (bot không khai thác).
- Tỉ lệ hoà 21% – hơi cao; nếu người chơi thấy trận dài/nhạt, cân nhắc giảm máu tier 5–6.

## Việc tiếp theo
1. Người chơi thật chơi ~10 ván (Standard + Blitz), ghi quân "bắt buộc phải mua" và quân "không bao giờ mua".
2. Nếu Chuột vẫn mạnh: đổi kỹ năng thành "+1 máu cho 1 đồng đội ngẫu nhiên".
3. Chạy lại mô phỏng sau mỗi lần đổi số (công cụ ở scratchpad của Claude – nhờ Claude chạy).
