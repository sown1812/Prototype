# GAME DESIGN – bản TFT (v2, chốt 2026-10-25)

Thay thế toàn bộ luật kiểu Super Auto Pets. Chủ đề **fantasy chung**, đồ họa **2D pixel art**, chạy **Android (Google Play) + web**, màn hình **ngang**.
Trọng tâm đồ án: **AI điều khiển tướng trong giao tranh** (3 mức). Cân bằng chỉ còn mô phỏng + thống kê, bỏ LightGBM / CMA-ES / LLM.
Task: `ROADMAP_TFT.md`. Đồ họa: `ART_PROMPTS_PIXEL.md`.

Số liệu dưới đây là mặc định để bắt đầu; làn LOGIC được chỉnh khi chơi thử, ghi lại thay đổi ở cuối file.

---

## 1. Vòng lặp ván đấu

| Mục | Giá trị |
|---|---|
| Người chơi | 8 (thiếu thì bot lấp chỗ) |
| Máu khởi đầu | 100 |
| Bàn cờ | lục giác đỉnh nhọn (pointy-top), 7 cột × 4 hàng mỗi bên (cả trận 7 × 8) |
| Hàng chờ | 9 ô tướng + 10 ô trang bị |
| Pha chuẩn bị | 30 giây (online), không giới hạn khi chơi với máy |
| Giao tranh | tối đa 30 giây + 10 giây hiệp phụ (sát thương +25% mỗi giây, hồi máu giảm nửa); hết giờ thì cả hai bên thua |
| Vòng PvE | vòng 1–3, sau đó vòng 9, 15, 21, 27 (đánh quái, rơi trang bị/vàng) |
| Sát thương khi thua | theo vòng (4–8: 2 · 9–14: 5 · 15–20: 8 · 21+: 12) + tổng số sao tướng địch còn sống |
| Ghép cặp | ngẫu nhiên, tránh gặp lại 2 vòng gần nhất; lẻ người thì đánh bóng (đội hình đã lưu) |
| Kết thúc | người cuối còn máu thắng; xếp hạng 1–8 theo thứ tự bị loại |

## 2. Kinh tế, cấp, cửa hàng

- Thu nhập mỗi vòng: **5 vàng** + lãi **1 vàng / 10 vàng đang giữ (tối đa +5)** + chuỗi thắng/thua (2–3: +1, 4: +2, 5+: +3) + thắng PvP: +1.
- Đổi tướng (reroll): **2 vàng**. Khoá cửa hàng: miễn phí.
- Mua kinh nghiệm: **4 vàng = 4 EXP**; tự cộng **2 EXP** mỗi vòng.
- Cấp **n** = tối đa **n** tướng trên sân (cấp 1–9). EXP cần để lên cấp 2→9: `2, 2, 6, 10, 20, 36, 56, 80`.
- Cửa hàng 5 ô. Tỉ lệ ra tướng theo cấp (giá 1/2/3/4/5, %):

| Cấp | 1 | 2 | 3 | 4 | 5 |
|---|---|---|---|---|---|
| 1–2 | 100 | 0 | 0 | 0 | 0 |
| 3 | 75 | 25 | 0 | 0 | 0 |
| 4 | 55 | 30 | 15 | 0 | 0 |
| 5 | 45 | 33 | 20 | 2 | 0 |
| 6 | 30 | 40 | 25 | 5 | 0 |
| 7 | 19 | 30 | 35 | 15 | 1 |
| 8 | 18 | 25 | 32 | 22 | 3 |
| 9 | 10 | 20 | 25 | 35 | 10 |

- Kho tướng dùng chung cả phòng, số bản mỗi tướng theo giá: **29 / 22 / 18 / 12 / 10**. Bị loại thì trả tướng về kho.
- Nâng sao: 3 bản giống nhau → 2★; 3 bản 2★ → 3★ (gộp cả hàng chờ lẫn sân). Được mua khi hàng chờ đầy nếu lần mua đó tạo ra gộp sao.
- Máu và Công nhân **×1.8** mỗi sao; kỹ năng có 3 mức theo sao.
- Bán: 1★ = giá; 2★ = 3 × giá − 1 (giá 1 thì = 3); 3★ = 9 × giá − 1. Trang bị trên tướng bán về hàng chờ trang bị.

