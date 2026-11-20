# Task cho Antigravity — làn STORE / BÁO CÁO

> Dán nguyên file này (hoặc mở nó trong Antigravity rồi nói "làm theo file này") là chạy được.
> Soạn 2026-11-01. Claude đang làm song song mục **C9.6** trong `Assets/_Game/Scripts/View/` — **tuyệt đối không mở thư mục đó.**

## 0. Bối cảnh dự án (đọc trước khi làm)

Đồ án tốt nghiệp: game auto-battler kiểu Teamfight Tactics, 2D pixel art, Unity 6, chạy **Android (Google Play) + web**, màn hình **ngang**, 8 người chơi (thiếu thì bot lấp), song ngữ **Việt/English**. Trọng tâm học thuật là **AI điều khiển tướng trong giao tranh, 3 mức L0/L1/L2**.

Đọc để lấy dữ kiện, **không chép số liệu luật ra chỗ khác**:
- `GAME_DESIGN_TFT.md` — luật, kinh tế, tộc/hệ, 3 mức AI.
- `ROADMAP_TFT.md` — mục "STORE" và mục nghiệm thu cuối (các checkbox còn `[ ]` chính là việc dưới đây).
- `HANDOFF.md` — mục 2026-11-01 về L1 Behavior Tree, để biết L1/L2 thật sự khác nhau ở đâu.
- `Tools/Balance/reports/combat-eval-rule-utility.md`, `Tools/Balance/reports/combat-l2.md` — số đo AI đã có.

**Mốc thời gian cứng:** kênh thử kín trước **09/12/2026** (giữ liên tục 14 ngày, ≥ 12 người thử) → xin phát hành chính thức khoảng **23/12/2026**. Mọi việc dưới đây là đường tới mốc đó.

## 1. Khoá làn — quy tắc bắt buộc

**CHỈ được tạo/sửa file trong:**
- `Store/`
- `Docs/store/`
- `Docs/survey/`
- `Docs/report/`
- `ANTIGRAVITY_LOG.md` (ở gốc repo, tự tạo)

**KHÔNG được chạm, kể cả sửa một dòng:**
- `Assets/` (Claude đang làm ở đây), `Server/`, `Tools/`, `ProjectSettings/`, `Packages/`
- `ROADMAP_TFT.md`, `HANDOFF.md`, `CODEX_TASKS_TFT.md`, `AGENTS.md`, `CLAUDE.md`, `GAME_DESIGN_TFT.md`
- Không `git commit`, không `git add`, không đổi branch (đang ở `tft`). Chỉ để file trong working tree, Claude sẽ commit.

Cần thay đổi gì ngoài làn → **ghi đề xuất vào `ANTIGRAVITY_LOG.md`**, đừng tự sửa.

**Không bịa.** Mọi câu nói về dữ liệu người dùng, quyền, hoặc số đo AI phải dẫn được tới file + dòng trong repo. Chỗ nào không tra được thì ghi vào mục "Cần người quyết" ở cuối `ANTIGRAVITY_LOG.md`, đừng điền phỏng đoán nghe hợp lý.

## 2. Hai thứ chưa chốt (xử lý thế nào)

1. **Tên game chưa có.** `ProjectSettings/ProjectSettings.asset` vẫn `productName: Prototype`, `applicationIdentifier` để trống. Trong mọi văn bản dùng placeholder nguyên văn `<TÊN GAME>` và `com.sonnn.<tên game>` để sau này thay một lượt. Ở đầu `ANTIGRAVITY_LOG.md` đề xuất **5 tên** (gõ được không dấu, chưa trùng trên Play, hợp chủ đề fantasy + pixel), mỗi tên 1 dòng lý do.
2. **Server chưa deploy** (`wss://` còn là checkbox trống). Nên phần online trong văn bản viết theo đúng trạng thái: tính năng online **đã có code nhưng chưa phát hành**, bản thử kín là **chơi offline với bot**. Đừng mô tả online như đang hoạt động.

---

## A1 — Trang chính sách quyền riêng tư (bắt buộc để lên Play)

Google Play đòi một URL chính sách quyền riêng tư công khai. Dựng trang tĩnh để đẩy lên GitHub Pages.

