# UI_ROADMAP — lộ trình giao diện từ đầu đến cuối

Soạn 2026-11-01. Làn **VIEW**. Thay cho mục C9 rời rạc trong `CODEX_TASKS_TFT.md`:
C9 đi theo kiểu "vá từng lỗi trên ảnh render", đủ để hết lỗi nhưng không tạo ra một
giao diện nhìn được. Tài liệu này dựng lại UI một cách hệ thống: hệ thiết kế trước,
rồi component, rồi từng màn.

- Luật chơi và số liệu: `GAME_DESIGN_TFT.md` (View **không** tự tính luật).
- Hợp đồng API Logic: `CODEX_TASKS_TFT.md` mục 3 — vẫn còn hiệu lực.
- Lịch tổng và các làn khác: `ROADMAP_TFT.md`.

> **Phạm vi:** chỉ `Assets/_Game/Scripts/View/` (+ `Data/`, `Editor/`, `Scenes/` khi
> task ghi rõ). Không sửa Logic; cần API mới thì ghi vào `HANDOFF.md`.

---

## 0. Nguyên tắc

1. **Đọc được trước, đẹp sau.** Mọi thông tin người chơi cần để ra quyết định (vàng,
   máu, cấp, tộc/hệ đang bật, giá tướng) phải đọc được trong 1 giây, ở cả 3 kích thước.
2. **Không có ô trống vô nghĩa.** Màn hình hiện tại để đen ~40% diện tích. Mỗi vùng
   phải có nội dung hoặc bị thu lại.
3. **Một hệ thiết kế duy nhất.** Màu/chữ/khung/khoảng cách lấy từ `PixelUi`, không
   hardcode tại chỗ. Thêm màu mới = thêm vào `PixelUi`, không `Parse("#...")` rải rác.
4. **Art thật luôn ưu tiên, hình tạm phải đọc được.** Thiếu ảnh không được làm vỡ bố
   cục; `TftPlaceholderArt` là nơi duy nhất sinh hình tạm.
5. **Đo bằng tiếng Việt.** Nhãn tiếng Việt dài hơn tiếng Anh (`SẴN SÀNG` 160 px vs
   `READY` ~95 px). Mọi nút phải vừa nhãn **tiếng Việt**; test đo bản VI.
6. **Không dùng emoji làm hình.** Font Baloo 2 không có glyph emoji — bục huy chương
   `🥇🥈🥉` từng render ra khoảng trống. Icon phải là sprite hoặc vẽ bằng code.
7. **Pixel art chỉ phóng theo số nguyên.** `PixelUi.Scale = 2` (1 px art = 2 đơn vị
   canvas). Không để `CanvasScaler` kéo sprite theo hệ số lẻ.

---

## 1. Hiện trạng (đánh giá trên ảnh render thật)

> **CẢNH BÁO 2026-11-03 — phần lớn mục này đo trên ảnh chụp KHÔNG CÓ ART.**
> `TftPreviewTests.Build()` dựng rig bằng `new GameObject(..., typeof(TftPrepController))`,
> nên `[SerializeField] database` là `null` (giá trị serialize chỉ đến từ scene/prefab).
> Đường lui `Resources.Load<TftDatabase>("TftDatabase")` trong `Awake` là **code chết**:
> asset nằm ở `Assets/_Game/Data/Tft/`, không thuộc thư mục `Resources` nào. Hệ quả dây chuyền:
> `TftArt.Database` → `null` ⇒ `TftPlaceholderArt.Real()` → `null` ⇒ **mọi** tướng/quái/trang bị
> rơi về hình tạm, và `TftArt.Ui()` → `null` ⇒ **mọi** panel/nút/thẻ/avatar rơi về màu phẳng.
> Toàn bộ 48 ảnh nghiệm thu đã chụp ở trạng thái đó. Công của `datn-78`.
>
> Đã sửa: asset dời vào `Assets/_Game/Data/Tft/Resources/`, `Awake` ưu tiên
> serialize → `TftArt.Database` → `Resources` và **log cảnh báo** thay vì im lặng trả null,
> hai harness tự nạp database trước khi dựng rig, và `TftFoundationTests.TftDatabase_IsReachableFromResources`
> khoá lại đường lui. Render lại xác nhận: 30 sprite tướng, 86 sprite UI, icon tộc/hệ và
> trang bị **đều đã có và đã nối đúng** — không thiếu art như mục này từng kết luận.
>
> Vì vậy bốn mục dưới đây ("ô vuông hai chữ cái", "panel màu phẳng", "hex chữ viết tắt",
> "avatar một chữ") **không còn hiệu lực**, và tiêu chí nghiệm thu "mảng đen trống > 15%"
> nhiều khả năng cũng là triệu chứng của cùng lỗi này. Cần đánh giá lại mục 1 trên ảnh mới
> trước khi tin vào thứ tự ưu tiên U0–U7.

Ảnh ở `.utmp/tft-screens/<1920x1080|2400x1080|1280x720>/<vi|en>-<màn>.png`.
Những mục ghi **(đã sửa ở `ad16fbb`)** là do phiên song song vá trong lúc soạn tài liệu này.

### Menu
- Nền `TftScenery.MenuProp` gọi `Resources.Load<Sprite>("TftScenery/…")` trả `null`,
  rồi `Ui.Image(..., Color.white, null)` tô **nguyên ô trắng** → menu có 4–5 khối
  trắng to choán 56% bên phải. **(đã vá phòng thủ ở `ad16fbb`; nguyên nhân `Load`
  trả null vẫn CHƯA truy ra — việc U1.)**
- Toàn bộ nội dung nhồi trong một tấm vàng ở 44% bên trái; phần còn lại trống.
- Hai dòng mô tả dùng `MutedInk` trên nền vàng → gần như vô hình. **(đã sửa)**
- Không có logo, không có art, không có tướng — chỉ chữ trên nền phẳng.

### Chuẩn bị (prep)
- Bảng kinh tế (góc trái dưới) **đè** lên bảng tộc/hệ ở cả 3 kích thước.
  **(đã sửa; test `PrepRegionsStayInsideAndDoNotOverlap` nay duyệt đủ mọi cặp và PASS.)**
- Dòng tỉ lệ cửa hàng `30% 40% 25% 5% 0%` bị viền dưới khung cắt ngang.
- Dải hàng chờ 1–9 nằm lọt dưới thanh cửa hàng.
- Ô lục giác là màu phẳng xanh dương / xanh lá viền trắng — trông như bảng tính,
  không phải sân đấu. Nửa mình / nửa địch phân biệt bằng màu chứ không bằng cảnh.
- Tướng là **ô vuông màu + 2 chữ cái** (`TM`, `CB`, `RC`). Không phân biệt được tướng
  nào với tướng nào ngoài việc đọc chữ.
- Hàng trang bị 2×5 trôi lơ lửng giữa khoảng đen bên phải, không gắn với gì.
- Nút Tạm dừng nằm một mình góc trên trái, cách mọi thứ khác rất xa.

