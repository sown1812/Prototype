# Điểm khác biệt so với Super Auto Pets – định hướng thị trường

*Cập nhật 2026-10-12. Số liệu thị trường lấy từ nguồn công khai (cuối file); số liệu riêng cho thể loại auto-battler rất ít, cần Sensor Tower/AppMagic nếu muốn con số chắc chắn.*

## 1. Bối cảnh

**Super Auto Pets (SAP) mạnh ở đâu**
- Dễ vào, chiều sâu chiến thuật cao; phong cách dễ thương; PvP bất đồng bộ (đánh với "bóng" của người chơi khác) nên không cần chờ ghép trận.
- Steam ~90% đánh giá tích cực (36k+ review); bản mobile >1 triệu lượt tải.
- Kiếm tiền: miễn phí + bán **gói thú (pack) trả phí**, vật phẩm trang trí, pack tuần miễn phí luân phiên.

**SAP bị chê ở đâu** (tổng hợp review người chơi)
1. **Quá may rủi** – kết quả phụ thuộc shop ra gì, cảm giác "thua vì RNG".
2. **Lặp lại nhanh chán**, thiếu tiến trình dài hạn.
3. **Gói thú trả phí** bị xem là pay-to-win / khóa nội dung.
4. Đối thủ chỉ là "bóng" – thiếu tương tác xã hội thật.

**Thị trường mục tiêu (Việt Nam / Đông Nam Á)**
- VN 2025: ~825 triệu USD, ~54 triệu game thủ, nhưng **chỉ 7–10% người chơi có nạp** → phải sống bằng lượng người chơi lớn + quảng cáo/cosmetic, không dựa vào bán nội dung.
- 70% người chơi 18–34 tuổi; thích **free-to-play**, ngại trả tiền; nội dung **hoài niệm / bản địa** đang ăn khách.
- ĐNÁ: doanh thu tập trung ở game **cạnh tranh + xã hội** (MOBA, Battle Royale, chiến thuật). Tải nhiều nhất là casual (arcade, mô phỏng).
- Toàn cầu: roguelike tăng ~26% năm 2025 – vòng lặp "1 ván ngắn, chơi lại" đang lên.
- Đối thủ cùng dòng: Backpack Battles, The Bazaar, Turnbound – đều là PvP bất đồng bộ, đều trên PC; **mobile-first cho ĐNÁ còn trống**.

## 2. Đề xuất điểm khác biệt (xếp theo độ phù hợp)

