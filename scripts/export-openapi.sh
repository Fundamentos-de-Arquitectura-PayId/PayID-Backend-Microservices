#!/usr/bin/env bash
# Descarga el swagger.json de cada microservicio levantado con docker compose y regenera el Markdown.
# Uso: docker compose up -d --build && ./scripts/export-openapi.sh
set -euo pipefail
cd "$(dirname "$0")/.."
OUT=docs/openapi
mkdir -p "$OUT"
# Puertos publicados en docker-compose.yml
declare -A PORTS=([identity]=5101 [users]=5102 [security]=5103 [documents]=5104 [payments]=5105
                  [notifications]=5106 [compliance]=5107 [academic]=5108 [audit]=5109)
for svc in "${!PORTS[@]}"; do
  curl -fsS "http://localhost:${PORTS[$svc]}/swagger/v1/swagger.json" -o "$OUT/$svc.swagger.json"
  echo "OK $svc"
done
"${PYTHON:-python3}" scripts/openapi_to_markdown.py "$OUT"
