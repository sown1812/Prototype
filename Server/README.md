# Game server – phòng 4 người, cửa hàng chung

Server C# (ASP.NET Core, WebSocket) dùng **chung code luật chơi** với Unity (`Assets/_Game/Scripts/Logic` + `Net`). Server quyết định mọi thứ; client chỉ gửi thao tác và hiển thị.

## Chạy local
```
dotnet run --project Server/GameServer
# tuỳ chọn: -- --port 5080 --lobby 15 --prep 30 --units <thư mục UnitData>
```
- WebSocket: `ws://localhost:5080/ws` · Kiểm tra: `http://localhost:5080/health` (số quân + mã băm dữ liệu).
- Dữ liệu quân đọc trực tiếp từ `Assets/_Game/Data/Units/*.asset` → **đổi chỉ số trong Unity thì khởi động lại server**. Client so mã băm (`DefsMatch`) để phát hiện lệch.

## Kiểm tra tự động
```
dotnet run --project Server/TestClient -- ws://localhost:5080/ws 4
```
4 client giả chơi hết ván, mô phỏng lại mọi trận và so với kết quả server. Mong đợi: `mismatches=0`.

## Luồng phòng
1. **Lobby:** đủ 4 người hoặc sau `--lobby` giây → thêm bot cho đủ 4.
2. **Prep** (`--prep` giây hoặc mọi người bấm Sẵn sàng): mỗi người mua/bán trên shop riêng nhưng **rút quân từ kho chung** (mỗi loại có số bản giới hạn: tier 1 = 15 … tier 6 = 5).
3. **Battle:** ghép cặp ngẫu nhiên (tránh gặp lại liên tiếp); lẻ người thì 1 người đánh "bóng" của người khác. Thua mất 1/2/3 mạng theo vòng. Client gửi `battle_done` hoặc hết 30 giây → vòng sau.
4. Người cuối còn mạng thắng (tối đa 25 vòng). Người bị loại trả quân về kho.

## Giao thức
Xem `Assets/_Game/Scripts/Net/Protocol.cs` (`MsgType`, `NetMessage`). JSON, mỗi tin một khung WebSocket.

## Deploy (sau)
`dotnet publish Server/GameServer -c Release -o out`, chép `Assets/_Game/Data/Units` vào `out/Units`, chạy `GameServer --port $PORT` sau reverse proxy có TLS (`wss://`). VPS 1 vCPU đủ cho hàng trăm phòng.