## 3. Giao tranh

- Mô phỏng theo tick **50 ms** (20 tick/giây). Máu, sát thương, thời gian dùng **số nguyên** (ms, điểm) để cùng seed cho cùng kết quả trên mọi nền tảng. Mọi ngẫu nhiên đi qua `IRandom`.
- Online: **server mô phỏng, gửi nhật ký sự kiện**, client chỉ phát lại. Chơi với máy: mô phỏng ngay trên máy.
- Chỉ số tướng: Máu, Công (AD), Sức mạnh phép (AP, mặc định 100 = 100%), Tốc đánh (đòn/giây ×100), Giáp, Kháng phép, Tầm đánh (ô), Năng lượng (khởi đầu / tối đa), Chí mạng 25% × 140%, Tốc chạy (ms mỗi ô, mặc định 500).
- Giảm sát thương: `sát thương × 100 / (100 + Giáp hoặc Kháng phép)`. Ba loại: vật lý, phép, chuẩn.
- Năng lượng: +10 mỗi đòn đánh; bị đánh +1 mỗi 1% máu tối đa mất (tối đa +15 mỗi lần). Đầy thì dùng kỹ năng, về 0 (trừ khi trang bị cho thêm).
- Di chuyển từng ô, có **giữ chỗ ô đích** để hai tướng không chồng nhau; tìm đường trên lưới lục giác (BFS, mọi bước cùng chi phí), hoà điểm phá theo thứ tự hướng cố định.
- Trạng thái: choáng, khiêu khích, khiên, thiêu đốt, hồi máu, giảm sát thương, tăng tốc đánh, miễn khống chế.
- **Công bằng hai phe:** phe B quay 180° (`(6 − c, 7 − r)`, đối xứng tâm chính xác trên lưới odd-r 7×8); mỗi tick hai phe hành động xen kẽ, phe đi trước đổi luân phiên; thứ tự hướng khi tìm đường xoay theo phe. Đo trên trận gương: hai phe thắng ngang nhau.

## 4. Tộc/hệ (12) – mỗi tộc/hệ đúng 5 tướng, mốc 2 / 4

Số đã chỉnh theo mô phỏng ngày 2026-10-26: lượt 1 với bot Thường (`Tools/Balance/reports/tft-balance-v1.md`), lượt 2 với bot Khó (`tft-balance-v2-hard.md`). Số trong code (kỹ năng, tộc/hệ, hiệu ứng trang bị) chỉ nằm ở `Logic/Tft/EffectNumbers.cs`; đổi số ở đó rồi cập nhật bảng này.

| Loại | Id | Tên VI / EN | Mốc 2 | Mốc 4 |
|---|---|---|---|---|
| Tộc | kingdom | Vương Quốc / Kingdom | tướng Vương Quốc +20% máu | cả đội +20% máu |
| Tộc | sylvan | Rừng Thiêng / Sylvan | tướng Rừng Thiêng hồi 2% máu/giây | 3%, cả đội 1% |
| Tộc | undead | Tử Linh / Undead | địch −10 giáp và kháng phép | −20 |
| Tộc | dragonkin | Long Tộc / Dragonkin | tướng Long Tộc +25 kháng phép, +15 AP | +60 kháng phép, +40 AP |
| Tộc | beastfolk | Thú Nhân / Beastfolk | tướng Thú Nhân +20% tốc đánh | cả đội +35%, Thú Nhân +45% |
| Tộc | dwarf | Người Lùn / Dwarf | tướng Người Lùn nhận khiên 250 đầu trận | 350 |
| Hệ | guardian | Hộ Vệ / Guardian | Hộ Vệ +25 giáp | cả đội +10, Hộ Vệ +40 |
| Hệ | brawler | Đấu Sĩ / Brawler | Đấu Sĩ +30% máu | +70% |
| Hệ | ranger | Xạ Thủ / Ranger | mỗi 3 giây +10% tốc đánh (cộng dồn) | +25% |
| Hệ | mage | Pháp Sư / Mage | Pháp Sư +25 AP | +60 AP |
| Hệ | assassin | Sát Thủ / Assassin | đầu trận nhảy ra sau tuyến địch; +20% chí mạng | +25% chí mạng, +10% sát thương chí mạng |
| Hệ | mystic | Trợ Thủ / Mystic | cả đội +20 kháng phép | +45, hồi 4 năng lượng/giây cho đồng minh |