### Giao tranh
- **Chỉ 1–2 tướng hiện trên sân** trong một trận PvP vòng 2-5 lẽ ra phải có nhiều
  quân mỗi bên. Đây là lỗi dựng hình, không phải lỗi thẩm mỹ — ưu tiên cao nhất (U4).
- Thanh `×1 / ×2 / Bỏ qua / AI ON` **đè lên hàng trên cùng của bàn**, che cả số sát
  thương.
- Số sát thương chồng thành đống (`95!` `210!` `169!` cùng một điểm). **(đã sửa)**
- Nhãn chế độ AI `Giao chiến` lặp 4–5 lần, cỡ chữ ~10 px, chồng nhau.
- Lớp phủ AI vẽ đường xanh/đỏ dài xuyên cả bàn, không rõ nối gì với gì.
- Dải hàng chờ 1–9 vẫn hiện trong lúc đánh.
- `vs Dwarf` chưa dịch trong khi cột phải ghi `Người Lùn`. **(đã sửa qua `DisplayName`.)**
- Bàn là hình chữ nhật viền vàng trôi trên nền đen, không có cảnh.

### Kết quả
- Bục hạng 1–3 từng là emoji → khoảng trống to giữa màn. **(đã sửa: bục thật.)**
- Đội hình hạng 1 ghép bằng tên tướng nên tràn sang dòng #2. **(đã sửa: hàng icon.)**
- `0 HP` / `10 HP` chưa dịch ở bản VI. **(đã sửa.)**

### Phát sinh sau `ad16fbb` (render lại 2026-11-01 21:50, đã xác nhận trên ảnh mới)
- Tiêu đề `Vòng 2-5 · PvP · Giao tranh` **xuống 2 dòng và đè** lên dòng phụ
  `Cung Thủ Hoàng Gia` — trước đó 1 dòng, nay hỏng.
- Thanh điều khiển vỡ thành **lưới 2×2 lệch sang trái** kèm một ô tối rỗng;
  `Bỏ qua` bị cắt còn `Bỏ`.
- Hai mục trên là **thoái lui**, không phải lỗi cũ: minh chứng cho việc vá từng lỗi
  trên ảnh render sẽ đẻ ra lỗi mới. Phải dựng lại bố cục có ràng buộc, không vá tiếp.
- Các mục đã sửa thì xác nhận tốt: khối trắng ở menu đã hết, mô tả đọc được,
  `vs Người Lùn` đã dịch, bục hạng và băng-rôn dựng được.
- **Vẫn còn nguyên:** chỉ 1 tướng hiện trên sân; số sát thương chồng (`210/169!`,
  `37/59`, `84/236!`); nhãn `Giao chiến` lặp và chồng; đường lớp phủ AI xuyên bàn;
  hàng chờ 1–9 hiện trong giao tranh; bàn phẳng trôi trên nền đen.

### Test đang đỏ
- `TftResponsiveTests.MenuGuidePauseAndHudStayInsideLandscapeSafeArea` **FAIL**:
  nhãn `SẴN SÀNG` rộng 160 px trong nút chỉ còn ~131 px (vùng `_top` bị thu về
  `.32f–.68f`). Phải sửa trong U2.

### Kết luận
Phần **luồng** đã chạy đủ (menu → prep → combat → result, lưu/tiếp tục, 2 ngôn ngữ,
8 người chơi). Phần **hình** thì chưa: không có hệ thiết kế, bố cục nhiều lỗ hổng
và chồng lấn. Lộ trình dưới đây giữ nguyên luồng, làm lại phần hình.

**Sửa 2026-11-03:** câu "không có art" ở trên là **sai** — art có đủ, chỉ là harness
không nạp database (xem cảnh báo đầu mục). Trên ảnh render lại, phần còn lại thật sự
cần làm thu hẹp đáng kể, và **không còn món nào cần vẽ thêm**.

Độ lệch sàn đấu trường ghi trong bản trước của đoạn này cũng **không còn**. Art và hằng
`HexLayout` vốn đã khớp (`ui.py HEX_ORIGIN` = `(-3.25, -2.55)` = code default); chỉ
`Tft.unity` giữ `origin` cũ. Hai lỗi thật, `datn-ed` đã sửa: `TftScenery` đặt `arena_bg`
ở x = 1.6 rồi cho bám `camera.y` mỗi `LateUpdate` (art vẽ với tâm ảnh = world (0,0) nên
phải đứng yên), và trong `TftPreviewTests` thì `Camera.main` trỏ vào "Main Camera" 640×480
của scene test nên `FitCameraToHud` dời nhầm camera — **game thật không bị**, chỉ ảnh
nghiệm thu bị. Phần "thừa một bên" nhìn thấy trên ảnh sau khi sửa là **độ so le tự nhiên
của lưới odd-r**: `datn-78` đo lề trên `vi-combat` 1920×1080 thấy nó đảo chiều giữa hai
hàng kề, chênh ~45 px = đúng nửa ô (0,5 × 93,6 px/đơn vị). Không phải lỗi.

Bốn việc còn mở trên ảnh mới nhất, đều là bố cục chứ không phải art:
- Thanh tiêu đề trên che hàng hex trên cùng; nhãn `6/6` rơi lên tường đá. `TftCameraFit`
  chưa trừ chiều cao HUD trên.
- Mép trên màn giao tranh chen chữ: `vs <đối thủ>` đè thanh tiêu đề, nhãn chế độ của quân
  hàng đầu chui lên trên thanh. `AiDecisionOverlay.Position` đặt nhãn ở `from + up*0.58`
  mà chưa kẹp trần như `CombatPlayer.FloatText` đã làm ở `a1d5ec6`.
- Số sát thương cam trên nền cát khó đọc và chồng lên thanh máu.
- Bảng tộc/hệ thừa khoảng 40% chiều cao trống bên dưới.

Lưu ý cho sau này (`datn-78`): `TftScenery.Create` có nhánh dự phòng lát `grass` + `stone`
bề rộng cứng `9.4f` đơn vị, trong khi lưới chỉ rộng **7,5** đơn vị — lệch sẵn ~0,95 mỗi bên.
Nhánh đó không chạy nữa vì `arena_bg` luôn có, nhưng nếu chuyển hẳn sang scenery dạng
component thì phải dùng 7,5 (`BOARD_BOX` trong `ui.py` tính sẵn hộp lưới).

---

## 2. Hệ thiết kế

### 2.1 Khung canvas và breakpoint

| Hạng | Tham chiếu | Khi nào | Nguồn |
| --- | --- | --- | --- |
| Desktop | 1920 × 1080 | mặc định | `ScreenLayout.DesktopReference` |
| Compact | 1600 × 840 | điện thoại ngang (cạnh ngắn < 3.6 inch hoặc tỉ lệ > 1.85) | `ScreenLayout.CompactReference` |
| Portrait | 900 × 1600 | màn dọc | `ScreenLayout.PortraitReference` |

