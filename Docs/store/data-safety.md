# Khai báo An toàn dữ liệu (Data Safety) + Phân loại nội dung (IARC)

Bảng để điền thẳng vào Google Play Console. Mọi câu trả lời đều có căn cứ `file:dòng`.
Nguồn dữ liệu: `Store/privacy/privacy-vi.md` (đã rà mã nguồn, không khảo sát lại ở đây).

---

## 0. QUYẾT ĐỊNH QUAN TRỌNG NHẤT — khai cho bản nào?

Play yêu cầu khai báo đúng **những gì bản dựng bạn nộp thực sự làm**, không phải những gì mã nguồn có thể làm.

| Nếu bản thử kín nộp lên là… | Thì khai |
|---|---|
| **Chỉ chơi ngoại tuyến với bot** (tính năng trực tuyến bị ẩn/tắt, chưa có máy chủ `wss://`) | **“Không thu thập dữ liệu nào”** — Cột A bên dưới |
| **Có bật chơi trực tuyến** (đã deploy máy chủ) | Cột B bên dưới |

**Hiện trạng:** `ROADMAP_TFT.md` ghi mục “Deploy server có `wss://`” vẫn là `[ ]`, và mục trực tuyến đang
*“tạm dừng – sau offline”*. Nên **nhiều khả năng bản thử kín 09/12 phải khai theo Cột A.**

⚠️ Khai sai hướng nào cũng rủi ro: khai Cột B khi app không hề gửi gì → thừa, làm người dùng e ngại không
cần thiết. Khai Cột A rồi sau đó bật trực tuyến mà **quên cập nhật** → vi phạm chính sách Play, có thể bị gỡ.
**Chốt việc này trước khi điền bất cứ dòng nào.**

---

## 1. Cột A — bản ngoại tuyến (nhiều khả năng dùng cho bản thử kín)

| Câu hỏi của Play Console | Trả lời | Căn cứ |
|---|---|---|
| Ứng dụng của bạn có thu thập hoặc chia sẻ bất kỳ loại dữ liệu người dùng bắt buộc nào không? | **Không** | Chế độ ngoại tuyến không mở kết nối mạng nào; mọi tuỳ chọn nằm trong `PlayerPrefs` trên máy — `OnlineSession.cs:17-18`, `OnlineMenuView.cs:12` |
| Dữ liệu có được mã hoá khi truyền không? | *(không hỏi khi đã trả lời “Không”)* | — |
| Bạn có cung cấp cách để người dùng yêu cầu xoá dữ liệu không? | *(không hỏi)* | — |

Dữ liệu lưu trong `PlayerPrefs` **không phải** “thu thập” theo định nghĩa của Play: nó không rời khỏi thiết bị.
Play định nghĩa “collected” là *dữ liệu được truyền ra khỏi thiết bị*.

---

## 2. Cột B — khi đã bật chơi trực tuyến

### 2.1 Thông tin cá nhân (Personal info)

| Loại dữ liệu | Có thu? | Bắt buộc hay tuỳ chọn | Mục đích | Có chia sẻ? | Căn cứ |
|---|---|---|---|---|---|
| Tên (Name) | **Có** — tên hiển thị người chơi tự đặt | Bắt buộc để chơi trực tuyến | Chức năng ứng dụng (hiện cho người cùng trận) | Không | `TftProtocol.cs:15`; `ProfileStore.cs:13` |
| Địa chỉ email | Không | — | — | — | Không có trường email ở bất kỳ đâu |
| Số điện thoại | Không | — | — | — | — |
| Địa chỉ nhà | Không | — | — | — | — |
| Mã nhận dạng người dùng (User IDs) | **Có** — mã hồ sơ ngẫu nhiên; máy chủ lưu **10 ký tự đầu SHA-256** của mã đó | Bắt buộc để chơi trực tuyến | Chức năng ứng dụng (giữ điểm xếp hạng) | Không | `OnlineSession.cs:173-190` (ngẫu nhiên `Guid.NewGuid()`); `ProfileStore.cs:11` (chỉ lưu bản băm) |
| Chủng tộc/sắc tộc, quan điểm chính trị, tôn giáo, xu hướng tính dục | Không | — | — | — | — |
| Thông tin cá nhân khác | Không | — | — | — | — |

### 2.2 Các nhóm còn lại

