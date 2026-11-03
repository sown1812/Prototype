# Chính sách quyền riêng tư — `Pixel Beast Tactics`

**Cập nhật lần cuối:** 03/11/2026
**Ứng dụng:** `Pixel Beast Tactics` (Android, gói `com.sonnn.pixelbeasttactics`)
**Liên hệ:** sown0888228563@gmail.com

> Mọi khẳng định trong tài liệu này đều dẫn được tới mã nguồn. Chú thích `file:dòng` đặt trong khối trích dẫn
> sau từng mục, và **không** xuất hiện trên trang công khai (`index.html`) — chúng chỉ để người bảo trì đối chiếu.

---

## 1. Tóm tắt ngắn

- Chơi **ngoại tuyến với máy**: ứng dụng **không thu thập gì và không gửi gì đi**. Mọi thứ nằm trên máy bạn.
- Chơi **trực tuyến**: gửi lên máy chủ **tên hiển thị bạn tự đặt** và **một mã ngẫu nhiên** do ứng dụng sinh ra để giữ điểm xếp hạng.
- **Không có quảng cáo.** **Không có SDK phân tích của bên thứ ba.** **Không có trò chuyện giữa người chơi.**
- Ứng dụng **không hỏi** vị trí, danh bạ, máy ảnh, micro, ảnh hay tệp của bạn.
- Chúng tôi **không bán và không chia sẻ** dữ liệu cho bên thứ ba.

---

## 2. Chúng tôi thu thập gì

### 2.1 Lưu trên máy bạn, không gửi đi

| Dữ liệu | Để làm gì |
|---|---|
| Âm lượng, ngôn ngữ (Việt/Anh), độ khó bot, mức AI, đồng hồ chuẩn bị, tốc độ phát lại, lớp phủ AI, avatar | Ghi nhớ tuỳ chọn của bạn giữa các lần mở game |
| Ván chơi ngoại tuyến đang dở | Cho phép bấm "Tiếp tục ván" |
| Tên hiển thị bạn nhập | Điền sẵn ô tên lần sau |
| Mã hồ sơ ngẫu nhiên (`Online.Profile`) | Sinh **một lần cho mỗi thiết bị**, dùng để máy chủ nhận ra bạn khi chơi trực tuyến |
| Mã kết nối lại (`Online.Token`) | Vào lại đúng trận nếu rớt mạng giữa chừng |

Tất cả nằm trong bộ nhớ riêng của ứng dụng trên thiết bị. **Gỡ ứng dụng là xoá hết.**

> `Assets/_Game/Scripts/Online/OnlineSession.cs:17-18` (tên khoá lưu trữ) ·
> `OnlineSession.cs:173-190` (mã hồ sơ là `Guid.NewGuid()` ngẫu nhiên, sinh một lần rồi lưu lại) ·
> `Assets/_Game/Scripts/View/OnlineMenuView.cs:12` (tên hiển thị)

**Mã hồ sơ là một chuỗi ngẫu nhiên, không phải mã thiết bị.** Nó không phải IMEI, không phải Android ID,
không phải mã quảng cáo, và không liên hệ được với bất kỳ ứng dụng nào khác.

### 2.2 Gửi lên máy chủ — chỉ khi bạn chơi trực tuyến

Khi và chỉ khi bạn chọn chơi trực tuyến, ứng dụng gửi:

| Dữ liệu | Để làm gì |
|---|---|
| Tên hiển thị bạn tự đặt | Hiện cho những người cùng trận thấy |
| Mã hồ sơ ngẫu nhiên | Để máy chủ cộng điểm xếp hạng vào đúng hồ sơ |
| Mã kết nối lại | Để vào lại trận đang dở |
| Nước đi trong ván (mua, bán, xếp quân, đổi tướng…) | Để chạy ván đấu |

> `Assets/_Game/Scripts/Net/TftProtocol.cs:15` (gói `hello` mang `name`, `token`, `profile`)

### 2.3 Máy chủ lưu gì

**Hồ sơ xếp hạng** — lưu thành tệp trên máy chủ:

| Trường | Nội dung |
|---|---|
| Mã công khai | **10 ký tự đầu của SHA-256** băm từ mã hồ sơ bạn gửi. Máy chủ **không lưu mã gốc.** |
| Tên hiển thị | Đúng tên bạn tự đặt |
| Điểm xếp hạng, số ván đã chơi, số lần hạng 1, số lần vào top 2, lần chơi gần nhất (giờ UTC) | Bảng xếp hạng và ghép cặp |

> `Server/GameServer/ProfileStore.cs:9-19` (các trường) · `ProfileStore.cs:11` (mã công khai là 10 ký tự đầu
> SHA-256) · `ProfileStore.cs:200-201` (lưu ở `profiles.json` và `history.json`)

**Nhật ký ván đấu (telemetry)** — mỗi ván xong ghi một dòng JSON, dùng để cân bằng game và cho phần
nghiên cứu AI của đồ án. Dòng này gồm: mã phòng, phòng riêng hay không, seed, số vòng, mức AI, số người thật,
thời điểm kết thúc, và với mỗi ghế: **số ghế**, có phải bot không, hạng, cấp, danh sách tướng và tộc/hệ cuối ván.

**Không có tên và không có mã hồ sơ trong nhật ký này** — chỉ có số ghế trong phòng.