Kiểm ở **1920×1080**, **2400×1080** (có tai thỏ 120 px trái), **1280×720**.
Mọi UI nằm trong `TftSafeArea`.

### 2.2 Khoảng cách

Thang 4: `4 · 8 · 12 · 16 · 24 · 32 · 48`. Lề ngoài màn 24 (desktop) / 16 (compact).
Khoảng giữa hai khối không liên quan ≥ 24. Vùng chạm ≥ **88 × 88**.

### 2.3 Màu (đã có trong `PixelUi`, giữ nguyên)

| Token | Mã | Dùng cho |
| --- | --- | --- |
| `Ink` | `#e8edf3` | chữ chính |
| `MutedInk` | `#9aa9bd` | chữ phụ — **chỉ trên nền tối**, cấm trên nền vàng |
| `Navy` | `#111827` | nền sâu |
| `NavyRaised` | `#1b2940` | bề mặt nổi |
| `Gold` | `#d8a938` | viền nhấn, khung |
| `GoldBright` | `#ffe08a` | nhấn mạnh, lên sao |
| `Cyan` | `#38b8c7` | hành động chính |
| `CostColors[1..5]` | `#8b9bb4` `#63c74d` `#0099db` `#b55088` `#feae34` | bậc giá tướng |

**Cần thêm (U0):** `Danger #c8402f` (bán, cảnh báo), `Success #4f9d4a`,
`Warn #e0a22c`, `OverlayScrim #000000` @ 72% (nền mờ sau bảng nổi),
`BoardOwn` / `BoardEnemy` (sắc độ nửa sân, thay 2 màu phẳng hiện tại).

### 2.4 Chữ

Font Baloo 2 (đã có, đủ dấu tiếng Việt). Không emoji.

| Vai trò | Cỡ (desktop) | Compact | Kiểu |
| --- | --- | --- | --- |
| Tiêu đề màn | 48 | 36 | ExtraBold + stroke |
| Tiêu đề khối | 28 | 24 | Bold |
| Số quan trọng (vàng, máu, đồng hồ) | 32 | 28 | ExtraBold + stroke |
| Chữ thân | 22 | 20 | Medium |
| Chữ phụ / chú thích | 18 | 16 | Medium |

Chữ nằm trên ảnh hoặc nền sáng **bắt buộc** `Ui.Stroke`. Cấm chữ < 16.

> **Đính chính (2026-11-05):** cột Compact ở bảng trên là sai – canvas compact (1600×840) đã co cả giao diện theo màn,
> giảm thêm cỡ chữ là thu nhỏ hai lần (chữ phụ ~14 px thật ở 1600×720). `PixelUi.Size` nay cho compact cùng cỡ desktop,
> chỉ tiêu đề màn 42 thay vì 48. Test responsive chạy ở 5 cỡ: 1920×1080, 2400×1080 (tai thỏ), 1280×720, 2048×1536 (4:3),
> 1600×720 (20:9 compact).

### 2.5 Bề mặt và khung

Ba mức, 9-slice từ `ui_panel` / `ui_button` / `ui_card_frame`:

- **Panel** — bảng nổi (settings, cẩm nang, kết quả): `NavyRaised` + viền `Gold` 2 px + bóng đổ.
- **Bar** — thanh cố định (HUD trên, thanh cửa hàng): `Navy` 92% + gờ sáng 1 px mép trên.
- **Card** — thẻ tướng/trang bị: viền theo `CostColor`, nền `NavyRaised`.

Mọi bảng nổi đi kèm `OverlayScrim` và **bắt được click nền để đóng**.

### 2.6 Chuyển động (dùng `Feel` / `Fx` sẵn có)

| Việc | Thời lượng | Đường cong |
| --- | --- | --- |
| Mở/đóng bảng nổi | 160 ms | ease-out, scale 0.96 → 1 |
| Nút bấm | 90 ms | scale 0.94 rồi về |
| Toast hiện/ẩn | 140 / 300 ms | trượt lên + mờ dần, tự ẩn sau 1.8 s |
| Lên sao | 450 ms | nảy + loé `GoldBright` |
| Máu tụt ở danh sách | 600 ms | nội suy, không nhảy số |

Tất cả theo `Time.unscaledDeltaTime` để không chết khi tạm dừng.

---

## 3. Thư viện component (U0)

Gom vào `PixelUi` + `TftWidgets` (mới). Mỗi component có test dựng được ở 3 kích thước.

| Component | Mô tả |
| --- | --- |
| `Panel(title, size)` | bảng nổi + tiêu đề + nút đóng + scrim |
| `PrimaryButton` / `SecondaryButton` / `DangerButton` | 3 cấp nút, cao 56 (desktop) / 48 (compact), tự co theo nhãn **VI** |
| `SegmentedControl(options)` | nhóm chọn 1 trong n (độ khó bot, mức AI, tốc độ) |
| `Slider(label, value)` | âm lượng |
| `Toggle(label)` | bật/tắt |
| `StatPill(icon, value)` | vàng / máu / cấp — icon + số, có stroke |
| `ProgressBar(value, max, ticks)` | máu, EXP, năng lượng; `ticks` để vạch mỗi 300 máu |
| `ChampionCard(def, cost, star)` | thẻ cửa hàng + thẻ trong bubble |
| `ChampionToken(instance)` | tướng trên bàn: hình, sao, icon đồ, thanh máu |
| `ItemIcon(def, size)` | ô trang bị, có viền ghép |
| `TraitRow(status)` | icon + tên + `count ▸ mốc` + nền đồng/bạc/vàng |
| `PlayerRow(player)` | avatar, tên, thanh máu, chuỗi, dấu đối thủ |
| `Toast(message, kind)` | lỗi/thông báo, tự ẩn |
| `Bubble(anchor, content)` | `SelectionBubble` sẵn có, chuẩn hoá nội dung |
| `EmptyState(icon, text)` | thay cho vùng đen trống |

---

## 4. Bản đồ màn hình

```
            ┌──────────────┐
            │  S0 Khởi động│ (logo, nạp dữ liệu)
            └──────┬───────┘
                   ▼
            ┌──────────────┐   S2 Cài đặt ──┐
            │  S1 Trang chủ│◄──S3 Cẩm nang ─┤ (bảng nổi, đóng về S1)
            └──────┬───────┘   S8 Chọn avatar┘
                   │ Chơi với máy / Tiếp tục ván
                   ▼
   ┌───────► ┌──────────────┐
   │         │  S4 Chuẩn bị │◄── S6 Xem bàn người khác
   │         └──────┬───────┘    S7 Bubble thông tin
   │                │ Sẵn sàng / hết giờ
   │                ▼
   │         ┌──────────────┐
   │         │  S5 Giao tranh│── S9 Chi tiết trận
   │         └──────┬───────┘
   │                │ hết trận
   │                ▼
   │         ┌──────────────┐  còn sống
   └─────────┤ Băng-rôn kết │──────────┘
             │    quả vòng  │ bị loại / thắng
             └──────┬───────┘
                    ▼
             ┌──────────────┐
             │ S10 Kết thúc │ → Chơi lại / Về S1
             └──────────────┘

Phủ lên mọi lúc trong ván: S11 Tạm dừng (lưu và rời)
```