## 5. Roster 30 tướng (giá 1–5: 8 / 7 / 6 / 5 / 4)

Vai trò dùng cho AI: **tank** (Hộ Vệ, Đấu Sĩ), **ranged** (Xạ Thủ, Pháp Sư), **assassin**, **support** (Trợ Thủ).

| # | id | Tên VI | Tên EN | Giá | Tộc | Hệ | Kỹ năng (ý tưởng, làn LOGIC chốt số) |
|---|---|---|---|---|---|---|---|
| 1 | shield_knight | Hiệp Sĩ Khiên | Shield Knight | 1 | kingdom | guardian | Nhận khiên, khiêu khích địch kề bên 2 giây |
| 2 | royal_archer | Cung Thủ Hoàng Gia | Royal Archer | 1 | kingdom | ranger | Bắn 3 mũi tên vào mục tiêu |
| 3 | court_mage | Pháp Sư Cung Đình | Court Mage | 2 | kingdom | mage | Cầu phép nổ vùng 1 ô quanh mục tiêu |
| 4 | gladiator | Đấu Sĩ Giác Đấu | Gladiator | 3 | kingdom | brawler | Đập chuỳ, choáng mục tiêu 1.5 giây |
| 5 | high_priestess | Thánh Nữ | High Priestess | 4 | kingdom | mystic | Hồi máu 3 đồng minh thấp máu nhất |
| 6 | sprite | Tinh Linh Rừng | Forest Sprite | 1 | sylvan | mystic | Hồi máu + khiên nhỏ cho đồng minh thấp máu nhất |
| 7 | elf_ranger | Du Hiệp Tiên | Elf Ranger | 2 | sylvan | ranger | Mũi tên xuyên thẳng một hàng |
| 8 | treant | Người Cây | Treant | 2 | sylvan | brawler | Mọc rễ: hồi máu và giảm sát thương nhận 3 giây |
| 9 | night_blade | Kiếm Khách Ánh Trăng | Moon Blade | 3 | sylvan | assassin | Lướt sau lưng mục tiêu máu thấp nhất, chém 2 lần |
| 10 | archdruid | Đại Tư Tế Rừng | Archdruid | 5 | sylvan | mage | Dây leo trói và gây sát thương mọi địch trong vùng 2 ô |
| 11 | skeleton | Chiến Binh Xương | Skeleton Warrior | 1 | undead | brawler | Đòn rìu gây sát thương + hút máu |
| 12 | bone_archer | Cung Thủ Xương | Bone Archer | 2 | undead | ranger | Mũi tên độc thiêu đốt mục tiêu |
| 13 | vampire | Ma Cà Rồng | Vampire | 3 | undead | assassin | Cắn mục tiêu, hồi máu bằng sát thương gây ra |
| 14 | death_knight | Kỵ Sĩ Tử Thần | Death Knight | 4 | undead | guardian | Chém nón phía trước, giảm sát thương địch trúng đòn |
| 15 | lich | Vua Tử Linh | Lich | 4 | undead | mage | Tia phép nảy 4 mục tiêu |
| 16 | whelp | Rồng Con | Dragon Whelp | 1 | dragonkin | mage | Phun cầu lửa vào mục tiêu |
| 17 | drake_knight | Kỵ Sĩ Rồng | Drake Knight | 2 | dragonkin | guardian | Lao vào mục tiêu, choáng 1 giây, nhận khiên |
| 18 | dragonborn | Chiến Binh Long Tộc | Dragonborn | 3 | dragonkin | brawler | Đấm lửa liên hoàn 3 đòn |
| 19 | shadow_drake | Rồng Bóng Đêm | Shadow Drake | 4 | dragonkin | assassin | Bay đến tướng địch xa nhất, xé gây sát thương lớn |
| 20 | elder_dragon | Rồng Cổ Đại | Elder Dragon | 5 | dragonkin | mystic | Ngọc rồng: hồi máu cả đội, tăng kháng phép 4 giây |
| 21 | panther | Báo Đen | Panther Stalker | 1 | beastfolk | assassin | Vồ mục tiêu, đòn tiếp theo chắc chắn chí mạng |
| 22 | werewolf | Người Sói | Werewolf | 2 | beastfolk | brawler | Tru: +tốc đánh và hút máu 4 giây |
| 23 | fox_archer | Cung Thủ Cáo | Fox Archer | 3 | beastfolk | ranger | Mưa tên vùng 1 ô |
| 24 | shaman | Pháp Sư Thú Tộc | Beast Shaman | 3 | beastfolk | mystic | Gọi hồn thú: đồng minh quanh 2 ô +tốc đánh |
| 25 | lion_king | Vua Sư Tử | Lion King | 5 | beastfolk | guardian | Gầm: choáng địch quanh 2 ô, cả đội +giáp |
| 26 | dwarf_guard | Vệ Binh Lùn | Dwarf Guard | 1 | dwarf | guardian | Dựng khiên giảm 50% sát thương 2 giây |
| 27 | saboteur | Thợ Mìn Lùn | Dwarf Saboteur | 1 | dwarf | assassin | Ném bom vào tuyến sau địch |
| 28 | rune_priest | Thầy Rune | Rune Priest | 2 | dwarf | mystic | Khắc rune: khiên cho 2 đồng minh |
| 29 | runesmith | Thợ Rèn Rune | Runesmith | 4 | dwarf | mage | Nện búa, sóng rune theo hàng thẳng |
| 30 | gunner | Pháo Thủ | Dwarf Cannoneer | 5 | dwarf | ranger | Bắn pháo nổ vùng lớn ở cụm địch đông nhất |

