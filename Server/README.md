# Game server – TFT 8 người (/tft) + bản SAP 4 người cũ (/ws)

Server C# (ASP.NET Core, WebSocket) dùng **chung code luật chơi** với Unity (`Assets/_Game/Scripts/Logic` + `Net`). Server quyết định mọi thứ; client chỉ gửi thao tác và hiển thị.

## Chạy local
```
dotnet run --project Server/GameServer
# tuỳ chọn: -- --port 5080 --lobby 15 --prep 30 --units <thư mục UnitData>
```
- WebSocket: `ws://localhost:5080/ws` · Kiểm tra: `http://localhost:5080/health` (số quân + mã băm dữ liệu).
- Dữ liệu quân đọc trực tiếp từ `Assets/_Game/Data/Units/*.asset` → **đổi chỉ số trong Unity thì khởi động lại server**. Client so mã băm (`DefsMatch`) để phát hiện lệch.

## TFT 8 người (giao thức v2, `/tft`)
- WebSocket `ws://localhost:5080/tft`. Giao thức: `Assets/_Game/Scripts/Net/TftProtocol.cs` (`TftMessage`, `TftMsgType`, `TftNet`). Code phòng: `TftRoom.cs`.
- Luồng: sảnh (đủ 8 người thật hoặc sau `--tft-lobby` giây; phòng riêng: chủ phòng `start_room`) → bot lấp chỗ → Prep (`--tft-prep` giây, mặc định 30, hoặc mọi người thật Sẵn sàng) → server chạy `TftMatch.EndPrep`, gửi `combat` (nhật ký đã mô phỏng) cho từng người → mọi người gửi `combat_done` hoặc hết thời lượng trận + 5 giây → `FinishRound` → Prep … → `game_over`.
- Brain cho tướng của **mọi** người trong phòng: `--tft-brain rule|utility|rl` (biến `TFT_BRAIN`, mặc định utility). RL đọc `Assets/_Game/Data/Tft/combat-l2.json` (bản deploy: `./Tft/combat-l2.json`, hoặc `--rl-model`). Bot: `--tft-bots easy|normal|hard`.
- Kết nối lại bằng token, xem trận khi đã bị loại (`spectate` + `targetId`), chống spam, rank Elo (chỉ phòng nhanh) dùng chung cơ chế với bản SAP nhưng **lưu riêng** ở `<data>/tft/`. `GET /tft/leaderboard?top=50`.
- Telemetry: `<data>/telemetry/tft-games-YYYYMMDD.jsonl` (hạng, cấp, tướng và tộc/hệ cuối ván từng ghế) để so với BalanceSim ở M10.
- Kiểm tra (server chạy sẵn, nên đặt `--tft-lobby 2`):
```
dotnet run --project Server/TestClient -- tft ws://localhost:5080/tft 8          # 8 người giả chơi hết ván
dotnet run --project Server/TestClient -- tft-load ws://localhost:5080/tft 4     # 4 phòng × 8 người song song, đo CPU server
dotnet run --project Server/TestClient -- tft-reconnect ws://localhost:5080/tft  # người 1 rớt mạng ở vòng 4 rồi vào lại
dotnet run --project Server/TestClient -- tft-private ws://localhost:5080/tft 3  # phòng riêng bằng mã, bot lấp 5 chỗ
```
Mong đợi `exit=0`, `serverErrors=0`, `badCombats=0` (mỗi trận nhận được đều được giải mã và kiểm tra End/Uid).

## Kiểm tra tự động
```
dotnet run --project Server/TestClient -- quick ws://localhost:5080/ws 4   # tìm trận nhanh, so kết quả mô phỏng
dotnet run --project Server/TestClient -- rooms                          # phòng riêng bằng mã + chủ phòng bắt đầu
dotnet run --project Server/TestClient -- reconnect                      # rớt mạng giữa ván rồi vào lại bằng token
dotnet run --project Server/TestClient -- spam                           # 300 tin liên tục, server vẫn sống
dotnet run --project Server/TestClient -- rank                           # 2 người có hồ sơ chơi xong → điểm, hồ sơ, bảng xếp hạng
```
Mong đợi: `exit=0`, `mismatches=0`.