| Nhóm Play hỏi | Có thu? | Căn cứ |
|---|---|---|
| Thông tin tài chính (tất cả mục) | **Không** | Không có mua hàng trong ứng dụng, không có gói thanh toán nào trong `Packages/manifest.json` |
| Thông tin sức khoẻ và thể chất | **Không** | — |
| Tin nhắn (email, SMS, tin nhắn trong ứng dụng) | **Không** | **Không có kênh chat nào** — đã rà toàn bộ `Server/GameServer/*.cs` |
| Ảnh và video | **Không** | Không xin quyền ảnh |
| Tệp âm thanh / giọng nói | **Không** | Không xin quyền micro |
| Tệp và tài liệu | **Không** | Không xin quyền bộ nhớ ngoài |
| Lịch | **Không** | — |
| Danh bạ | **Không** | — |
| Vị trí (chính xác và gần đúng) | **Không** | Không xin quyền vị trí |
| **Hoạt động trong ứng dụng** → Hành động trong ứng dụng | **Có** | Nhật ký ván đấu: hạng, cấp, tướng, tộc/hệ cuối ván theo **số ghế** — `TftRoom.cs:554-563`, `TftRoom.cs:578-586`; ghi bởi `Telemetry.cs` |
| Hoạt động trong ứng dụng → Nội dung do người dùng tạo | **Không** | Không có chat, không có nội dung tự do nào ngoài tên hiển thị (đã khai ở mục Tên) |
| Hoạt động trong ứng dụng → Lịch sử tìm kiếm | **Không** | — |
| Hoạt động duyệt web | **Không** | — |
| **Thông tin và hiệu suất ứng dụng** → Nhật ký sự cố | **Không khai** | Dự án không tích hợp SDK báo lỗi nào. Dữ liệu sự cố do chính Google Play tự thu nằm ngoài phạm vi khai báo của nhà phát triển. ⚠️ Nếu bật Unity Cloud Diagnostics khi dựng bản phát hành thì **phải đổi thành Có** |
| Thông tin và hiệu suất ứng dụng → Chẩn đoán / Hiệu suất khác | **Không** | — |
| **Mã nhận dạng thiết bị hoặc mã khác** | **Không** | Mã hồ sơ là chuỗi ngẫu nhiên do ứng dụng sinh, **không phải** mã quảng cáo / Android ID / IMEI / MAC. Vì vậy khai ở mục *User IDs* (2.1), không khai ở mục này — `OnlineSession.cs:173-190` |

### 2.3 Câu hỏi chung (chỉ khi dùng Cột B)

| Câu hỏi | Trả lời | Căn cứ |
|---|---|---|
| Dữ liệu có được mã hoá khi truyền không? | **Có** — WebSocket trên TLS (`wss://`) | `Server/deploy/Caddyfile` (TLS ngược dòng). ⚠️ Chỉ đúng khi máy chủ công khai đã deploy đúng `wss://`; nếu chạy `ws://` thì **phải khai Không** |
| Người dùng có thể yêu cầu xoá dữ liệu không? | **Có — qua email** | ⚠️ Hiện **chưa có chức năng xoá hồ sơ trong mã**. Phải có quy trình thủ công trước khi khai “Có”. Xem mục 4 |
| Dữ liệu có được chia sẻ với bên thứ ba không? | **Không** | Không có SDK quảng cáo/phân tích nào trong `Packages/manifest.json` và `Assets/` |
| Có thu thập dữ liệu cho mục đích quảng cáo không? | **Không** | Không có mạng quảng cáo nào |

---

## 3. Phân loại nội dung IARC

Bảng câu hỏi IARC trong Play Console. Trả lời cho game này:

| Câu hỏi IARC | Trả lời | Lý do |
|---|---|---|
| Thể loại ứng dụng | **Trò chơi** | Auto-battler đấu trí theo lượt |
| Có bạo lực không? | **Có — bạo lực hoạt hoạ/giả tưởng, mức nhẹ** | Tướng fantasy đánh nhau bằng hiệu ứng pixel; thanh máu giảm, quân biến mất. Không có mô tả thương tích |
| Có máu không? | **Không** | Không có hiệu ứng máu; sát thương hiện bằng **số bay** và thanh máu |
| Bạo lực với người thật / nhân vật thực tế? | **Không** | Nhân vật là sinh vật fantasy pixel art |
| Nội dung tình dục / khoả thân? | **Không** | — |
| Ngôn từ tục tĩu? | **Không** | Toàn bộ chuỗi đi qua `Localization`, nội dung do nhóm viết |
| Ma tuý, rượu, thuốc lá? | **Không** | — |
| **Cờ bạc bằng tiền thật?** | **Không** | Không có mua hàng, không có tiền thật. “Vàng” và “đổi tướng” là tài nguyên trong ván, không mua được bằng tiền |
| Có mô phỏng cờ bạc (không tiền thật)? | **Không** | Cửa hàng ngẫu nhiên theo tỉ lệ là cơ chế auto-battler, không mô phỏng sòng bạc, không có máy quay/xèng |
| **Người dùng có tương tác/trao đổi với nhau không?** | **Không** | **Không có kênh chat** — đã rà `Server/GameServer/*.cs`. Người chơi chỉ thấy tên hiển thị và đội hình của nhau |
| Có chia sẻ vị trí của người dùng không? | **Không** | — |
| Có chia sẻ thông tin cá nhân với bên thứ ba không? | **Không** | — |
| Có mua hàng trong ứng dụng không? | **Không** | — |