Quái PvE: **slime** (Chất Nhờn), **dire_wolf** (Sói Hoang), **stone_golem** (Golem Đá). Vòng 1–3 rơi chắc 1 thành phần trang bị; vòng PvE sau rơi 1–2 thành phần hoặc vàng.

## 6. Trang bị – 5 thành phần, 15 đồ ghép, tối đa 3 món/tướng

Thành phần: **sword** Kiếm Sắt (+10 Công) · **bow** Cung Gỗ (+10% tốc đánh) · **rod** Gậy Phép (+10 AP) · **flask** Bình Năng Lượng (+15 năng lượng khởi đầu) · **vest** Giáp Xích (+20 giáp, +20 kháng phép).
Lắp thành phần thứ hai lên tướng đang có một thành phần thì tự ghép. Đồ ghép = tổng chỉ số hai thành phần + hiệu ứng:

| id | Công thức | Tên VI / EN | Hiệu ứng |
|---|---|---|---|
| greatblade | sword+sword | Đại Đao / Greatblade | +20% sát thương gây ra |
| windblade | sword+bow | Song Kiếm Gió / Windblade | mỗi đòn đánh +5% tốc đánh (cộng dồn) |
| spellblade | sword+rod | Kiếm Phép / Spellblade | hút máu 20% mọi sát thương |
| mana_edge | sword+flask | Lưỡi Năng Lượng / Mana Edge | đòn đánh +5 năng lượng |
| guardian_sword | sword+vest | Kiếm Hộ Thân / Guardian Sword | máu dưới 40%: khiên 25% máu tối đa (1 lần) |
| stormbow | bow+bow | Cung Bão / Stormbow | đòn đánh nảy sang 1 địch gần |
| arcane_crossbow | bow+rod | Nỏ Phép / Arcane Crossbow | đòn đánh +30 sát thương phép |
| swift_charm | bow+flask | Bùa Tốc / Swift Charm | sau khi dùng kỹ năng +30% tốc đánh 3 giây |
| thorn_mail | bow+vest | Giáp Gai / Thorn Mail | phản 20 sát thương phép khi bị đánh |
| wizard_hat | rod+rod | Mũ Phù Thủy / Wizard Hat | +40 AP |
| scepter | rod+flask | Quyền Trượng / Scepter | dùng kỹ năng hồi 15 năng lượng |
| flame_cloak | rod+vest | Áo Choàng Lửa / Flame Cloak | thiêu đốt địch kề bên mỗi giây |
| origin_gem | flask+flask | Ngọc Khởi Nguyên / Origin Gem | +30 năng lượng khởi đầu |
| amulet | flask+vest | Bùa Hộ Mệnh / Amulet | đầu trận khiên 300, miễn choáng 4 giây |
| steel_shield | vest+vest | Khiên Thép / Steel Shield | giảm 10% sát thương nhận |