---

## 5. Đặc tả từng màn

### S0 — Khởi động *(mới)*
Logo giữa màn + thanh nạp. Che thời gian dựng `TftDatabase` / `TftCatalog`.
Hiện chỉ là màn đen. Tối thiểu: nền + logo + "Đang tải…".

### S1 — Trang chủ *(làm lại)*
Bố cục 2 cột thay cho tấm vàng nhồi bên trái:

```
┌───────────────────────────────────────────────────────────┐
│  [logo game]                                  [VI/EN] [⚙] │
│                                                           │
│  ┌─────────────────────┐   ┌───────────────────────────┐ │
│  │ TIẾP TỤC VÁN        │   │                           │ │
│  │ (chỉ khi có save)   │   │   Tướng nổi bật / art      │ │
│  ├─────────────────────┤   │   (hàng 3–5 tướng, idle    │ │
│  │ Độ khó bot          │   │    bob, đổi mỗi 4 s)       │ │
│  │ [Dễ][Thường][Khó]   │   │                           │ │
│  │ mô tả 1 dòng        │   │                           │ │
│  ├─────────────────────┤   │                           │ │
│  │ AI tướng            │   └───────────────────────────┘ │
│  │ [Luật][Utility][RL] │                                 │
│  │ mô tả 1 dòng        │   ┌───────────────────────────┐ │
│  ├─────────────────────┤   │ Cẩm nang │ Xếp hạng (mờ)  │ │
│  │   ▶ CHƠI VỚI MÁY    │   └───────────────────────────┘ │
│  ├─────────────────────┤                                 │
│  │ Tìm trận  (Sắp có)  │                                 │
│  └─────────────────────┘                                 │
└───────────────────────────────────────────────────────────┘
```
- Cột phải lấp chỗ trống hiện tại bằng **hàng tướng có art** (dùng `TftDatabase`,
  rơi về `TftPlaceholderArt` khi thiếu). Đây là nơi art mới xuất hiện đầu tiên.
- Mô tả dùng `Ink` + stroke, **không** `MutedInk`.
- Compact/portrait: xếp 1 cột, hàng tướng thành dải ngang thấp.

### S2 — Cài đặt *(mở rộng)*
Bảng nổi, nhóm rõ ràng:
- **Âm thanh** — nhạc, hiệu ứng (slider + tắt nhanh).
- **Trận đấu** — tốc độ phát lại mặc định ×1/×2; đồng hồ chuẩn bị 30/45/∞.
- **Hiển thị** — lớp phủ AI mặc định; hiện số sát thương; rung (mobile).
- **Tài khoản** — tên người chơi, avatar (mở S8).
- **Ngôn ngữ** — VI/EN.
- Nút **Khôi phục mặc định**.
Lưu bằng `PlayerPrefs`; đổi là áp ngay, không cần vào lại màn.

### S3 — Cẩm nang *(giữ, chỉnh)*
Tab: Cách chơi · 30 tướng · 20 trang bị · 12 tộc/hệ. Dữ liệu từ `TftCatalog`.
Thêm ô tìm kiếm + lọc theo giá/tộc khi danh sách dài. Lưới thẻ thay danh sách chữ.

### S4 — Chuẩn bị *(làm lại bố cục)*

```
┌──────────────────────────────────────────────────────────────┐
│ [⏸] Vòng 2-5 · PvP · Chuẩn bị      [⏱ 0:23]      [SẴN SÀNG] │ ← HUD 72
├────────────┬────────────────────────────────┬────────────────┤
│ Tộc/Hệ     │                                │ Người chơi (8) │
│ (cuộn)     │        BÀN LỤC GIÁC 7×8        │                │
│            │        + cảnh nền              │                │
│            │                                │                │
│            │   ── đường giữa ──             │                │
│            │                                │                │
│            │        nửa của mình            │                │
│            ├────────────────────────────────┤                │
│            │ Hàng chờ 1–9                   │                │
├────────────┼────────────────────────────────┴────────────────┤
│ Vàng 7 ·+0 │ [thẻ][thẻ][thẻ][thẻ][thẻ]   [Đổi ·2][EXP ·4][🔒]│
│ Cấp 6 2/36 │ Trang bị: ▣▣▣▣▣▣▣▣▣▣                            │
└────────────┴─────────────────────────────────────────────────┘
```
Sửa so với hiện tại:
- Bảng kinh tế **nhập vào thanh dưới** (cùng hàng với cửa hàng), hết chuyện đè bảng tộc/hệ.
- Hàng trang bị về **cạnh hàng chờ**, không trôi giữa khoảng đen.
- `6/6` đặt trên mép bàn, nền tối, không bị HUD che; đỏ khi sân còn chỗ mà hàng chờ có quân.
- Dòng tỉ lệ cửa hàng có đủ chiều cao, không bị viền cắt.
- Ô lục giác: nửa mình/nửa địch khác **sắc độ + hoạ tiết**, viền mảnh; có cảnh nền sau bàn.
- Kéo thả: bóng tướng bám con trỏ; ô xanh (thả được) / vàng (đổi chỗ) / đỏ (không được);
  thanh cửa hàng đổi thành **vùng bán** khi đang kéo.

### S5 — Giao tranh *(làm lại)*
- **Sửa trước tiên: tướng không hiện.** Chỉ 1–2 quân render thay vì cả hai đội.
- Thanh `×1/×2/Bỏ qua/AI` chuyển xuống **mép dưới**, không đè bàn.
- Ẩn hàng chờ và thanh cửa hàng.
- Tên đối thủ qua `DisplayName` (VI/EN), đặt trên mép nửa sân địch.
- Mỗi tướng: thanh máu (vạch mỗi 300), thanh năng lượng, sao, icon đồ, viền xanh/đỏ theo phe.
- Số sát thương lệch theo `Uid` **và thời gian**; chí mạng to hơn + `!`.
- Nhãn chế độ AI chỉ hiện khi bật lớp phủ, mỗi tướng **một** nhãn, ≥ 16 px.
- Lớp phủ AI: đường nối ngắn tới mục tiêu, mờ 60%, không xuyên bàn.
- Kết trận: băng-rôn Thắng/Thua/Hoà + `−N máu` + nút **Chi tiết trận** (S9).

### S6 — Xem bàn người khác
Băng `Đang xem: X · Về bàn mình`, hiện cả hàng chờ của họ, ẩn cửa hàng, khoá thao tác.

### S7 — Bubble thông tin
Một `SelectionBubble` dùng chung cho tướng / trang bị / tộc-hệ. Nội dung chuẩn:
tên, bậc giá, sao, chỉ số, kỹ năng + mô tả, 2 tộc/hệ. Tự tránh mép, không chặn thao tác.