## Phòng riêng, kết nối lại, xem trận
- **Phòng riêng:** `create_room` → mã 6 ký tự (trong `lobby.roomId`), bạn bè `join_room` bằng mã (không phân biệt hoa thường). Chủ phòng `start_room` để bắt đầu sớm (bot lấp chỗ), đủ 4 người thì tự bắt đầu sau 3 giây, quá 20 phút chưa bắt đầu thì huỷ.
- **Kết nối lại:** `welcome` trả `token`; client gửi lại token trong `hello` → server trả `rejoined` rồi gửi lại trạng thái (và trận nếu đang ở pha Battle). Trong lúc rớt mạng, đội hình vẫn đánh và người chơi được coi là "sẵn sàng".
- **Xem trận:** người đã bị loại tự nhận trận của người còn nhiều máu nhất (`battle.spectating = true`, `subjectName`); đổi người xem bằng `spectate` + `targetId`.
- **Chống spam:** 20 tin/giây (dồn tối đa 40), vượt quá bị bỏ; spam liên tục (>200 tin bị bỏ) thì ngắt kết nối.

## Rank / MMR + lịch sử trận
- Client gửi `profile` (khoá ngẫu nhiên, tạo 1 lần/thiết bị – `OnlineSession.ProfileKey`) trong `hello`. Server chỉ lưu id công khai = 10 ký tự đầu SHA-256 của khoá. Không phải tài khoản: xoá PlayerPrefs là mất hồ sơ.
- **Chỉ phòng nhanh tính rank** (phòng riêng dễ dàn xếp, vẫn ghi lịch sử). Elo theo cặp trên hạng cuối ván (`Game.Logic.Rating`, K = 40 chia cho 3 cặp), bot cố định 1000, khởi điểm 1000. Bậc: Đồng < 900 ≤ Bạc < 1100 ≤ Vàng < 1300 ≤ Bạch kim < 1500 ≤ Kim cương < 1700 ≤ Cao thủ.
- `game_over.result` có `ratingBefore`, `ratingAfter`, `tier`; `standings[].rating` = điểm sau ván. Lobby gửi `players[].rating`.
- Tin `get_profile` → `profile` (`profileInfo`: điểm, bậc, hạng, số ván, 10 ván gần nhất); `get_leaderboard` → `leaderboard` (top 20). Không cần ở trong phòng.
- HTTP: `GET /leaderboard?top=50`, `GET /history?limit=20`.
- Lưu ở `--data <thư mục>` (mặc định `./data`, hoặc biến môi trường `DATA_DIR`): `profiles.json`, `history.json` (1000 ván gần nhất), ghi đè nguyên tử sau mỗi ván. **Render free không có ổ đĩa bền** – dữ liệu mất khi deploy lại / ngủ dậy; cần Persistent Disk (gói trả phí) hoặc VPS.
- Kiểm tra: `dotnet run --project Server/TestClient -- rank`.

## Luồng phòng
1. **Lobby:** đủ 4 người hoặc sau `--lobby` giây → thêm bot cho đủ 4.
2. **Prep** (`--prep` giây hoặc mọi người bấm Sẵn sàng): mỗi người mua/bán trên shop riêng nhưng **rút quân từ kho chung** (mỗi loại có số bản giới hạn: tier 1 = 15 … tier 6 = 5).
3. **Battle:** ghép cặp ngẫu nhiên (tránh gặp lại liên tiếp); lẻ người thì 1 người đánh "bóng" của người khác. Thua mất 1/2/3 mạng theo vòng. Client gửi `battle_done` hoặc hết 30 giây → vòng sau.
4. Người cuối còn mạng thắng (tối đa 25 vòng). Người bị loại trả quân về kho.

## Giao thức
Xem `Assets/_Game/Scripts/Net/Protocol.cs` (`MsgType`, `NetMessage`). JSON, mỗi tin một khung WebSocket.

## Deploy miễn phí (Render)
Repo đã có sẵn `render.yaml` + `Server/Dockerfile` + `.dockerignore`.
1. Đăng nhập https://render.com bằng GitHub (gói free không cần thẻ).
2. **New → Blueprint** → chọn repo này → Apply. Render tự build Docker và chạy.
3. Server ở `https://zodiac-battler-server.onrender.com` (tên có thể khác) → client dùng `wss://<tên>.onrender.com/ws`.
4. Mỗi lần push lên `main`, Render tự deploy lại.