## 7. AI điều khiển tướng (trọng tâm đồ án)

Giao diện chung (C# thuần trong Logic):
```
IUnitBrain.Decide(UnitObservation obs) -> UnitAction
UnitAction = Hold | Attack(targetId) | Step(hexDir) | Cast(targetId | hex)
```
Engine gọi `Decide` khi tướng rảnh (xong hành động trước); engine lo thời gian, tầm đánh, năng lượng. Hành động không hợp lệ bị che (mask).

| Mức | Brain | Cách làm |
|---|---|---|
| L0 | `RuleBrain` | Luật cố định kiểu Pokemon Auto Chess: bám mục tiêu cũ, mất mục tiêu thì chọn địch gần nhất, A* một bước, đầy năng lượng thì dùng kỹ năng lên mục tiêu hiện tại |
| L1 | `UtilityBrain` | Cây hành vi nhỏ chọn chế độ (giao chiến / rút lui / hỗ trợ) + Utility AI chấm điểm mục tiêu và ô đứng theo vai trò: tank giữ tuyến và che đồng minh, ranged giữ tầm tối đa và lùi khi bị áp sát, assassin ưu tiên tuyến sau máu thấp, support đứng gần đồng minh; dồn sát thương, chọn thời điểm dùng kỹ năng (vùng ≥ 2 địch, hồi máu khi đồng minh < 50%). Trọng số theo vai trò nằm trong data |
| L2 | `RlBrain` | Một chính sách dùng chung cho mọi tướng (parameter sharing). Quan sát: bản thân + 4 đồng minh và 4 địch gần nhất (toạ độ tương đối, máu %, năng lượng %, vai trò, số địch đang nhắm). Hành động rời rạc có mask: giữ, đánh địch i, bước 6 hướng, dùng kỹ năng lên địch/đồng minh i. Thưởng: thắng +1 / thua −1 + sát thương gây ra − nhận (chuẩn hoá). Huấn luyện PPO tự đấu với L0, L1 và checkpoint cũ, tăng dần 1v1 → 3v3 → đội đầy đủ |

- Môi trường huấn luyện dùng lại khuôn `BalanceSim serve` (JSON-lines, nhiều trận song song) + `py/` (MaskablePPO đã có).
- Suy luận: xuất trọng số mạng nhỏ (MLP 2 × 128) ra JSON, chạy **forward bằng C# thuần** trong Logic → chạy được trên Android, server, BalanceSim mà không cần thư viện ngoài; ONNX chỉ dùng để đối chiếu kết quả.
- Đánh giá: bộ đề cố định ~200 cặp đội hình, đánh **đối xứng** (cùng đội hình, khác brain; đổi bên), báo tỉ lệ thắng + khoảng tin cậy Wilson, Elo giữa các brain, thời gian mỗi quyết định (µs), độ dài trận.

## 8. Bot đối thủ (pha chuẩn bị)

Heuristic, không học máy: chọn đội hình mục tiêu theo tộc/hệ từ tướng đang có, đường cong lên cấp theo vòng, giữ lãi 50 vàng từ giữa ván, gộp trang bị cho tướng chủ lực, xếp tank hàng trước / ranged hàng sau. 3 mức khó là bộ tham số `BotProfile` (nhiễu khi chọn, lên cấp, giữ lãi, ưu tiên tộc/hệ, trang bị); riêng **Khó soi bàn đối thủ**: trước mỗi trận thử 5–6 phương án đội hình (lật trái/phải, đánh xa dồn góc, tank dàn hàng, đổi tướng yếu nhất) bằng mô phỏng với đội của 3 đối thủ mạnh nhất rồi chọn phương án thắng nhiều nhất. Mục tiêu đo bằng một ghế bot Thường giữa 7 bot mức D: Dễ ~75%, Thường 50%, Khó ~30% top-4.

## 9. Kiến trúc – giữ / thay

- **Giữ:** `IRandom`/`SeededRandom`, `Rating` (Elo), server (`Connection`, `RoomManager`, `ProfileStore`, `Telemetry`, kết nối lại, xem trận), `OnlineSession`, `Localization`, `Feel`/`Fx`, `AudioSettingsView`, khuôn `BalanceSim` + `RlServer`.
- **Thay mới:** `UnitDef`/`UnitInstance`, `PlayerState`, `ShopLogic`, `BattleSimulator`, `Abilities` (Zodiac), `Match` (4 người), `GameLoop`, `BotPlayer`, `SearchAgent`, `GhostPool`, `OpponentGenerator`, view chuẩn bị/giao tranh.
- **Đóng băng:** công cụ cân bằng B3/B5/B6/B7/B9 (LightGBM, autobalance, LLM, CMA-ES). `BalanceSim` chỉ còn chạy ván 8 bot và xuất thống kê.

## 10. Hiển thị

- Màn ngang, độ phân giải tham chiếu **960 × 540**, nhân nguyên ×2 lên 1920 × 1080 (Pixel Perfect Camera, lọc Point, không nén).
- Kích thước pixel: tướng/quái **48 × 48**, ô lục giác **48 × 56**, icon trang bị **32 × 32**, icon tộc/hệ **24 × 24**, hiệu ứng 16–32, nền 960 × 540.
- Animation tướng bằng code: nhún khi đứng, nghiêng + nảy khi đi, lao tới (đổi sang sprite đánh) khi đánh, nháy trắng + rung khi trúng đòn, mờ dần khi chết; tướng địch lật ngang.
- Màu viền khung tướng theo giá: 1 xám · 2 xanh lá · 3 xanh dương · 4 tím · 5 vàng (tô màu bằng code trên một khung xám).

## Nhật ký thay đổi số liệu
- 2026-10-25: bản đầu.
- 2026-10-26: chỉ số gốc theo hệ (giá 1) ở `TftCatalog.ClassBase` – Hộ Vệ 650 máu/50 công/0.60 tốc/45 giáp; Đấu Sĩ 750/55/0.65/30; Xạ Thủ 500/55/0.75/20, tầm 4; Pháp Sư 480/35/0.65/20, tầm 4; Sát Thủ 550/60/0.75/25; Trợ Thủ 520/35/0.65/25, tầm 3. Máu và công +15% mỗi bậc giá.
- 2026-10-26 (M4): với bộ số trên, trận 8v8 kéo trung bình ~30 giây, 52% trận vào hiệp phụ, hoà 10–12%. Giảm máu ×0.7 và tăng công ×1.35: Hộ Vệ 450/68, Đấu Sĩ 520/74, Xạ Thủ 350/74, Pháp Sư 340/47, Sát Thủ 380/81, Trợ Thủ 360/47 → trận trung bình ~20 giây, hoà 2–3%. Thêm luật hiệp phụ (sát thương +25%/giây sau 30 giây, hồi máu giảm nửa).
- 2026-10-26 (M5): vòng PvE và quái: 1-1 2 Chất Nhờn · 1-2 3 Chất Nhờn · 1-3 2 Sói + 1 Chất Nhờn · 2-6 (vòng 9) 3 Sói + 2 Chất Nhờn · 3-6 Golem + 3 Sói · 4-6 trở đi 2 Golem (5-6 trở đi 3) + 3 Sói. Thua PvE mất `sát thương vòng + số quái còn sống`. Đồ: vòng 1–3 chắc 1 thành phần; PvE sau 40% 1 thành phần, 30% 2, 30% 3–6 vàng (nhận cả khi thua). Giai đoạn hiển thị: 1-1…1-3, rồi mỗi giai đoạn 6 vòng (x-6 là PvE). Vòng 1: 5 vàng, không cộng EXP; tự đưa tướng hàng chờ lên sân nếu còn chỗ khi hết chuẩn bị. Hoà: cả hai mất `sát thương vòng + sao còn sống của bên kia`. Cùng bị loại một vòng: ai còn nhiều máu hơn (ít âm hơn) xếp trên.
- 2026-10-26 (M5, bot): thí nghiệm 4 ghế gốc vs 4 ghế biến thể (600 ván): lên cấp theo đường chuẩn (cấp 4 ở vòng 4 … cấp 9 ở vòng 22) là quá nhanh – sớm thêm 2 vòng thì top-4 còn 23.6%, trễ 3 vòng thì 59.6%; trễ 3–7 vòng như nhau. Normal trễ 3, Hard trễ 4. Bỏ giữ lãi, giảm ưu tiên tộc/hệ, lắp đồ ngẫu nhiên, không đổi tướng: mỗi thứ −3…−5% top-4 (Easy gom cả). 8 bot Normal: ván TB 26.6 vòng (23–34), hoà PvP 0.3%, giao tranh TB 13.7 giây. Mạnh nhất ở cuối ván: Hộ Vệ 4 (top-4 80%), Tử Linh 4 (76%), Sát Thủ 4 (71%); yếu: Thú Nhân 4 (39%), Đấu Sĩ 4 (42%) – chưa chỉnh số, chờ có UtilityBrain.
- 2026-10-26 (M7, L1): `UtilityBrain` thêm số hạng **ưu tiên hạ gục** = (công × tốc đánh + 20 × AP) ÷ máu hiệu dụng ((máu + khiên) × (100 + giáp)/100), chuẩn hoá theo địch cao nhất. Thí nghiệm (300 cặp, 3 bộ đề): các số hạng ban đầu (máu thấp, tuyến sau, giá trị, che chắn) chỉ cho 48–51% trước L0; không rời mục tiêu trong tầm +3%, dồn mục tiêu +2%, chạy lùi khi bị áp sát +1.5%, hạ gục 0 → 250: 51% → 58% (cao hơn nữa thì giảm). Giữ năng lượng chờ thời điểm tốt: 400 ms (1500 ms làm thua 1–2%). Kết quả chính thức (200 cặp, seed 1): L1 thắng L0 58.1% (54.7–61.5%), Elo +57; trận dài hơn ~2 giây (17.6 so với 15.6) vì tướng đi vòng tới mục tiêu ưu tiên.
- 2026-10-26 (M7, L2): quan sát 218 số (thêm máu/công/tốc đánh/giáp/AP tuyệt đối – bản 173 số thiếu thông tin để nhắm "ưu tiên hạ gục"), 20 hành động; "giữ" kéo dài tới khi đòn đánh hồi xong (≤ 200 ms). PPO từ số 0 (5M bước) kẹt ở 38.6% trước L0 vì học đi lượn lúc hồi đòn. Quy trình chốt: học bắt chước L1 + 2 vòng DAgger (3M mẫu, khớp thầy 85%) → 55% trước L0; PPO tinh chỉnh (lr 1e-4, entropy 0.003) → checkpoint 2.1M bước ngang L1 (51.6% trước L1, 54.7% trước L0 trên bộ đề kiểm lại). Chi tiết `Tools/Balance/reports/combat-l2.md`.