| # | Điểm khác biệt | Giải quyết | Phù hợp thị trường | Chi phí |
|---|---|---|---|---|
| 1 | **Phòng 4 người real-time, cửa hàng chung** – mua quân là đối thủ mất quân đó; vật phẩm "phá đám" (đóng băng shop đối thủ, tăng giá reroll của họ) | Thiếu tương tác thật | Rất cao – ĐNÁ chuộng cạnh tranh + chơi cùng bạn | Cao (cần server; Logic đã là C# thuần nên chạy được trên server) |
| 2 | **Chủ đề 12 con giáp / văn hóa Việt** thay vì thú chung chung; sự kiện Tết, Trung thu | Nhận diện thương hiệu, hoài niệm | Cao ở VN, mở rộng được sang thị trường Á Đông (TQ, ĐL, HK) | Thấp – chỉ đổi art/tên, cần quyết **sớm** trước khi gen thêm art |
| 3 | **Thử thách ngày cùng seed** + bảng xếp hạng: mọi người cùng shop, cùng đối thủ | "Thua vì RNG" – công bằng tuyệt đối | Cao – dễ khoe, dễ thi đấu | Thấp – combat đã tất định theo seed |
| 4 | **Chế độ Blitz 5–7 phút** (6 vòng, 20 giây/lượt) bên cạnh chế độ đầy đủ | Ván SAP 15–25 phút, dài với mobile | Cao – phiên chơi ngắn khi đi xe, giờ nghỉ | Thấp – chỉ đổi GameRules |
| 5 | **Chia sẻ replay trận** (link/clip) lên Zalo, Facebook, TikTok | Lan truyền tự nhiên | Cao – kênh marketing rẻ nhất ở VN | Trung bình – replay dựa trên seed + danh sách event (đã có) |
| 6 | **Toàn bộ quân miễn phí**; chỉ bán skin, khung, hiệu ứng, battle pass; quảng cáo thưởng ở chế độ casual | Tránh tiếng pay-to-win của SAP | Rất cao – 90% người chơi VN không nạp | Thấp |
| 7 | **Biến luật tuần (mutator)**: "tuần đồ ăn x2", "chỉ thú tier lẻ", "máu khởi đầu 5"… | Lặp lại nhanh chán | Trung bình–cao | Thấp – thêm cờ trong GameRules |
| 8 | **Co-op 2v2** – mỗi người 3 ô, chung một đội | Gần như chưa game nào làm | Trung bình – hợp chơi đôi | Trung bình |
| 9 | **Giảm cảm giác RNG trong ván**: xem trước 1 quân của lượt reroll sau, hoặc "khóa" 1 ô miễn phí mỗi vòng | RNG | Trung bình | Thấp |

## 3. Khuyến nghị

**Làm ngay trong prototype offline (rẻ, kiểm chứng được):**
1. Chốt **chủ đề 12 con giáp / văn hóa Việt** (#2) trước khi đặt thêm art – càng muộn càng tốn.
2. **Thử thách ngày cùng seed** (#3) + **chế độ Blitz** (#4): dùng lại Logic hiện có, cho người chơi thử ngay.
3. Mô hình kiếm tiền "**mọi quân đều miễn phí**" (#6) làm nguyên tắc thiết kế từ đầu.

**Điểm bán hàng chính khi lên online:** phòng 4 người **cửa hàng chung + phá đám** (#1) – đúng USP đã ghi trong ROADMAP, và là thứ SAP / Backpack Battles / The Bazaar đều không có.

**Đo gì khi playtest:** thời lượng 1 ván, tỉ lệ chơi lại ván 2, tỉ lệ người chơi nói "thua vì xui", tỉ lệ bấm chia sẻ replay.

## Nguồn
- Tổng hợp đánh giá SAP: [vaporlens.app](https://vaporlens.app/app/1714040/super_auto_pets), [Steam discussion](https://steamcommunity.com/app/1714040/discussions/0/3198115500359597514)
- Mô hình kiếm tiền SAP: [App Store](https://apps.apple.com/app/id1597449908), [Rubicon review](https://www.rubiconline.com/?p=71188), [Steam discussion về pack trả phí](https://steamcommunity.com/app/1714040/discussions/0/2958293022025588185)
- Thị trường VN: [PocketGamer.biz – VN đạt 825 triệu USD năm 2025](https://www.pocketgamer.biz/vietnams-mobile-games-market-reached-825m-in-revenue-in-2025), [MAF – Mobile games in Vietnam](https://maf.ad/en/blog/mobile-games-in-vietnam/), [FoxData – làn sóng hoài niệm ở VN](https://foxdata.com/en/blogs/a-nostalgic-wave-in-vietnams-gaming-market-new-approaches-to-mobile-game-localization)
- ĐNÁ: [Sensor Tower – SEA mobile game market 2025](https://gamedevreports.substack.com/p/sensor-tower-southeast-asia-mobile?open=false)
- Xu hướng thể loại: [GameDev Reports – recap 12/2025](https://gamedevreports.substack.com/p/weekly-gaming-reports-recap-december-32f)
- Đối thủ: [Backpack Battles](https://www.co-op.gg/dos/game/backpack-battles), [The Bazaar](https://nodal.gg/game/the-bazaar-1617400), [Similar games to SAP](https://www.wasdland.com/game/super-auto-pets-1714040/similar-games/)