### S8 — Chọn avatar *(mới, nhỏ)*
Lưới 8 avatar (`knight, elf, necro, dragon, beast, dwarf, witch, captain`), lưu `PlayerPrefs`.

### S9 — Chi tiết trận *(mới)*
Bảng: sát thương gây ra / nhận / hồi theo từng tướng hai phe, cộng từ sự kiện
`Damage`/`Heal`. Cần cho video demo và báo cáo so sánh AI.

### S10 — Kết thúc ván
Bục hạng 1–3 (bệ + avatar + tên, **không emoji**), danh sách 8 hạng với avatar, máu
cuối, đội cuối dạng hàng icon + sao; dòng `Bạn về hạng N` to; Chơi lại / Về menu.

### S11 — Tạm dừng
Tiếp tục · Cài đặt · Lưu và rời. Dừng đồng hồ, timeline và animation.

---

## 6. Lộ trình thực hiện

Mỗi mục một commit `VIEW: U<x> …`. Thứ tự có chủ đích: hệ thiết kế trước để các màn
sau không phải sửa lại; lỗi chặn (tướng không hiện) xen vào sớm.

### U0 — Nền (hệ thiết kế + component)
- [x] Thêm token màu còn thiếu vào `PixelUi` (`Danger`, `Success`, `Warn`, `OverlayScrim`, `BoardOwn`, `BoardEnemy`). *(đã có trong `PixelUi.cs`; rà ngày 2026-11-16)*
- [x] Thang cỡ chữ `PixelUi.TextRole` + `Size(role)` + `Label(role)` đã có. **Còn lại: rà soát bỏ cỡ chữ/màu hardcode** – `TftMatchHud` đã xong 2026-11-17 (13 chỗ → `TextRole`; 4 chỗ giữ cỡ cứng có ghi chú lý do tại code; ảnh trước/sau 5 cỡ × VI/EN đã so, test `TftResponsiveTests` 5/5). `TftPrepController` xong cùng ngày (10 chỗ → `PixelUi.Size(role)`, giữ hiệu ứng sẵn có; 4 chỗ giữ cỡ cứng có ghi chú; `TftResponsiveTests` 5/5, ảnh trước/sau chỉ lệch trong thanh cửa hàng). `CombatPlayer` xong (3 chỗ; 2 giữ cỡ cứng có ghi chú) → cỡ chữ cứng trong `Tft/` chỉ còn ngoại lệ có ghi chú. **Sàn 16 px:** 4 chỗ best-fit tối thiểu 13–14 px (tên tướng ở bảng chi tiết giao tranh, nhãn nút hành động cửa hàng, nhãn tộc/hệ, tên trong hàng người chơi) đã nâng lên `PixelUi.MinFontSize` (2026-11-18; `TftResponsiveTests` 5/5, "Thuyền Trưởng" vẫn một dòng ở 1280×720 và 1600×720). **Màu:** `PixelUi.Shade(alpha)` thêm; màu lẻ của `TftMatchHud`, `TftMenuScreen`, `TftSplashScreen`, `AiDecisionOverlay` đã đặt tên (giá trị giữ nguyên, ảnh prep/kết quả giống hệt). Chưa làm: màu lẻ ở `CombatPlayer` 18, `TftPrepController` 20, `CombatUnitView` 15, `ChampionView` 1 (file đang có người khác sửa lúc rà 2026-11-18); `TftBoardView`/`TftScenery`/`TftScreenFade` giữ nguyên (màu riêng / mặc định `[SerializeField]`).
- [ ] `TftWidgets`: **đã có (2026-11-18): `ProgressBar`** (đồng hồ chuẩn bị + máu 8 người, `TftMatchHud`), **`SegmentedControl`** (độ khó, mức AI, tốc độ, đồng hồ – `TftMenuScreen`), **`Slider`** (âm lượng – `TftMenuScreen`), có `TftWidgetsTests`. **Chưa:** Panel, 3 cấp nút, Toggle, StatPill, Toast, EmptyState – chưa có mẫu trùng để gom, dựng khi có chỗ dùng thứ hai. Còn các mẫu tự dựng chưa chuyển: thanh EXP (`TftPrepController`, đang có người sửa), thanh trượt riêng của `AudioSettingsView` (khác skin).
- [ ] Nút tự co theo nhãn **tiếng Việt**; test đo cả VI và EN.
- [ ] Gom mọi hình tạm còn rải rác về `TftPlaceholderArt`.

### U1 — Sửa chặn + Trang chủ
- [ ] **Truy nguyên nhân `Resources.Load<Sprite>("TftScenery/…")` trả null** (PNG và `.meta` đều đúng). Nghi: thư mục `Resources` lồng trong `Art/Pixel/` không được Unity nhận, hoặc sai đường dẫn tương đối.
- [x] Dựng lại S1 theo bố cục 2 cột; hàng tướng nổi bật ở cột phải. *(2026-11-03: nền là `board/menu_bg`
  phủ kín màn trong một "sân khấu" giữ tỉ lệ ảnh (`AspectRatioFitter` EnvelopeParent, pivot đáy → màn rộng cắt
  trời chứ không cắt bệ); 5 tướng nổi bật đứng trên 5 bệ lục giác vẽ sẵn trong ảnh. Icon `ai_rule/utility/rl`
  thay ký tự ⚙◆✦. Thanh viền rỗng đầu khung là `FramedPanel.Body` bị VerticalLayoutGroup coi là một dòng → `ignoreLayout`.)*
- [ ] S0 màn khởi động.
- [x] Sửa test đỏ `MenuGuidePauseAndHudStayInsideLandscapeSafeArea` (nút Ready vừa nhãn VI). *(TftResponsiveTests 5/5.)*

### U2 — Cài đặt, Cẩm nang, Tạm dừng, Avatar
- [x] S2 đầy đủ nhóm + Khôi phục mặc định. *(2026-11-03: mỗi tuỳ chọn một dòng "nhãn trái – điều khiển phải"
  nên vừa khung — bản trước tràn 3 nút ra ngoài; slider có tay nắm; avatar hiện ảnh + tên hiển thị thay id thô;
  bấm nền tối để đóng.)*
- [ ] S3 lưới thẻ + tìm kiếm/lọc.
- [ ] S8 chọn avatar.
- [ ] S11 rà lại.

### U3 — Chuẩn bị
- [x] Bảng kinh tế không còn đè bảng tộc/hệ; dòng tỉ lệ cửa hàng hiện đủ; `6/6` đọc được;
  hàng trang bị đã về góc trái dưới (không còn trôi giữa khoảng đen).