Giới hạn gói free: ngủ sau 15 phút không có kết nối (lần vào đầu chờ ~30–60 giây), 512 MB RAM, 750 giờ/tháng. Đủ cho thử nghiệm. Khi có người chơi thật: nâng gói Starter (~7 USD/tháng, không ngủ) hoặc VPS.

Tự host: `dotnet publish Server/GameServer -c Release -o out`, chép `Assets/_Game/Data/Units` vào `out/Units`, chạy `PORT=8080 dotnet out/GameServer.dll` sau reverse proxy có TLS.

## Bản cân bằng (remote config) + A/B + telemetry
Đổi số cân bằng **không cần cập nhật app**: server đọc file config (định dạng `Tools/Balance/configs/*.json` của BalanceSim – chỉ số quân, Value/Count kỹ năng, kinh tế) và gửi xuống client khi vào phòng (tin `balance` + `defsHash` sau khi áp). Client (`OnlineSession.ApplyBalance`) áp vào Defs/Abilities/Economy trước khi dự đoán shop và mô phỏng lại trận → kết quả vẫn khớp server.
- Mặc định: `Assets/_Game/Data/Balance/balance.json` (Unity: menu **Game ▸ Balance ▸ Import config** ghi file này), bản deploy: `./Balance/balance.json`. Không có file = dữ liệu gốc.
- `--balance <file>` / `BALANCE_FILE`; nhánh B: `--balance-b <file> --ab 0.3` / `BALANCE_B_FILE`, `AB_RATIO` – phòng nhanh vào B với xác suất 0.3, phòng riêng luôn A.
- `GET /balance`: phiên bản + mã băm từng nhánh. `POST /admin/balance/reload` (header `X-Admin-Token: $ADMIN_TOKEN`; không đặt `ADMIN_TOKEN` thì tắt) đọc lại file – phòng mới dùng bản mới, phòng đang chơi giữ bản cũ.
- **Telemetry:** mỗi ván xong ghi một dòng vào `<DATA_DIR>/telemetry/games-YYYYMMDD.jsonl` – cùng schema `games.jsonl` của BalanceSim + `variant`, `balanceVersion`, `humans`; id ghế p0–p3, không có tên/khoá hồ sơ. Tắt: `--no-telemetry` / `TELEMETRY=0`. Phân tích: `Tools/Balance/README.md` (B10).
- Kiểm tra: chạy server với `--balance-b <config đã đổi> --ab 1` rồi `TestClient quick` – `mismatches=0` nghĩa là client áp bản cân bằng và mô phỏng lại khớp server; `balanceMsgs` = số lần nhận bản cân bằng.

## Deploy VPS (wss:// thật, dữ liệu bền)
Cần: VPS Ubuntu/Debian có SSH, tên miền có A record trỏ về IP VPS, cổng 80/443 mở.
```bash
Server/deploy/deploy.sh <user@host> <domain> [ssh_key]
```
Script gói đúng phần server cần từ commit hiện tại (`git archive HEAD`), chép lên `~/zodiac-server`, cài Docker nếu thiếu, tạo `Server/deploy/.env` (ADMIN_TOKEN ngẫu nhiên, chỉ nằm trên VPS) rồi `docker compose up -d --build`: game server + Caddy (tự xin chứng chỉ Let's Encrypt). Xong: client dùng `wss://<domain>/ws`.
- Dữ liệu rank/lịch sử/telemetry nằm trong volume `game-data` – deploy lại không mất.
- Đổi bản cân bằng khi đang chạy: chép file vào `~/zodiac-server/Server/deploy/live/`, đặt `BALANCE_FILE=/live/<file>.json` trong `.env`, `docker compose … up -d`; hoặc ghi đè file đó rồi `curl -X POST -H "X-Admin-Token: …" https://<domain>/admin/balance/reload`.
- Lấy telemetry về máy: `ssh <host> 'docker run --rm -v zodiac-server_game-data:/d alpine tar -cz -C /d telemetry' | tar -xz -C Tools/Balance/runs/live-raw`.
