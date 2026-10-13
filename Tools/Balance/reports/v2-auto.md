> **KHÔNG CÒN HIỆU LỰC (2026-10-13):** tạo trước khi bộ kiểm định tìm ra lỗi RNG tương quan và CI quá hẹp. Đừng áp vào game; xem `validation-*.md`.

# Auto-balance `v2-auto`

Agents search · 600 ván/lần đo · seed 1 · tối đa ±2/chỉ số. Hàm lỗi 0.0805 → **0.0505** · hoà 18.7%.

## Thay đổi đề xuất (so với gốc)
| Quân | Trước | Sau | Kỹ năng | Thắng trận sau |
|---|---|---|---|---|
| Chó (Tuất) | 3/4 | 3/3 | `start_zodiac_guard` value 2→1 | 47.7% |
| Dê (Mùi) | 2/4 | 2/3 |  | 49.3% |
| Lân | 6/6 | 7/6 |  | 48.9% |
| Lợn (Hợi) | 4/6 | 4/6 | `end_turn_bank` value 1→2 | 55.4% |
| Hổ (Dần) | 6/6 | 5/6 | `faint_strike_front` value 100→90 | 49.2% |

## Cần người xem / sửa thiết kế
- Cá chép (57%)
- Chuột (Tý) (59%)
- Cóc (56%)

## Nhật ký
```
[gốc] lỗi 0.0805 · hoà 18.2% · lệch: Hổ (Dần) 61%, Chuột (Tý) 60%, Chó (Tuất) 59%, Dê (Mùi) 58%, Nhím 45%, Cá sấu 45%, Vịt 44%, Lợn (Hợi) 43%, Lân 43% (99s)
[vòng 1: Hổ (Dần) công -1, Chó (Tuất) máu -1, Dê (Mùi) máu -1, Lân công +1] lỗi 0.0606 · hoà 19.0% · lệch: Chuột (Tý) 60%, Hổ (Dần) 59%, Chó (Tuất) 57%, Cá chép 56%, Lợn (Hợi) 45% (100s)
  → GIỮ (4 thay đổi)
[vòng 2: Hổ (Dần) máu -1, Chó (Tuất) công -1, Cá chép máu -1, Lợn (Hợi) công +1] lỗi 0.0747 · hoà 19.4% · lệch: Hổ (Dần) 60%, Chuột (Tý) 59%, Chó (Tuất) 56%, Cóc 55%, Vịt 44%, Lợn (Hợi) 44%, Lân 44% (101s)
[vòng 2 (riêng): Hổ (Dần) máu -1] lỗi 0.0637 · hoà 19.2% · lệch: Chuột (Tý) 61%, Cá chép 58%, Chó (Tuất) 56%, Hổ (Dần) 56%, Lợn (Hợi) 45%, Rắn (Tỵ) 44% (102s)
  → BỎ
[vòng 3: Hổ (Dần) công -1, Chó (Tuất) máu -1, Lợn (Hợi) máu +1] lỗi 0.0673 · hoà 18.8% · lệch: Chuột (Tý) 60%, Hổ (Dần) 57%, Cá chép 57%, Chó (Tuất) 56%, Cóc 55%, Vịt 45%, Lợn (Hợi) 45%, Rắn (Tỵ) 42% (87s)
[vòng 3 (riêng): Hổ (Dần) công -1] lỗi 0.0606 · hoà 18.9% · lệch: Chuột (Tý) 61%, Chó (Tuất) 57%, Hổ (Dần) 55%, Cá chép 55%, Lợn (Hợi) 44% (84s)
  → GIỮ (1 thay đổi)
[vòng 4: Chó (Tuất) kỹ năng -1, Lợn (Hợi) kỹ năng +1, Hổ (Dần) kỹ năng -10] lỗi 0.0516 · hoà 18.6% · lệch: Chuột (Tý) 58%, Cá chép 57%, Cóc 56%, Lợn (Hợi) 55%, Vịt 44%, Hổ (Dần) 43% (90s)
  → GIỮ (3 thay đổi)
[vòng 5: Hổ (Dần) công +1, Cóc máu -1, Vịt máu +1, Lợn (Hợi) máu -1] lỗi 0.0735 · hoà 22.5% · lệch: Chuột (Tý) 59%, Cá chép 58%, Rái cá 40% (94s)
[vòng 5 (riêng): Hổ (Dần) công +1] lỗi 0.0505 · hoà 18.7% · lệch: Chuột (Tý) 59%, Cá chép 57%, Cóc 56%, Lợn (Hợi) 55%, Vịt 43%, Rắn (Tỵ) 43% (94s)
  → GIỮ (1 thay đổi)
[vòng 6: Rắn (Tỵ) công +1, Vịt công +1, Lợn (Hợi) công -1] lỗi 0.0547 · hoà 19.6% · lệch: Chuột (Tý) 57%, Cóc 56%, Mèo (Mão) 44%, Ngựa (Ngọ) 43% (95s)
[vòng 6 (riêng): Rắn (Tỵ) công +1] lỗi 0.0527 · hoà 18.8% · lệch: Cá chép 59%, Chuột (Tý) 58%, Cóc 57%, Ngựa (Ngọ) 45%, Vịt 45% (94s)
  → BỎ
```