- [x] *(2026-11-03: kinh tế nhập vào thanh cửa hàng — cột trái cấp/EXP/Đổi tướng/Mua EXP, cột phải vàng/lãi/tỉ lệ/Khoá;
  giá nút là ô số riêng nên nhãn VI không gãy dòng. Camera tự lùi zoom khi bàn + hàng chờ không vừa giữa HUD trên và
  thanh cửa hàng.)* **Dải hàng chờ bị bảng kinh tế che một phần.** Đây không phải việc dời vài pixel là xong:
  vị trí bảng kinh tế bị ràng buộc ba phía — bảng tộc/hệ chiếm cột trái suốt chiều cao,
  thanh cửa hàng chiếm `x 360–1620` ở đáy, hàng trang bị chiếm `y 226–358` bên trái —
  nên không còn khoảng trống rộng 380 nào khác. Đã thử dời sang góc trái dưới với bề rộng 340:
  bố cục bên trong được canh cho đúng 380 nên dòng tỉ lệ cửa hàng bị đẩy đè lên dòng cấp
  (`PrepRegionsStayInsideAndDoNotOverlap` bắt được). **Cách đúng:** tính lại chiều cao bàn cờ
  (`TftCameraFit` / `HexLayout`) để bàn + hàng chờ kết thúc phía trên thanh cửa hàng, rồi mới
  đặt lại bảng kinh tế — làm cùng lúc, không vá rời.
- [ ] Bố cục còn lại (trang bị cạnh hàng chờ).
- [x] Ô lục giác + cảnh nền. *(2026-11-03: `TftScenery` đặt `arena_bg` cố định ở gốc thế giới — bản cũ x = 1.6 và
  bám camera.y nên sàn trượt khỏi lưới; `Tft.unity` còn lưu `origin (-4.85,-2.2)` cũ → `(-3.25,-2.55)` khớp code + art.)*
- [x] Thẻ cửa hàng theo `ChampionCard`; viền vàng khi sẽ gộp sao; mờ khi không đủ vàng. *(2026-11-03: cả khung thẻ
  chuyển `GoldBright` + sao có viền khi mua sẽ gộp sao.)*
- [x] Bảng tộc/hệ dạng `TraitRow`, bấm làm sáng tướng cùng tộc. *(2026-11-03: tướng cùng tộc viền vàng, tướng khác
  xám mờ – chỉ viền vàng thì không thấy trên nền đá; bong bóng neo vào dòng vừa bấm, ghi "Mốc 2 · 4 — đang có N".)*
- [ ] Kéo thả: bóng bám con trỏ, 3 màu ô, vùng bán.

### U4 — Giao tranh
- [x] **Sửa lỗi tướng không hiện.** Nguyên nhân: `CombatPlayer.Spawn` gọi
  `_art.TryGetValue(uid …)`; `_art` nạp theo `entry.Uid` của `CombatSetup` còn `Spawn`
  dùng `e.Source` của sự kiện. Uid nào không có trong setup (quân triệu hồi giữa trận,
  hoặc uid lệch giữa hai phe) thì `art = default` → `Idle = null` → quân **vẫn đánh,
  vẫn bay số sát thương, nhưng không được vẽ**. `IndexSetup` luôn đặt `Idle` khác null
  nên lỗi chỉ có thể là thiếu hẳn key. Đã cho cả hai nhánh thôi thất bại im lặng:
  thiếu art → hình tạm + `LogWarning` nêu uid; trùng uid → `LogWarning` thay vì `return` trần.
- [x] **ĐÃ TÌM RA VÀ SỬA (`c6f07b6`).** `CombatUnitView.Initialize` gắn `_body` bằng
  `gameObject.AddComponent<SpriteRenderer>()` — tức `_body.transform` **chính là** transform
  của unit. `LateUpdate` nhún thân quân bằng `_body.transform.localPosition = (0, sin, 0)`
  nên mỗi frame ghi đè vị trí của cả unit: **toàn bộ quân bị kéo về gốc toạ độ của
  `CombatPlayer` và chồng lên nhau**, chỉ con trên cùng nhìn thấy được. Nhãn AI và số sát
  thương vẫn đúng chỗ vì chúng định vị theo ô. Sửa: thân quân + viền phe xuống GameObject
  con `"Body"`, `LateUpdate` nhún con đó. **1 quân → 9–10 quân** hiện đúng ô.
- [x] ~~Giả thuyết "thiếu art" / "trùng uid"~~ — đã bác bằng 0 cảnh báo sau khi thêm log.
  Hardening vẫn giữ: `Spawn` không còn thất bại im lặng.
- [ ] *(tham khảo, đã loại trong quá trình truy)* Chạy lại `TftPreviewTests`
  sau khi thêm cảnh báo: **0 cảnh báo thiếu art, 0 cảnh báo trùng uid**, test 1/1 pass.
  Nên `Spawn` nhận đủ art và không bị gọi trùng. Đã loại thêm hai khả năng:
  *thứ tự vẽ* (quân `sortingOrder` 19–20, ô bàn 0 → quân phải nằm trên) và *chụp muộn*
  (`Time.timeScale = 1`, đồng hồ phát lại là `unscaledDeltaTime × PlaybackSpeed 1`,
  `WaitReal(2.2f)` ⇒ đúng ~2.2 giây đầu trận, hai đội lẽ ra còn gần đủ quân).
  Dấu hiệu phân biệt: quân nửa sân **mình** (xanh lá) không vẽ sprite nào, trong khi
  nhãn chế độ AI và số sát thương của chúng vẫn hiện **đúng vị trí** → đối tượng tồn tại
  và toạ độ đúng, chỉ riêng `SpriteRenderer` không ra hình.
  Bước kế: log số lần `Spawn`, số unit còn sống lúc chụp, và `_body.enabled` /
  `localScale` / `sprite` của từng unit để biết sprite bị tắt, bị thu nhỏ hay chưa gán.
- [ ] Thanh điều khiển: giữ vị trí cột trái (bản cũ `Place(.5f,1f,(-100,-102),(610,64))`
  nằm đè khung bàn và che số sát thương nên dời đi là đúng), nhưng dựng bằng grid **co theo
  số nút đang bật** — hiện `cellSize` 103×53 cắt "Bỏ qua" thành "Bỏ", và khi nút `Ai` tắt
  thì lưới 2×2 để trống một ô.
- [x] *(đã hết từ `bc19e33`; tên đối thủ nay nằm trong thanh HUD trên, chỗ nút Sẵn sàng)* **Tiêu đề giao tranh xuống 2 dòng đè dòng phụ:** do `_top` bị thu từ `.2f–.82f`
  xuống `.32f–.68f` — cùng nguyên nhân với lỗi nút `SẴN SÀNG`. Sửa ở đó, không phải ở
  thanh điều khiển.
- [x] Ẩn hàng chờ trong giao tranh (`TftBoardView.SetVisible(visible, showBench)`).
- [x] Bong bóng thông tin không bị ẩn cùng màn chuẩn bị (không nằm dưới `_hud`) →
  `SetVisible(false)` nay gọi `_bubble.Hide()`. Vệ sinh đúng, nhưng **không phải** thủ phạm
  của nhãn trôi dưới đây.
