# Đưa trang chính sách quyền riêng tư lên GitHub Pages

Google Play **bắt buộc** một URL chính sách quyền riêng tư công khai, truy cập được không cần đăng nhập,
trước khi nộp bản thử kín. Thư mục này chứa trang đó.

| Tệp | Vai trò |
|---|---|
| `index.html` | Trang công khai, tự chứa, song ngữ VI/EN. **Đây là thứ được phục vụ.** |
| `privacy-vi.md` / `privacy-en.md` | Bản chữ để sửa nội dung, **kèm chú thích `file:dòng`** chứng minh từng khẳng định. Không công khai. |

## Trước khi bật Pages — còn 1 chỗ phải thay

Tên game và tên gói **đã điền sẵn** (chốt 2026-11-03): `Pixel Beast Tactics` / `com.sonnn.pixelbeasttactics`.
`ProjectSettings` vẫn ghi `productName: Prototype` — xem `HANDOFF.md` ngày 2026-11-03.

Còn lại duy nhất:

1. `[ĐIỀN: thời gian lưu trên máy chủ]` / `[FILL IN: server retention period]` → xem mục 8 của `privacy-vi.md`.
   Mặc định hiện tại của mã nguồn là **giữ vô thời hạn** (không có cơ chế xoá theo thời gian), nên phải chốt
   một con số rồi thực thi, hoặc nói thẳng là vô thời hạn.

Tìm nhanh chỗ còn trống:

```bash
grep -n "ĐIỀN:\|FILL IN:" Store/privacy/index.html
```

## 5 bước bật GitHub Pages

Repo: `https://github.com/sown1812/Prototype`

1. Đẩy thư mục `Store/privacy/` lên nhánh **`main`** (Pages không phục vụ nhánh `tft`; hoặc đổi nhánh ở bước 3).
2. Vào repo trên GitHub → **Settings** → **Pages**.
3. Mục **Build and deployment** → Source chọn **Deploy from a branch** → chọn nhánh `main`, thư mục `/ (root)` → **Save**.
4. Đợi 1–2 phút cho lượt deploy đầu chạy xong (xem tab **Actions** nếu muốn theo dõi).
5. Mở URL và kiểm bằng **cửa sổ ẩn danh** (để chắc là công khai, không phải do bạn đang đăng nhập):

```
https://sown1812.github.io/Prototype/Store/privacy/
```

**Repo phải ở chế độ Public.** Repo riêng tư thì Pages chỉ chạy trên gói trả phí, và Play cần URL ai cũng mở được.

Nếu không muốn công khai cả repo game, tạo một repo riêng chỉ chứa trang này (ví dụ `sown1812/privacy`),
URL sẽ là `https://sown1812.github.io/privacy/`.

## Dán vào đâu trong Play Console

- **Policy → App content → Privacy policy** → dán URL ở bước 5.
- Cùng URL đó dán vào **Store listing** nếu Play hỏi lần nữa.

## Kiểm lại khi sửa nội dung

`index.html` và hai tệp `.md` là **hai bản tách rời** — sửa một bên phải sửa bên kia. Trang công khai cố ý
không mang chú thích `file:dòng`; khi mã nguồn đổi (ví dụ thêm trường vào `ProfileStore` hay `TftSeatRecord`),
hãy mở `privacy-vi.md`, lần theo các chú thích đó để kiểm lại từng khẳng định, rồi mới cập nhật `index.html`.
