#!/usr/bin/env bash
# Deploy game server lên VPS (Ubuntu/Debian) bằng Docker Compose + Caddy (wss:// tự động).
#   Server/deploy/deploy.sh <user@host> <domain> [ssh_key]
# Chỉ gửi những gì server cần (git archive HEAD – code đã commit), không gửi cả repo Unity.
# Lần đầu: cài Docker nếu chưa có, tạo .env (ADMIN_TOKEN ngẫu nhiên). Các lần sau: cập nhật code, build lại, giữ dữ liệu.
set -euo pipefail

TARGET="${1:?Cách dùng: deploy.sh <user@host> <domain> [ssh_key]}"
DOMAIN="${2:?Thiếu domain (A record phải trỏ về IP của VPS)}"
KEY="${3:-}"
SSH_OPTS=(-o StrictHostKeyChecking=accept-new -o ConnectTimeout=15)
[ -n "$KEY" ] && SSH_OPTS+=(-i "$KEY")
REMOTE_DIR='~/zodiac-server'

cd "$(git rev-parse --show-toplevel)"
PKG="$(mktemp -t zodiac-XXXXXX).tar.gz"
git archive --format=tar.gz -o "$PKG" HEAD \
  Assets/_Game/Scripts/Logic Assets/_Game/Scripts/Net Assets/_Game/Data/Units Assets/_Game/Data/Balance \
  Server/GameServer Server/Dockerfile Server/deploy .dockerignore
echo "Gói $(du -h "$PKG" | cut -f1) từ commit $(git rev-parse --short HEAD)"

scp "${SSH_OPTS[@]}" "$PKG" "$TARGET:/tmp/zodiac.tar.gz"
rm -f "$PKG"

ssh "${SSH_OPTS[@]}" "$TARGET" "DOMAIN='$DOMAIN' REMOTE_DIR=$REMOTE_DIR bash -s" <<'REMOTE'
set -euo pipefail
SUDO=""; [ "$(id -u)" -ne 0 ] && SUDO="sudo"
if ! command -v docker >/dev/null 2>&1; then
  echo "Cài Docker…"
  curl -fsSL https://get.docker.com | $SUDO sh
  $SUDO usermod -aG docker "$(id -un)" || true
fi
DOCKER="docker"; docker info >/dev/null 2>&1 || DOCKER="$SUDO docker"

eval mkdir -p "$REMOTE_DIR"
eval cd "$REMOTE_DIR"
tar -xzf /tmp/zodiac.tar.gz && rm -f /tmp/zodiac.tar.gz
mkdir -p Server/deploy/live
if [ ! -f Server/deploy/.env ]; then
  TOKEN="$(head -c 24 /dev/urandom | base64 | tr -dc 'A-Za-z0-9' | head -c 32)"
  printf 'DOMAIN=%s\nADMIN_TOKEN=%s\nAB_RATIO=0.5\nTELEMETRY=1\n' "$DOMAIN" "$TOKEN" > Server/deploy/.env
  chmod 600 Server/deploy/.env
  echo "Đã tạo Server/deploy/.env (ADMIN_TOKEN ngẫu nhiên – xem trên VPS: cat $REMOTE_DIR/Server/deploy/.env)"
else
  sed -i "s/^DOMAIN=.*/DOMAIN=$DOMAIN/" Server/deploy/.env
fi
# Mở cổng web nếu có ufw.
if command -v ufw >/dev/null 2>&1 && $SUDO ufw status | grep -q "Status: active"; then
  $SUDO ufw allow 80/tcp >/dev/null; $SUDO ufw allow 443/tcp >/dev/null; $SUDO ufw allow 443/udp >/dev/null
fi
$DOCKER compose -f Server/deploy/docker-compose.yml --env-file Server/deploy/.env up -d --build
$DOCKER compose -f Server/deploy/docker-compose.yml --env-file Server/deploy/.env ps
REMOTE

echo "Chờ server + chứng chỉ TLS…"
for i in $(seq 1 30); do
  if curl -fsS "https://$DOMAIN/health" 2>/dev/null; then
    echo; echo "✓ Sẵn sàng: wss://$DOMAIN/ws  (client: nhập địa chỉ này ở màn bắt đầu)"
    exit 0
  fi
  sleep 5
done
echo "⚠ Chưa gọi được https://$DOMAIN/health – kiểm tra DNS (A record), cổng 80/443, log: ssh $TARGET 'cd $REMOTE_DIR && docker compose -f Server/deploy/docker-compose.yml logs --tail 50'"
exit 1