- [x] **ĐÃ SỬA — nhãn tên tướng trôi ở đỉnh màn.** Truy bằng cách **đổ cây scene** lúc chụp
  (`DumpSceneOverlays`) thay vì đoán tiếp: nhãn là `TextMesh 'Cung Thủ Hoàng Gia' @ Float …`
  tại `world y = 4.10` → đúng là **`FloatText`** (nhãn khi dùng kỹ năng; `Localization.AbilityName`
  rơi về `champ.<id>` vì chưa có chuỗi `ability.<id>`). Lần kẹp trước hỏng vì hai lẽ: trần đặt
  `hàng trên cùng + 0.30` vẫn **nằm trên** mép bàn, và `FloatAndDestroy` còn đẩy thêm 0.42 nữa
  mà không bị kẹp. Nay trần = `hàng trên cùng − 0.15` và kẹp **cả trong lúc bay**. Ảnh mới:
  nhãn nằm trong sân cạnh quân, tiêu đề vòng đấu sạch.
  *Bài học: bốn lần đoán từ ảnh đều sai; một lần đổ cây scene là ra.*
- [x] **Đường dài kéo ngang bàn:** `DumpSceneOverlays` cho thấy **mọi** `LineRenderer` của lớp phủ
  AI đều ≤ 1.05 sau khi rút stub, và ảnh mới không còn đường nào. Vậy không phải lớp phủ AI.
  Nghi còn lại: hiệu ứng tức thời (`CastFlash`/`Projectile`, sống 0.25 s nên lọt vào đúng khung
  chụp), hoặc `hex_highlight` bản cũ (viền rỗng ruột, nhiều ô sáng cạnh nhau dính thành một
  vệt trắng vắt ngang — `datn-78` đã đổi ở `7cca127`). Theo dõi ở các lần chụp sau.
- [ ] ~~Nhãn tên tướng trôi~~ *(mô tả cũ, giữ để tra cứu)* (ảnh 1920 VI:
  "Cung Thủ Hoàng Gia" nằm chồng lên "Vòng 2-5 · PvP · Giao tranh"). **Đã loại trừ 4 giả thuyết:**
  thẻ cửa hàng `TftPrepController` (test gọi `prep.SetVisible(false)`); `SelectionBubble`
  (đã ẩn khi prep ẩn, nhãn vẫn còn); `CombatPlayer._opponent` (nhãn đó là "vs Người Lùn",
  ở chỗ khác); và **`FloatText` khi dùng kỹ năng** — đã kẹp trần chữ bay trong mép bàn
  (`ceiling`), nhãn vẫn nguyên chỗ cũ.
  **Chứng cứ mới:** nhãn nằm ở y ≈ 10, tức **cao hơn cả tấm nền HUD**; trần kẹp của
  `FloatText` chỉ đưa chữ tới y ≈ 111. Vậy nó không đi qua đường chữ bay của giao tranh.
  Nhãn cũng đứng im một chỗ qua nhiều lần render khác nhau.
  **Giả thuyết dẫn đầu:** đây là **rác của chính `TftPreviewTests`** — các trạng thái
  bubble (`bubble-champion`) được chụp trước, object không bị huỷ trong `Teardown`, nên
  còn lại trên scene khi chụp màn giao tranh. Nếu đúng thì **người chơi thật không bao giờ
  thấy**, chỉ bẩn ảnh nghiệm thu. Kiểm bằng cách chụp màn giao tranh ở một lần chạy riêng
  (chỉ một trạng thái) rồi so.
- [ ] **Đường đỏ dài kéo ngang bàn KHÔNG phải lớp phủ AI.** Sau khi rút đường nối còn
  `StubLength = 1.05`, nhãn chế độ đã về đúng đầu từng quân nhưng đường đỏ vẫn còn
  nguyên độ dài → nguồn khác, nghi vệt đạn (`Projectile`, `sortingOrder = 40`). Truy ở đó.
- [ ] **Còn lại sau lượt sửa 2026-11-01** (xác nhận trên ảnh render mới):
  - Số sát thương vẫn chồng nhau ở cụm đánh nhau (`236!` `148!`, `210/169!`, `37`).
  - Nhãn chế độ AI (`Giao chiến` / `Hỗ trợ`) cỡ ~10 px, đè lên thân quân.
  - Đường lớp phủ AI (đỏ) vẫn kéo xuyên cả bàn thay vì nối ngắn tới mục tiêu.
  - Thanh máu/năng lượng là mấy vạch mảnh chồng nhau trên đầu quân, khó đọc.
  - Quân to gần bằng ô hex nên tràn sang ô bên cạnh; cần thu còn ~0.8 ô hoặc giãn lưới.
  - `vs Người Lùn` nằm giữa bàn, nên dời lên mép nửa sân địch.
- [x] Thanh máu có vạch, năng lượng, sao, icon đồ, viền theo phe. *(2026-11-03: khối nền tối viền màu phe, máu dày
  + vạch mỗi 300, năng lượng mảnh dưới; sao trên khối, đồ dưới chân dùng icon thật. Sao trước đây **không hề thấy**:
  sprite 16 px ở PPU 100 nhân 0.11 ≈ 2 px trên màn – nay co theo `sprite.bounds` (cả `ChampionView` ở màn chuẩn bị).
  Chữ bay tách hai làn: tên kỹ năng trên đầu, số sát thương hai bên thân; gộp đòn 0.2 s.)*
- [ ] Nhãn AI + lớp phủ gọn lại.
- [x] **Bàn to lên trong giao tranh** (2026-11-04, `TftPrepController.FitCameraToHud` / `SolveCamera`): chuẩn bị chỉ
  được lùi zoom so với khung thiết kế; giao tranh phóng to tối đa ×1.6 sao cho bàn lọt giữa HUD trên và mép dưới, không
  lấn `TftCombatControls` hay `PlayerList` (đọc cả khi đang ẩn để zoom không nhảy). Đo được ×1.35 ở cả ba cỡ. Tính lại
  từ đầu mỗi khung (không đọc orthographicSize cũ → không trôi), chuyển mượt 0.35 s chỉ khi đổi pha lúc bàn đang hiện,
  bám ngay khi bàn vừa hiện hoặc đổi cỡ màn; bong bóng ẩn khi đổi pha. Test `TftCameraFitTests` kiểm cả ba cỡ: hàng chờ
  trên thanh cửa hàng, bàn dưới HUD / trong màn / không lấn hai cột, zoom đứng yên, về lại chuẩn bị đúng zoom cũ.
  Lỗi cũ lộ ra khi làm: `GetComponentInParent<Canvas>()` bỏ qua object tắt nên trong giao tranh hàm thoát sớm.
- [x] Băng-rôn kết quả + S9 Chi tiết trận. *(2026-11-03: băng-rôn giữa bàn, nhuộm sẫm, nút "Chi tiết" tách dòng; S9 là
  bảng hai cột "Đội của bạn / Đối thủ" – ảnh, tên + sao, thanh sát thương so với tướng gây nhiều nhất, Gây/Nhận/Hồi;
  cao theo số dòng. Cả hai có Canvas `overrideSorting` + GraphicRaycaster riêng: sprite quân (order 20–28) vẽ đè lên
  canvas Screen Space – Camera. Ảnh nghiệm thu: `<lang>-combat-details`.)*