## Kiểm định (1500 ván, seed 7777778 – chưa dùng khi tối ưu)
```
[base] lỗi 0.1212 · hoà 18.8% · lệch: Rồng (Thìn) 63%, Hổ (Dần) 62%, Chuột (Tý) 61%, Chó (Tuất) 60%, Cá chép 57%, Dê (Mùi) 56%, Vịt 45%, Rái cá 45%, Lợn (Hợi) 44%, Voi 36% (193s)
[v2-auto] lỗi 0.0808 · hoà 19.5% · lệch: Chuột (Tý) 60%, Chim Lạc 59%, Cá chép 57%, Cóc 57%, Khỉ (Thân) 45%, Trâu (Sửu) 45%, Lân 45%, Chó (Tuất) 45%, Rái cá 44%, Vịt 44%, Ngựa (Ngọ) 44% (309s)
Hàm lỗi: base 0.1212 → v2-auto 0.0808 (tốt hơn)
  Chuột (Tý)       61.4% →   60.3% ±1.1% MẠNH
  Chim Lạc         59.4% →   59.4% ±5.5% MẠNH
  Cá chép          56.6% →   57.0% ±2.6% MẠNH
  Cóc              52.3% →   56.9% ±1.0% MẠNH
  Lợn (Hợi)        44.1% →   54.9% ±1.4% 
  Hổ (Dần)         61.8% →   53.9% ±2.3% 
  Rồng (Thìn)      62.8% →   53.6% ±6.8% ít mẫu
  Sao la           31.4% →   53.4% ±7.7% ít mẫu
  Thỏ Ngọc         32.6% →   53.2% ±12.4% ít mẫu
  Voi              36.1% →   51.8% ±4.1% 
  Dê (Mùi)         56.2% →   51.4% ±2.2% 
  Gấu              50.9% →   51.4% ±1.6% 
  Hạc              48.5% →   50.4% ±1.4% 
  Kiến             50.7% →   50.2% ±0.9% 
  Rùa              48.6% →   49.6% ±1.3% 
  Kim Quy          57.3% →   48.9% ±8.3% ít mẫu
  Cá sấu           46.5% →   48.8% ±1.7% 
  Gà (Dậu)         50.9% →   48.4% ±1.9% 
  Muỗi             45.9% →   48.0% ±0.9% 
  Phượng hoàng     40.7% →   47.7% ±5.1% 
  Nhím             45.9% →   47.5% ±1.0% 
  Mèo (Mão)        49.3% →   45.8% ±1.2% 
  Rắn (Tỵ)         47.0% →   45.1% ±1.9% 
  Khỉ (Thân)       46.5% →   45.0% ±4.2% YẾU
  Trâu (Sửu)       48.7% →   44.8% ±3.1% YẾU
  Lân              45.1% →   44.7% ±2.6% YẾU
  Chó (Tuất)       60.1% →   44.6% ±2.2% YẾU
  Rái cá           44.9% →   44.3% ±2.1% YẾU
  Vịt              44.9% →   44.2% ±0.9% YẾU
  Ngựa (Ngọ)       48.3% →   44.0% ±2.0% YẾU
```
