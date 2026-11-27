# PayID Backend — Microservicios

Backend de PayID (identidad digital, documentos y pagos) refactorizado a microservicios a partir de los capítulos IV y V del Trabajo Final de Fundamentos de Arquitectura de Software.

**Stack:** .NET 9 · ASP.NET Core · EF Core 9 + Pomelo (MySQL 8) · MediatR · Polly · Swagger · Kafka · Redis · Ocelot · OpenTelemetry · Docker · GitHub Actions · Azure Container Apps.

| Documento | Contenido |
|---|---|
| [docs/arquitectura.md](docs/arquitectura.md) | Servicios, eventos Kafka y flujos US3 y US5 |
| [docs/openapi/](docs/openapi/README.md) | 46 operaciones de 9 servicios, con verbo, parámetros y ejemplos (`swagger.json` + Markdown) |
| [docs/add/](docs/add/README.md) | Drivers y decisiones ADD (ADR-01 a ADR-09) |
| [docs/decisiones.md](docs/decisiones.md) | Contradicciones del documento y cómo se resolvieron |
| [docs/despliegue-azure.md](docs/despliegue-azure.md) | Despliegue en Azure (Container Apps) y alternativa AKS |
| [docs/evidencias/](docs/evidencias/ejecucion-local.md) | Evidencia de ejecución local |
| [EVIDENCE_PENDING.md](EVIDENCE_PENDING.md) | Lo que falta verificar o integrar |

## Requisitos

- Docker Desktop con Compose v2 (unos 6 GB de RAM libres para los 14 contenedores).
- Opcional: SDK de .NET 9 para compilar y correr las pruebas fuera de Docker. Las pruebas de integración usan Testcontainers y necesitan Docker.
- Opcional: `bash`, `curl` y `python3` para los scripts de `scripts/`.

## Levantar todo con Docker Compose

```bash
# 1. Variables locales (el archivo .env no se versiona)
cp .env.example .env
#    Edita .env: MYSQL_ROOT_PASSWORD, PAYID_DB_PASSWORD y JWT_SECRET (mínimo 32 caracteres)

# 2. Construir y levantar infraestructura, API Gateway y los 9 microservicios
docker compose up -d --build

# 3. Comprobar
docker compose ps
curl http://localhost:8080/health          # API Gateway → Healthy

# 4. Prueba de humo extremo a extremo (registro, login, eventos Kafka, pago idempotente y auditoría)
./scripts/smoke-test.sh                    # en Windows/Git Bash: PYTHON=python ./scripts/smoke-test.sh

# 5. Detener (agrega -v para borrar también los datos de MySQL)
docker compose down
```

La primera construcción tarda varios minutos. Las migraciones de EF Core se aplican solas al arrancar cada servicio, con reintentos mientras MySQL se inicia.

| URL | Qué es |
|---|---|
| http://localhost:8080 | **API Gateway**: entrada única para `/api/v1/*` y `/mobile/v1/*` |
| http://localhost:5101/swagger … http://localhost:5109/swagger | Swagger UI de Identidad, Usuarios, Seguridad, Documentos, Pagos, Notificaciones, Compliance, Académico y Auditoría |
| http://localhost:16686 | Jaeger (trazas de OpenTelemetry) |
| localhost:3307 · localhost:29092 · localhost:6379 | MySQL · Kafka · Redis |

### Ejemplo rápido

```bash
curl -X POST http://localhost:8080/api/v1/users -H 'Content-Type: application/json' \
  -d '{"email":"ana.torres@example.com","fullName":"Ana Torres Quispe","password":"Segura2025"}'
curl -X POST http://localhost:8080/api/v1/auth/login -H 'Content-Type: application/json' \
  -d '{"identifier":"ana.torres@example.com","password":"Segura2025"}'
# Usa el accessToken devuelto: -H "Authorization: Bearer <token>"
```

### Simuladores de servicios externos

No hay credenciales de RENIEC, SUNEDU, la pasarela de pagos ni los operadores de transporte, así que se usan adaptadores simulados (decisión D7):

