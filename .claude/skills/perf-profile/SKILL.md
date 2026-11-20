---
name: perf-profile
description: "Tìm điểm nghẽn hiệu năng: tốc độ engine giao tranh và quyết định AI (µs/quyết định), cấp phát GC trong Update của View, chi phí trên Android. Xếp hạng đề xuất tối ưu. 'Game giật', 'tối ưu hiệu năng', 'AI chậm'."
argument-hint: "[combat|ai|view|android|all]"
---

# Perf Profile

Số đo thật > phỏng đoán. Phần không có số đo ghi **CHƯA ĐO** và nêu cách đo; không viết "dư sức" khi chưa đo.

## 1. Ngân sách (đề xuất nếu tài liệu chưa có – nói rõ là đề xuất)
- 60 FPS desktop, ≥ 30 FPS Android tầm trung (16,7 / 33 ms mỗi khung).
- Quyết định AI tướng: so với số trong `Tools/Balance/reports/combat-eval-*.md` và `m10-ai/` (cột µs/quyết định). RlBrain (MLP) không được chậm hơn nhiều lần UtilityBrain.
- Mô phỏng: `run` ~170 ván/giây (README Tools/Balance) – tụt nhiều là hồi quy.
- GC: 0 B cấp phát mỗi khung trong pha giao tranh ở View.

## 2. Đo
- **Logic/AI:** `cd Tools/Balance/BalanceSim && dotnet run -c Release -- combat-eval --brains rule,utility,rl:../models/combat-l2.json --pairs 100 --seed 1` → đọc µs/quyết định; `run --games 500` → ván/giây. So với báo cáo cũ cùng seed.
- **Code hot path** (đọc code): `Logic/Tft/Combat/` (vòng lặp tick, tìm mục tiêu, `HexPathfinder`), `CombatObs.cs`, `RlPolicy` – tìm LINQ, `new List`/closure/boxing trong vòng lặp, tìm kiếm O(n²) không cần, `Dictionary` tạo lại mỗi tick.
- **View** (`Scripts/View/`): `Update`/`LateUpdate` có `GetComponent`, `Find`, nối chuỗi, `ToString()` cho số mỗi khung, LINQ, `Instantiate`/`Destroy` thay vì pool (số sát thương, hiệu ứng), Canvas lớn rebuild mỗi khung.
- **Android:** nhắc người dùng dùng Unity Profiler qua Development Build + USB; agent không đo được thiết bị.

## 3. Báo cáo
```
## Perf Profile: <phạm vi> – <ngày>
| Chỉ số | Ngân sách | Đo được | Nguồn |
### Điểm nóng (theo ảnh hưởng ước tính) | File:dòng | Vấn đề | Đề xuất | Công |
### Làm nhanh (< 1 giờ) / Cần đo thêm
**Kết luận: ĐẠT / VƯỢT NGÂN SÁCH / CHƯA ĐO**
```
Tối ưu trong Logic phải giữ kết quả tất định: chạy lại test và so `summary.md` cùng seed trước/sau. Sửa View → ghi HANDOFF.md cho làn VIEW.