> `Server/GameServer/Telemetry.cs:7-10` (ghi chú trong mã: "Không ghi tên hay khoá hồ sơ – chỉ id ghế trong phòng") ·
> `Server/GameServer/TftRoom.cs:554-563` và `TftRoom.cs:578-586` (đủ các trường, không có trường tên) ·
> `Server/GameServer/Program.cs:26` (bật sẵn; quản trị tắt bằng `--no-telemetry` hoặc `TELEMETRY=0`)

---

## 3. Chúng tôi KHÔNG thu thập gì

Ứng dụng không yêu cầu và không đọc: vị trí, danh bạ, lịch, máy ảnh, micro, ảnh, tệp, danh sách ứng dụng
đã cài, số điện thoại, email, mã quảng cáo hay mã thiết bị.

**Không có quảng cáo và không có SDK phân tích của bên thứ ba** (AdMob, Firebase, AppsFlyer, GameAnalytics,
Adjust, Facebook SDK… đều không có trong dự án).

> Đã rà `Packages/manifest.json` và toàn bộ `Assets/` — không có gói hay mã nào của các SDK trên.
> `Packages/manifest.json:43` có `com.unity.modules.unityanalytics`, nhưng đây là **mô-đun dựng sẵn của Unity
> luôn có trong mọi dự án**, và không dòng mã nào trong `Assets/` gọi `UnityEngine.Analytics`.
> ⚠️ Trước khi phát hành, hãy xác nhận lại trên bản dựng thật: xem Project Settings → Services và kiểm
> Unity Analytics/Unity Gaming Services đã **tắt**, rồi mới khai báo mục này trong Data Safety.

**Không có trò chuyện giữa người chơi.** Không có kênh chat nào trong giao thức hay máy chủ, nên không có
nội dung người dùng tạo ra để lưu hay kiểm duyệt.

> Đã rà toàn bộ `Server/GameServer/*.cs`: không có `chat`, `ChatMessage` hay lệnh tương đương.

---

## 4. Chia sẻ dữ liệu

Chúng tôi **không bán, không cho thuê, không chia sẻ** dữ liệu của bạn cho bên thứ ba. Dữ liệu chỉ nằm trên
máy chủ do nhóm phát triển vận hành, phục vụ đúng việc chạy game và nghiên cứu AI của đồ án.

Dữ liệu được truyền qua kết nối mã hoá (WebSocket trên TLS, `wss://`) khi máy chủ công khai được triển khai.

> ⚠️ Tại thời điểm cập nhật này, **máy chủ trực tuyến chưa được triển khai công khai.** Bản phát hành thử kín
> là **chơi ngoại tuyến với bot**, nên trên thực tế chưa có dữ liệu nào rời khỏi thiết bị.
> Mục này mô tả hành vi khi tính năng trực tuyến được bật.

---

## 5. Lưu trong bao lâu

- **Trên máy bạn:** đến khi bạn xoá dữ liệu ứng dụng hoặc gỡ ứng dụng.
- **Trên máy chủ:** `<CẦN QUYẾT — xem mục 8>`

---

## 6. Quyền của bạn

- **Xoá dữ liệu trên máy:** gỡ ứng dụng, hoặc vào Cài đặt Android → Ứng dụng → `Pixel Beast Tactics` → Xoá dữ liệu.
  Thao tác này xoá luôn mã hồ sơ, nên lần sau chơi trực tuyến bạn sẽ được cấp hồ sơ mới và điểm xếp hạng cũ
  không còn gắn với bạn.
- **Xoá dữ liệu trên máy chủ:** gửi email tới **sown0888228563@gmail.com**. Vì chúng tôi không lưu email hay
  bất kỳ thông tin liên hệ nào của bạn, hãy kèm **tên hiển thị** bạn đã dùng để chúng tôi tìm đúng hồ sơ.
  `<CẦN QUYẾT — xem mục 8>`

---

## 7. Trẻ em

Ứng dụng dành cho người từ **13 tuổi trở lên** và **không nhắm tới trẻ em**. Chúng tôi không cố ý thu thập
dữ liệu của trẻ dưới 13 tuổi. Nếu bạn cho rằng con bạn đã gửi dữ liệu cho chúng tôi, hãy gửi email để
chúng tôi xoá.

---

## 8. Những điểm còn phải quyết trước khi phát hành

Các mục dưới đây **mã nguồn không trả lời được**, người vận hành phải quyết rồi điền vào tài liệu này.
Không được đoán.

1. **Thời gian lưu trên máy chủ.** `ProfileStore` ghi đè `profiles.json`/`history.json` và không có cơ chế
   xoá theo thời gian; `TelemetryWriter` ghi tệp theo ngày (`tft-games-YYYYMMDD.jsonl`) và không tự xoá.
   Nghĩa là **mặc định dữ liệu giữ vô thời hạn**. Cần chốt một con số (ví dụ 12 tháng) và thực thi nó,
   hoặc nói thẳng trong chính sách là giữ vô thời hạn.
2. **Quy trình xử lý yêu cầu xoá.** Hiện chưa có chức năng nào trong mã để xoá một hồ sơ. Cần một quy trình
   thủ công (ai nhận email, xoá thế nào, trong bao lâu) hoặc bổ sung chức năng.
3. **Máy chủ đặt ở đâu** (quốc gia/nhà cung cấp) — cần cho mục chuyển dữ liệu xuyên biên giới nếu có.
~~4. Tên game và tên gói cuối cùng.~~ **Đã chốt 2026-11-03:** `Pixel Beast Tactics` / `com.sonnn.pixelbeasttactics`.