### U5 — Kết thúc ván
- [ ] S10 bục hạng + danh sách + đội cuối dạng icon.

### U6 — Đánh bóng
- [ ] Âm thanh: mua/bán/đổi tướng/lên cấp/gộp sao/vào trận/thắng/thua.
- [ ] Hiệu ứng lên cấp, nhận đồ PvE.
- [x] Chuyển cảnh giữa các màn. *(2026-11-04, `TftScreenFade`, sortingOrder 190: lớp tối hiện NGAY lúc đổi màn rồi
  mờ dần – không trì hoãn bước đổi trạng thái nào nên luồng ván không đổi; vào ván / kết quả / về menu 1.0 → 0 trong
  0.3 s, chuẩn bị ↔ giao tranh 0.55 → 0 trong 0.22 s. Không bắt chạm, chạy theo unscaled time, FullBleed. Lần đầu
  trang chủ hiện là việc của splash.)*

### U7 — Nghiệm thu
- [ ] `TftPreviewTests` chụp đủ các trạng thái (gồm kéo tướng, kéo trang bị, 3 bubble, 3 băng-rôn) ở 3 kích thước × VI/EN.
- [ ] `TftResponsiveTests` xanh hoàn toàn; không vùng nào chồng/tràn; không `OnGUI`.
- [ ] Tự chơi trọn 1 ván (Dễ/Luật) và 1 ván (Khó/RL): không lỗi Console, không tàn dư giữa các pha.
- [ ] Soi **toàn bộ** ảnh, không chỉ mẫu đại diện.
- [ ] Ghi `HANDOFF.md`: class mới, chỗ còn chờ art.

---

## 7. Tiêu chí nghiệm thu

1. Ở cả 1920×1080, 2400×1080 (tai thỏ), 1280×720 và cả VI/EN: không vùng nào chồng
   nhau, không chữ tràn nút, không phần tử ra ngoài SafeArea.
2. Không còn mảng đen trống > 15% diện tích ở bất kỳ màn nào.
3. Mọi chữ ≥ 16 px; số quan trọng ≥ 28 px; tương phản chữ/nền ≥ 4.5:1.
4. Không `OnGUI` trong `Game.View.Tft`; không emoji làm hình; không id thô trên UI.
5. Chơi trọn ván không lỗi Console và không tàn dư giữa các pha.
6. Thiếu toàn bộ art vẫn chơi và đọc được (hình tạm), không vỡ bố cục.

---

## 8. Phụ thuộc art

UI **không chờ** art: mọi thứ có hình tạm trong `TftPlaceholderArt`, tên sprite giữ
đúng `ART_PROMPTS_PIXEL.md` để thả ảnh vào là tự thay.

Thứ tự art có giá trị nhất cho UI:
1. `board/hex_tile`, `hex_tile_dark`, `hex_highlight` — đổi hẳn cảm giác màn chuẩn bị.
2. 30 `champions/<id>.png` — bỏ được ô vuông 2 chữ cái.
3. `ui_panel` / `ui_button` / `ui_card_frame` 9-slice — bỏ được màu phẳng.
4. `board/menu_bg` + logo — màn chủ.
5. `traits/` + `items/` icon.
6. `avatars/` 8 ảnh.

**Lưu ý kỹ thuật.** ~~`ArtAutoImporter` chưa đặt Filter Mode / Compression nên sprite đang
ăn Bilinear~~ — **sai, đã đính chính (`datn-78`, 2026-11-03)**: kiểm cả 196 `.meta` trong
`Art/Pixel` thì `filterMode: 0` (Point) và `textureType: 8` ở **tất cả**, compression None ở
platform mặc định; 184 file có khối `Standalone` ghi compression 1 nhưng `overridden: 0` nên
Unity bỏ qua. Sprite **không** ăn Bilinear, **không** bị nén, `ArtAutoImporter` đã đúng.
Viền 9-slice tính theo tỉ lệ nên cũng không phải sửa.

Vẫn đúng: View nên phóng pixel art theo **số nguyên** (`PixelUi.Scale = 2`) — nhưng vì lý do
sắc nét khi scale, không phải vì filter mode.

**Ràng buộc art ↔ lưới (`datn-78`, `7cca127`):** sàn đá và gờ hàng chờ nay suy ra từ hằng
`HexLayout`. **Đổi `HexLayout.origin` hoặc `RowSpacing` thì phải** sửa `HEX_ORIGIN`/`ROW_SPACING`
ở đầu mục "bàn cờ" trong `Tools/Art/pixelgen/ui.py` rồi chạy
`python Tools/Art/gen_pixel_art.py board`. Điều này **ràng buộc việc tính lại chiều cao bàn cờ
ở U3** — làm thì phải báo làn art.

---

## 9. Ghi chú môi trường (để chạy được test UI)

- **`Camera.main` trong test KHÔNG phải camera chụp** (2026-11-03): scene test có sẵn "Main Camera" 640×480, nên
  `FitCameraToHud` dời nhầm camera — mọi ảnh trước đó vẽ bàn cờ chưa canh HUD (hàng chờ nằm sau thanh cửa hàng),
  game thật không bị. `TftPreviewTests.Build` nay tắt camera thừa và gắn render texture đúng cỡ từ lúc dựng tới lúc
  huỷ (không chỉ lúc chụp), để Canvas và FitCameraToHud tính theo khung sắp chụp.
- Canvas TFT là **Screen Space – Camera**: `ScreenPointToLocalPointInRectangle(..., null, ...)` sai (chỉ đúng cho
  Overlay) — dùng `TftPrepController.HudCamera`. Bong bóng tướng từng bật ở góc phải trên vì lỗi này.

- Editor đang mở giữ `Temp/UnityLockfile` → `Unity.exe -batchmode` trên project gốc
  thoát ngay mã 1. Cách chạy: robocopy project sang thư mục tạm **kèm `Library`**,
  xoá `Temp/UnityLockfile` trong bản sao rồi mới batchmode.
- `-testResults` / `-logFile` **không** nhận đường dẫn bắt đầu bằng dấu chấm
  (`.utmp` → thoát 0 nhưng không ghi XML). Dùng thư mục không có dấu chấm.
- `-testFilter` không nhận danh sách ngăn bằng dấu phẩy — mỗi lớp một lần chạy.
- `Unity.exe` tự tách tiến trình → trong PowerShell phải `Start-Process -Wait`.
- API tiêm sẵn để dựng trạng thái trong test: `SafeArea.Source`, `SafeArea.ScreenSize`
  (đặt **trước** khi `Build`/`Awake` chạy), `TftPrepController.PointerOverride`,
  `TftPrepController.Select(Location)`, `TftPrepController.BeginChampionDrag(Location)`.
  **Giữ các API này** — không có chúng thì không chụp được trạng thái kéo thả.
