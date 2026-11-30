#!/usr/bin/env bash
# Despliegue manual de PayID en Azure Container Apps desde Azure Cloud Shell.
# Alternativa al workflow "Deploy Azure" cuando no hay credenciales OIDC configuradas en GitHub.
#
# Uso (en Cloud Shell, dentro del repositorio clonado):
#   RG=rg-payid LOCATION=centralus MYSQL_LOCATION=canadacentral ./scripts/deploy-azure-cloudshell.sh [infra|images|apps|smoke|all]
#
# Los secretos (contraseña de MySQL y secreto JWT) se generan una sola vez y se guardan en
# $SECRETS con permisos 600; nunca se imprimen ni se versionan. Además quedan en Key Vault.
set -euo pipefail

RG=${RG:-rg-payid}
LOCATION=${LOCATION:-eastus2}
TAG=${TAG:-$(git rev-parse --short HEAD)}
SECRETS=${SECRETS:-$HOME/.payid-azure.env}
LOG=${LOG:-$HOME/payid-deploy.log}
STEP=${1:-all}

say() { echo "==> $*" | tee -a "$LOG"; }

if [ ! -f "$SECRETS" ]; then
  umask 077
  {
    echo "MYSQL_ADMIN_PASSWORD='Pd$(openssl rand -hex 12)!x'"
    echo "JWT_SECRET='$(openssl rand -hex 32)'"
  } > "$SECRETS"
fi
# shellcheck disable=SC1090
source "$SECRETS"
PARAMS=(mysqlAdminPassword="$MYSQL_ADMIN_PASSWORD" jwtSecret="$JWT_SECRET" mysqlLocation="${MYSQL_LOCATION:-$LOCATION}" database="${DATABASE:-flexible}")

acr_name() { az acr list -g "$RG" --query "[0].name" -o tsv; }

infra() {
  say "Validando la plantilla"
  az bicep build -f deploy/azure/main.bicep --stdout > /dev/null
  say "Grupo de recursos $RG en $LOCATION"
  az group create -n "$RG" -l "$LOCATION" -o none
  say "Infraestructura (VNet, ACR, MySQL, Redis, Key Vault, entorno): 10-20 minutos"
  az deployment group create -g "$RG" -n payid-infra -f deploy/azure/main.bicep \
    -p deployApps=false "${PARAMS[@]}" -o none
  say "Infraestructura lista. ACR: $(acr_name)"
}

images() {
  local acr; acr=$(acr_name)
  say "Imagen de Kafka al ACR $acr"
  az acr import -n "$acr" --source docker.io/apache/kafka:3.8.1 --image apache/kafka:3.8.1 --force -o none
  if [ "${DATABASE:-flexible}" = container ]; then
    say "Imagen de MySQL al ACR $acr"
    az acr import -n "$acr" --source docker.io/library/mysql:8.0 --image library/mysql:8.0 --force -o none
  fi
  build() {
    say "Construyendo payid-$1:$TAG con ACR Tasks"
    az acr build -r "$acr" -t "payid-$1:$TAG" -f deploy/docker/Dockerfile.service \
      --build-arg PROJECT="$2" --build-arg ASSEMBLY="$3" --no-logs -o none .
  }
  build gateway src/ApiGateway/PayId.ApiGateway/PayId.ApiGateway.csproj PayId.ApiGateway
  for svc in Identity Users Security Documents Payments Notifications Compliance Academic Audit; do
    build "${svc,,}" "src/Services/$svc/PayId.$svc.Interfaces/PayId.$svc.Interfaces.csproj" "PayId.$svc.Interfaces"
  done
  say "Imágenes en el ACR:"
  az acr repository list -n "$acr" -o tsv | tee -a "$LOG"
}

apps() {
  say "Container Apps (kafka, 9 servicios internos y gateway público) con la etiqueta $TAG"
  local url
  url=$(az deployment group create -g "$RG" -n payid-apps -f deploy/azure/main.bicep \
    -p deployApps=true imageTag="$TAG" "${PARAMS[@]}" \
    --query properties.outputs.gatewayUrl.value -o tsv)
  say "GATEWAY_URL=$url"
}

smoke() {
  local url
  url=$(az deployment group show -g "$RG" -n payid-apps --query properties.outputs.gatewayUrl.value -o tsv)
  say "Smoke test contra $url"
  for _ in $(seq 1 30); do
    if curl -fsS "$url/health" | tee -a "$LOG"; then echo | tee -a "$LOG"; break; fi
    sleep 10
  done
  ./scripts/smoke-test.sh "$url" | tee -a "$LOG"
  az containerapp list -g "$RG" --query "[].{app:name, estado:properties.runningStatus, fqdn:properties.configuration.ingress.fqdn}" -o table | tee -a "$LOG"
}

case "$STEP" in
  infra) infra ;;
  images) images ;;
  apps) apps ;;
  smoke) smoke ;;
  all) infra; images; apps; smoke ;;
  *) echo "Paso desconocido: $STEP" >&2; exit 2 ;;
esac