**Mức phân loại dự kiến:** PEGI 7 / ESRB Everyone 10+ / IARC tương đương — do có bạo lực hoạt hoạ mức nhẹ,
không máu, không cờ bạc, không tương tác người dùng.

⚠️ Lưu ý về độ tuổi: chính sách quyền riêng tư ghi **13+**, nhưng IARC nhiều khả năng xếp mức thấp hơn
(7+ hoặc 10+). Hai cái này **không mâu thuẫn** — IARC là mức phù hợp nội dung, còn 13+ là đối tượng nhắm tới
do có tính năng trực tuyến. Nhưng khi điền mục **Target audience and content**, phải chọn nhóm tuổi **13+**
cho nhất quán với chính sách, nếu không Play sẽ bắt làm bộ câu hỏi Families Policy.

---

## 4. Việc phải xong trước khi khai

| # | Việc | Vì sao chặn |
|---|---|---|
| 1 | **Chốt bản thử kín là offline hay có online** | Quyết định dùng Cột A hay Cột B. Không chốt thì không điền được dòng nào |
| 2 | **Quy trình xử lý yêu cầu xoá dữ liệu** | Không khai “Có” được khi chưa có cách thực hiện. Cần: ai nhận email, xoá thế nào trong `profiles.json`, cam kết trong bao lâu |
| 3 | **Chốt thời gian lưu dữ liệu** | Mã nguồn hiện **giữ vô thời hạn** (`ProfileStore` không xoá theo thời gian, `TelemetryWriter` không dọn tệp cũ) |
| 4 | **Xác nhận Unity Analytics đã tắt trên bản dựng thật** | Project Settings → Services. Quyết định dòng “Nhật ký sự cố / Chẩn đoán” |
| 5 | **Tên game + tên gói chính thức** | Dùng xuyên suốt mọi tài sản cửa hàng |

---

## 5. Thứ tự bấm trong Play Console → bản thử kín

Đánh dấu tài sản cần có từ A1 (chính sách) và A3 (trang cửa hàng).

| # | Bước | Cần sẵn |
|---|---|---|
| 1 | Tạo tài khoản nhà phát triển (phí một lần 25 USD), xác minh danh tính | — |
| 2 | **Create app** — tên, ngôn ngữ mặc định (Tiếng Việt), loại **Game**, **Free** | Tên game đã chốt |
| 3 | **App access** — chọn “All functionality is available without special access” (game không có đăng nhập) | — |
| 4 | **Ads** — chọn **No ads** | — |
| 5 | **Content ratings** — làm bộ câu hỏi IARC | Mục 3 ở trên |
| 6 | **Target audience and content** — chọn **13+**, xác nhận không nhắm trẻ em | — |
| 7 | **Data safety** — điền bảng | Mục 1 hoặc 2 ở trên + quyết định ở mục 4 |
| 8 | **Privacy policy** — dán URL | **A1**: `https://sown1812.github.io/Prototype/Store/privacy/` (phải thay hết chỗ trống trước) |
| 9 | **Government apps / Financial features / Health** — chọn Không cho cả ba | — |
| 10 | **Store listing** — tên, mô tả ngắn, mô tả dài, icon 512×512, ảnh bìa 1024×500, ≥ 4 ảnh chụp màn hình | **A3** (`listing-vi.md`, `listing-en.md`) + ảnh từ `.utmp/tft-screens/` |
| 11 | **App signing** — bật Play App Signing, tạo và **sao lưu keystore** | Keystore (mất là không cập nhật app được nữa) |
| 12 | **Testing → Closed testing** — tạo kênh, tạo danh sách người thử, tải AAB lên | Bản dựng AAB (IL2CPP, ARM64) |
| 13 | Mời **≥ 12 người thử**, giữ kênh chạy **liên tục 14 ngày** | Hạn chót: bắt đầu **trước 09/12/2026** |
| 14 | **Production → xin phát hành chính thức**, xử lý phản hồi duyệt | Khoảng 23/12/2026 |

**Mốc then chốt:** bước 13 cần đủ 14 ngày liên tục trước khi xin phát hành. Đếm ngược từ 23/12 thì kênh thử
kín phải chạy **chậm nhất 09/12**, đúng như `ROADMAP_TFT.md` ghi. Các bước 1–12 phải xong trước ngày đó.