| Integración | Regla del simulador |
|---|---|
| RENIEC (si `Reniec__BaseUrl` está vacío) | DNI que empieza con `99` → no encontrado · con `55` → RENIEC no disponible (la validación queda `Pending` y se reintenta) · cualquier otro → verificado |
| Pasarela de pagos | `paymentToken` = `tok_declined` → rechazado · `tok_unavailable` → pasarela caída |
| Operador de transporte | Tarjeta que empieza con `0000` → operador caído (se compensa el cobro) |
| Deudas (US6) | Dos deudas deterministas: SAT S/ 85.00 y MTC S/ 120.50 |
| SUNEDU | Código con prefijo `X` → no encontrado · `UNAV` → no disponible (queda `Pending`) · cualquier otro → verificado |

## Estructura

```
src/
  ApiGateway/PayId.ApiGateway/        Ocelot (ocelot.json)
  BuildingBlocks/PayId.Shared/        dominio base, errores → ProblemDetails, outbox + Kafka, JWT, Swagger, OTel, Polly
  Services/<Servicio>/
    PayId.<Servicio>.Domain/          entidades y reglas
    PayId.<Servicio>.Application/     Command / Query / Handler / Dto (MediatR); puertos en Identidad y Pagos
    PayId.<Servicio>.Infrastructure/  EF Core (MySQL), migraciones, adaptadores
    PayId.<Servicio>.Interfaces/      API REST, consumidores Kafka, jobs, Program.cs
tests/
  PayId.Testing/                      WebApplicationFactory + Testcontainers MySQL compartido
  <Servicio>/PayId.<Servicio>.Tests/  Unit/ · Integration/ · Features/ (Gherkin en español con Reqnroll)
deploy/docker/                        Dockerfile multietapa común + init de MySQL
deploy/azure/main.bicep               infraestructura de Azure
scripts/                              smoke-test.sh · export-openapi.sh · openapi_to_markdown.py
```

## Pruebas

```bash
dotnet test PayID.sln                                   # todo (necesita Docker para Testcontainers)
dotnet test tests/Identity/PayId.Identity.Tests         # un servicio
dotnet test PayID.sln --filter "FullyQualifiedName~Features"   # solo BDD
```

Última ejecución local de la solución completa (2026-11-22): **146 pruebas correctas y 0 con error**.

| Proyecto | Pruebas | Historias con escenarios BDD |
|---|---|---|
| Identity | 36 | US1, US3, US16, US22 |
| Documents | 22 | US3, US4, US9, US11, US17 |
| Payments | 28 | US5, US6, US7, US19 |
| Users | 19 | US2 |
| Notifications | 10 | US10, US21 |
| Security | 9 | Dispositivos (Sprint 2) |
| Compliance | 8 | Consentimientos (propuesto) |
| Academic | 7 | Credenciales SUNEDU (propuesto) |
| Audit | 7 | Registro de eventos (propuesto) |

GitHub Actions (`.github/workflows/ci.yml`) ejecuta la compilación y todas las pruebas en cada PR hacia `develop` o `main`. También valida la plantilla Bicep y construye las imágenes Docker.

## Configuración y secretos

No hay secretos en el repositorio. Todo se configura con variables de entorno (en local, `.env`) o con Key Vault (en Azure):

| Variable | Uso |
|---|---|
| `JwtSettings__Secret` | Firma de los JWT (mínimo 32 caracteres; el servicio no arranca con uno más corto) |
| `ConnectionStrings__DefaultConnection` | Base MySQL del servicio |
| `ConnectionStrings__Redis` | Redis (vacío → caché en memoria) |
| `Kafka__BootstrapServers`, `Kafka__SecurityProtocol`, `Kafka__SaslMechanism`, `Kafka__SaslUsername`, `Kafka__SaslPassword` | Kafka local o Event Hubs |
| `Messaging__Transport` | `Kafka` (por defecto) o `InMemory` (pruebas) |
| `OpenTelemetry__OtlpEndpoint` | Exportador OTLP (opcional) |
| `Reniec__BaseUrl` | API real de RENIEC (vacío → simulador) |
| `OfflinePackage__SigningKey` | Clave HMAC del paquete offline (vacío → secreto JWT) |

## Flujo de trabajo (GitFlow)

- `main`: versiones liberadas. `develop`: integración. Nunca se hace push directo a ninguna de las dos.
- `feature/<historias>-<contexto>` → PR a `develop` (con CI en verde) → `release/x.y.z` → PR a `main`.
- Commits con Conventional Commits: `feat(scope): USx …`, `fix(...)`, `docs: …`, `chore(...)`.
- Despliegue: al hacer merge a `main` se ejecuta `.github/workflows/deploy-azure.yml` (ver [docs/despliegue-azure.md](docs/despliegue-azure.md)).
