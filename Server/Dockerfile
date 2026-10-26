# Build từ thư mục gốc repo: docker build -f Server/Dockerfile .
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY Assets/_Game/Scripts/Logic Assets/_Game/Scripts/Logic
COPY Assets/_Game/Scripts/Net Assets/_Game/Scripts/Net
COPY Server/GameServer Server/GameServer
RUN dotnet publish Server/GameServer -c Release -o /out

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /out .
# Dữ liệu quân dùng chung với client Unity.
COPY Assets/_Game/Data/Units ./Units
# Bản cân bằng mặc định (B1 xuất từ Unity). Đổi số không cần cập nhật app: đặt BALANCE_FILE hoặc POST /admin/balance/reload.
COPY Assets/_Game/Data/Balance ./Balance
# Model RL (L2) cho phòng TFT khi chạy --tft-brain rl / TFT_BRAIN=rl.
COPY Assets/_Game/Data/Tft/combat-l2.json ./Tft/combat-l2.json
ENV PORT=8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "GameServer.dll"]
