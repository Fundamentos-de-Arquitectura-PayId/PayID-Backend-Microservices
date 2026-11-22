# Despliegue en Azure

> **Estado:** la plantilla y el workflow están listos, pero **todavía no se ejecutaron contra una suscripción**. No hay URL pública ni capturas; ver [EVIDENCE_PENDING.md](../EVIDENCE_PENDING.md).
> La CI valida la plantilla en cada PR (`az bicep build`, job `bicep`) y construye todas las imágenes (job `docker-images`).

## Recursos (`deploy/azure/main.bicep`)

| Recurso | Servicio de Azure | Uso |
|---|---|---|
| `payidacr<sufijo>` | Azure Container Registry (Basic) | Imágenes `payid-<servicio>:<sha>` |
| `payid-env` | Azure Container Apps Environment + Log Analytics | Gateway público y nueve servicios internos (mín. 1 y máx. 3 réplicas) |
| `payid-mysql-<sufijo>` | Azure Database for MySQL Flexible Server 8.0 (B1ms) | Nueve bases `payid_<servicio>` |
| `payid-events-<sufijo>` | Event Hubs con Kafka habilitado (Premium por defecto; ver D10 en decisiones.md) | Tópicos `payid.*` por SASL_SSL en el puerto 9093 |
| `payid-redis-<sufijo>` | Azure Cache for Redis (Basic C0, solo TLS) | Refresh tokens y caché |
| `payid-kv-<sufijo>` | Key Vault (RBAC) | `jwt-secret`, `kafka-connection`, `redis-connection`, `db-<servicio>` |
| `payid-apps-id` | Identidad administrada asignada por el usuario | `AcrPull` en ACR y `Key Vault Secrets User` en Key Vault |

Las Container Apps no reciben secretos en texto plano: los leen de Key Vault con la identidad administrada.

## Configuración previa (una sola vez, la hace el equipo)

1. Crear un registro de aplicación en Microsoft Entra ID con una **credencial federada** para GitHub Actions:
   - Repositorio `Fundamentos-de-Arquitectura-PayId/PayID-Backend-Microservices`.
   - Entorno `azure`.
2. Asignarle el rol **Owner** sobre el grupo de recursos, o **Contributor + User Access Administrator**, porque la plantilla crea asignaciones de rol.
3. En GitHub → Settings → Secrets and variables → Actions, crear:
   - **Secretos:** `AZURE_CLIENT_ID`, `AZURE_TENANT_ID`, `AZURE_SUBSCRIPTION_ID`, `MYSQL_ADMIN_PASSWORD` y `JWT_SECRET` (mínimo 32 caracteres).
   - **Variables:** `AZURE_RESOURCE_GROUP` (por ejemplo `rg-payid`) y `AZURE_LOCATION` (por ejemplo `eastus2`).
4. Crear el entorno `azure` en GitHub (Settings → Environments). Opcionalmente, con aprobación manual.

## Pipeline (`.github/workflows/deploy-azure.yml`)

Se ejecuta al hacer push a `main` (merge de `release/*`) o manualmente con *Run workflow*.

1. **test:** `dotnet test` de toda la solución.
2. **Infraestructura:** `main.bicep` con `deployApps=false`. Crea ACR, MySQL, Event Hubs, Redis, Key Vault y el entorno.
3. **Build y push:** diez imágenes con `deploy/docker/Dockerfile.service` y la etiqueta del SHA del commit.
4. **Apps:** `main.bicep` con `deployApps=true` e `imageTag=<sha>`. El resumen del job muestra la URL del gateway.
5. **Smoke test:** `GET <gateway>/health`. Para la prueba completa: `./scripts/smoke-test.sh https://<gateway>`.

## Despliegue manual (alternativa al pipeline)

```bash
az login
az group create -n rg-payid -l eastus2
az deployment group create -g rg-payid -f deploy/azure/main.bicep \
  -p deployApps=false mysqlAdminPassword='<secreto>' jwtSecret='<secreto-32+>'
ACR=$(az deployment group show -g rg-payid -n main --query properties.outputs.acrName.value -o tsv)
az acr login -n $ACR
# construir y publicar las imágenes como en el workflow, luego:
az deployment group create -g rg-payid -f deploy/azure/main.bicep \
  -p deployApps=true imageTag=<tag> mysqlAdminPassword='<secreto>' jwtSecret='<secreto-32+>'
```

## Alternativa AKS

La sección 5.2.4 del TF propone AKS. Para usarlo:

1. Reemplazar el entorno de Container Apps por `Microsoft.ContainerService/managedClusters` con el add-on de Key Vault (Secrets Store CSI Driver) y la identidad de kubelet con `AcrPull`.
2. Crear un `Deployment` y un `Service` (ClusterIP) por microservicio, y un `Ingress` (NGINX o Application Gateway) solo para `api-gateway`.
3. En `ocelot.json` se mantiene el puerto 8080: en AKS los Services exponen el puerto del contenedor, así que no se usa `Gateway__DownstreamPort`.
4. En el workflow, cambiar el paso **Apps** por `azure/aks-set-context` + `kubectl apply`.

Se eligió Container Apps porque no exige administrar nodos, ingress ni certificados TLS. Además, para diez contenedores pequeños cuesta bastante menos que un clúster AKS con al menos dos nodos.

## Costos y limpieza

```bash
az group delete -n rg-payid --yes
```

El componente más caro es Event Hubs Premium. Para una demo corta puede usarse `eventHubsSku=Standard`, siempre que los tópicos se repartan para no superar 10 por namespace.
