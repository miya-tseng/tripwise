#!/usr/bin/env bash
set -euo pipefail

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
API_PORT="${E2E_API_PORT:-5023}"
WEB_PORT="${E2E_WEB_PORT:-5174}"
DATABASE="tripwise_e2e"
LOGS="$ROOT/.e2e"

export ConnectionStrings__Default="Host=localhost;Port=5432;Database=$DATABASE;Username=tripwise;Password=tripwise"
export ASPNETCORE_ENVIRONMENT=Development
export ExchangeRates__Provider=Fake
export GooglePlaces__Provider=Fake
export Gemini__Provider=Fake

mkdir -p "$LOGS"
cd "$ROOT"

docker compose up -d --wait db > /dev/null
docker exec tripwise-db psql -U tripwise -d postgres -qc "DROP DATABASE IF EXISTS $DATABASE WITH (FORCE);"
docker exec tripwise-db psql -U tripwise -d postgres -qc "CREATE DATABASE $DATABASE;"

dotnet tool restore > /dev/null
dotnet build backend/TripWise.Api -v quiet -nologo > "$LOGS/build.log"
dotnet ef database update --project backend/TripWise.Infrastructure --startup-project backend/TripWise.Api --no-build > "$LOGS/migrate.log"

pids=()
cleanup() {
  for pid in "${pids[@]}"; do
    pkill -P "$pid" 2> /dev/null || true
    kill "$pid" 2> /dev/null || true
  done
}
trap cleanup EXIT

ASPNETCORE_URLS="http://localhost:$API_PORT" \
  dotnet run --project backend/TripWise.Api --no-build --no-launch-profile > "$LOGS/api.log" 2>&1 &
pids+=($!)

(cd frontend && TRIPWISE_API_URL="http://localhost:$API_PORT" \
  npm run dev -- --port "$WEB_PORT" --strictPort > "$LOGS/web.log" 2>&1) &
pids+=($!)

for _ in $(seq 1 60); do
  if curl -sf "http://localhost:$WEB_PORT/" > /dev/null \
    && curl -sf "http://localhost:$WEB_PORT/api/auth/providers" > /dev/null; then
    break
  fi
  sleep 2
done

E2E_MAIL_LOG="$LOGS/api.log" E2E_BASE_URL="http://localhost:$WEB_PORT" dotnet test backend/TripWise.E2ETests "$@"