**Làm:**
- `Store/privacy/index.html` — một trang tự chứa, có nút đổi VI/EN (hoặc hai cột), đọc được trên điện thoại, không gọi CDN/script ngoài, không font ngoài.
- `Store/privacy/privacy-vi.md` và `privacy-en.md` — bản chữ để sau này sửa nội dung.
- `Store/privacy/README.md` — 5 bước bật GitHub Pages cho thư mục này + URL sẽ ra.

**Bảng kê dữ liệu phải dựng từ code thật**, đọc 3 file sau rồi liệt kê đúng những gì chúng lưu:
- `Server/GameServer/ProfileStore.cs` — hồ sơ người chơi. Chú ý: `Id` công khai = **10 ký tự đầu SHA-256 của khoá bí mật client gửi** (không phải email, không phải ID thiết bị); ngoài ra có tên hiển thị, điểm rating, số ván, số lần hạng 1 / top 2, thời điểm chơi cuối (UTC).
- `Server/GameServer/Telemetry.cs` — ghi mỗi ván xong thành 1 dòng JSON. Comment trong file ghi rõ **không ghi tên hay khoá hồ sơ, chỉ id ghế trong phòng**. Nói đúng điều đó.
- `Assets/_Game/Scripts/Net/Balance.cs` — **chỉ đọc file này, không sửa.** Xem nó gửi gì lên.

Mỗi dòng trong bảng: *thu gì · để làm gì · lưu ở đâu · giữ bao lâu · có chia sẻ cho ai không*. Mục "giữ bao lâu" nếu code không nói thì đưa vào "Cần người quyết", đừng tự đặt "30 ngày".

**Phải trả lời rõ trong trang:** có quảng cáo hay SDK phân tích của bên thứ ba không (tự kiểm: tìm trong `Packages/manifest.json` và `Assets/` xem có AdMob / Firebase / Unity Analytics / AppsFlyer không — *tìm để đọc, không sửa*); đối tượng **13+**, không nhắm trẻ em; cách liên hệ (email `sown0888228563@gmail.com`); cách xin xoá dữ liệu.

**Xong là khi:** mở `index.html` bằng trình duyệt thấy đủ hai ngôn ngữ, mọi khẳng định về dữ liệu đều có chú thích `file:dòng` trong `privacy-vi.md`, và không mục nào bỏ trống.

## A2 — Khai báo An toàn dữ liệu + phân loại nội dung IARC

**Làm:** `Docs/store/data-safety.md` — không viết văn, làm **bảng để điền thẳng vào Play Console**:

| Câu hỏi của Play Console | Trả lời | Căn cứ (file:dòng) |
|---|---|---|

Phủ đủ các nhóm Play hỏi: danh tính, danh bạ, vị trí, ảnh/tệp, thông tin ứng dụng và hiệu năng, định danh thiết bị; mỗi nhóm: có thu không → bắt buộc hay tuỳ chọn → thu để làm gì → có chia sẻ không → có mã hoá khi truyền không → có cho xin xoá không. Dữ liệu lấy từ A1, đừng khảo sát lại.

Thêm mục **IARC**: trả lời bộ câu hỏi phân loại cho game này (có bạo lực hoạt hoạ giữa tướng fantasy, **không** máu me thật, **không** cờ bạc tiền thật, **không** chat tự do giữa người chơi — tự kiểm điểm cuối này trong `Server/GameServer/` xem có kênh chat không, *chỉ đọc*), và kết luận mức phân loại dự kiến + lý do.

Cuối file: **checklist thứ tự bấm trong Play Console**, từ tạo app tới nộp kênh thử kín, đánh dấu việc nào cần tài sản từ A1/A3.

## A3 — Trang cửa hàng (VI + EN)

