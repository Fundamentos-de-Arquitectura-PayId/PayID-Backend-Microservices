#!/usr/bin/env bash
# Prueba de humo extremo a extremo contra el API Gateway (docker compose o Azure).
# Uso: ./scripts/smoke-test.sh [URL_GATEWAY]   (por defecto http://localhost:8080)
# Requiere: curl y python3 (solo para leer JSON).
set -euo pipefail

GW="${1:-http://localhost:8080}"
RUN_ID="$(date +%s)$RANDOM"
EMAIL="smoke.${RUN_ID}@payid.test"
PASSWORD="Smoke${RUN_ID}a"
PASS=0
FAIL=0

PY="${PYTHON:-python3}"
json() { "$PY" -c "import json,sys; d=json.load(sys.stdin); print(eval(sys.argv[1], {'d': d}))" "$1"; }
check() {
  if [ "$2" = "$3" ]; then echo "  OK   $1 ($2)"; PASS=$((PASS + 1)); else echo "  FAIL $1 (esperado $3, obtenido $2)"; FAIL=$((FAIL + 1)); fi
}
# Reintenta mientras los eventos viajan por Kafka entre microservicios.
eventually() {
  local name="$1" expected="$2" cmd="$3" got=""
  for _ in $(seq 1 30); do got="$(eval "$cmd" 2>/dev/null || true)"; [ "$got" = "$expected" ] && break; sleep 2; done
  check "$name" "$got" "$expected"
}

echo "Gateway: $GW"
check "GET /health" "$(curl -s -o /dev/null -w '%{http_code}' "$GW/health")" 200

echo "Identidad"
code=$(curl -s -o /tmp/payid_user.json -w '%{http_code}' -X POST "$GW/api/v1/users" -H 'Content-Type: application/json' \
  -d "{\"email\":\"$EMAIL\",\"fullName\":\"Prueba Humo\",\"password\":\"$PASSWORD\"}")
check "POST /api/v1/users" "$code" 201
USER_ID=$(json "d['id']" < /tmp/payid_user.json)

curl -s -X POST "$GW/api/v1/auth/login" -H 'Content-Type: application/json' \
  -d "{\"identifier\":\"$EMAIL\",\"password\":\"$PASSWORD\"}" > /tmp/payid_login.json
TOKEN=$(json "d['accessToken']" < /tmp/payid_login.json)
check "POST /api/v1/auth/login (token emitido)" "$([ -n "$TOKEN" ] && echo yes)" yes
AUTH=(-H "Authorization: Bearer $TOKEN")

echo "Eventos UserRegistered por Kafka"
eventually "Usuarios crea el perfil" 200 "curl -s -o /dev/null -w '%{http_code}' ${AUTH[*]@Q} $GW/api/v1/users/$USER_ID/profile"

echo "Compliance"
check "GET /api/v1/compliance/consents" "$(curl -s -o /dev/null -w '%{http_code}' "${AUTH[@]}" "$GW/api/v1/compliance/consents")" 200

echo "Pagos (recarga idempotente)"
curl -s -X POST "$GW/api/v1/wallet/cards" "${AUTH[@]}" -H 'Content-Type: application/json' \
  -d '{"cardNumber":"1234567890123456","operator":"Metropolitano","alias":"Humo"}' > /tmp/payid_card.json
CARD_ID=$(json "d['id']" < /tmp/payid_card.json)
KEY="smoke-$RUN_ID"
BODY="{\"cardId\":\"$CARD_ID\",\"amount\":20,\"method\":\"Card\",\"paymentToken\":\"tok_visa_4242\"}"
check "POST /api/v1/payments/top-ups" "$(curl -s -o /dev/null -w '%{http_code}' -X POST "$GW/api/v1/payments/top-ups" "${AUTH[@]}" -H "Idempotency-Key: $KEY" -H 'Content-Type: application/json' -d "$BODY")" 201
check "POST top-ups repetido (idempotente)" "$(curl -s -o /dev/null -w '%{http_code}' -X POST "$GW/api/v1/payments/top-ups" "${AUTH[@]}" -H "Idempotency-Key: $KEY" -H 'Content-Type: application/json' -d "$BODY")" 200

echo "Notificaciones y Auditoría (eventos PaymentCompleted por Kafka)"
eventually "Notificaciones registra el pago" True \
  "curl -s ${AUTH[*]@Q} $GW/api/v1/notifications/unread-count | json \"d['unread'] > 0\""
eventually "Auditoría registra UserRegistered" 1 \
  "curl -s ${AUTH[*]@Q} '$GW/api/v1/audit/events?eventType=UserRegistered' | json \"d['total']\""
eventually "Auditoría registra PaymentCompleted" 1 \
  "curl -s ${AUTH[*]@Q} '$GW/api/v1/audit/events?eventType=PaymentCompleted' | json \"d['total']\""

echo
echo "Resultado: $PASS correctas, $FAIL con error"
[ "$FAIL" -eq 0 ]