**Làm:** `Docs/store/listing-vi.md` và `Docs/store/listing-en.md`, mỗi file gồm:
- **Tên app** (≤ 30 ký tự) và **mô tả ngắn** (≤ 80 ký tự) — đếm ký tự thật, ghi số đếm trong ngoặc.
- **Mô tả dài** (≤ 4000 ký tự): mở bằng vòng lặp chơi (mua tướng → xếp đội → tự đánh), nêu 8 người chơi, tộc/hệ, trang bị, **và nêu điểm riêng của game này là chọn được mức AI điều khiển tướng** (lấy đúng cách gọi trong `GAME_DESIGN_TFT.md`: L0 luật cố định, L1 chấm điểm theo vai trò, L2 học tăng cường). Không hứa tính năng chưa có (xem mục 2.2).
- **Danh sách ảnh chụp màn hình** — ít nhất 6, mỗi dòng ghi: *màn nào · trạng thái cụ thể · kích thước · chú thích đè lên ảnh (VI/EN)*. Lấy đúng danh sách trạng thái mà `CODEX_TASKS_TFT.md` mục **C9.6** đã định (menu, prep đầu ván, prep giữa ván, đang kéo tướng, giao tranh, băng-rôn kết quả, màn kết quả) — Claude đang render chính các ảnh đó vào `.utmp/tft-screens/`, nên **gọi đúng tên trạng thái để ghép được**. *Chỉ đọc `CODEX_TASKS_TFT.md`.*
- **Brief ảnh bìa 1024×500** và **icon 512×512**: bố cục, cái gì ở đâu, chữ nào đọc được ở cỡ nhỏ. Icon sẽ xuất vào `Store/app_icon.png` — **chỉ viết brief, đừng tạo ảnh.**

## A4 — Phiếu khảo sát chơi thử: L1 so với L2

Mục trong `ROADMAP_TFT.md`: *"Chơi thử với người thật: phiếu khảo sát (Google Form) so cảm nhận AI L1 và L2, độ khó, độ vui"*. Đây là **số liệu cho báo cáo**, nên thiết kế phải chịu được câu hỏi của hội đồng.

**Làm:** `Docs/survey/ai-survey.md` gồm 4 phần:
1. **Giao thức chơi thử** — mỗi người chơi mấy ván, thứ tự L1/L2 **đổi xen kẽ giữa người** (chống thiên lệch do thứ tự), người thử **không được biết** ván nào là AI nào (mù đơn), ghi lại gì cho mỗi ván.
2. **Bộ câu hỏi**, song ngữ VI/EN, đánh số, mỗi câu ghi rõ dạng (Likert 1–5 / chọn một / chữ tự do) và **câu đó dùng để trả lời giả thuyết nào**. Phải đo tách bạch: *độ khó cảm nhận*, *độ vui*, *cảm giác tướng "đánh thông minh"* (ví dụ: có lùi khi yếu? có nhắm đúng mục tiêu?) — vì L1 có nhánh kiting mà L0 không có, xem `HANDOFF.md` 2026-11-01.
3. **Kế hoạch phân tích** — với mỗi câu, viết sẵn sẽ tính gì (trung bình ± độ lệch, bao nhiêu người thích L2 hơn L1), cần tối thiểu bao nhiêu người thử để nói được điều gì, và **nói trước** giới hạn của cỡ mẫu nhỏ.
4. **Bản để bấm vào Google Form** — danh sách câu theo đúng thứ tự, kiểu câu, các lựa chọn, câu nào bắt buộc; dán tuần tự là tạo xong form.

## A5 — Sườn báo cáo đồ án

**Làm:** `Docs/report/outline.md` — sườn chương/mục của báo cáo, mỗi mục kèm **1 dòng ghi tài liệu nào trong repo cấp dữ liệu cho mục đó** (ví dụ chương AI → `Tools/Balance/reports/combat-eval-rule-utility.md`, `combat-l2.md`, mục Behavior Tree trong `HANDOFF.md` 2026-11-01; chương kiến trúc → `AGENTS.md` phần phân làn Logic/View). Thêm **danh sách hình/bảng cần có** và ghi rõ hình nào **đã có sẵn**, hình nào **còn phải tạo**. Chỉ đọc các file đó.

---

## 3. Báo kết quả

Tạo `ANTIGRAVITY_LOG.md` ở gốc repo, viết theo đúng thứ tự:
1. **5 tên game đề xuất** (mục 2.1).
2. Mỗi task A1–A5: làm xong những file nào, chỗ nào đã kiểm bằng cách nào.
3. **Cần người quyết** — mọi chỗ không tra được từ repo (thời gian lưu dữ liệu, có dùng SDK bên thứ ba không nếu đọc chưa chắc, tên game, giá/kiếm tiền…). Liệt kê thành câu hỏi trả lời được bằng một dòng.
4. **Đề xuất cho làn khác** — gì cần Claude sửa trong `Assets/`, `Server/`, `ProjectSettings/`.

Đừng sửa `ROADMAP_TFT.md` hay `HANDOFF.md` — Claude đọc log này rồi gộp vào.
