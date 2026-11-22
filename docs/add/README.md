# Decisiones de diseño (ADD) en el código

Las iteraciones de Attribute-Driven Design se basan en la sección 4.3 del TF. Aquí se registran como ADR breves: la decisión, el driver que atiende y dónde se ve en el código.
Las contradicciones del documento están en [../decisiones.md](../decisiones.md).

## Drivers

| Driver | Tipo | Cómo se verifica |
|---|---|---|
| Disponibilidad de pagos y recargas aunque falle un tercero | Atributo de calidad | Pruebas de US5: compensación con el operador caído (`0000…`) y pasarela rechazada o caída |
| Seguridad: autenticación, bloqueo y protección de datos personales | Atributo de calidad | US16, US22 (bloqueo tras 5 intentos) y consentimientos de la Ley 29733 |
| Escalabilidad y despliegue independiente por bounded context | Atributo de calidad | Una imagen y una base por servicio; `docker compose up` y Container Apps |
| Consistencia entre servicios sin transacciones distribuidas | Restricción técnica | Outbox, eventos idempotentes y pruebas BDD que verifican los eventos publicados |
| Uso sin conexión de documentos | Requisito funcional (US11) | Paquete firmado con HMAC, vigente 72 h |
| Trazabilidad y auditoría | Atributo de calidad | Servicio de Auditoría y OpenTelemetry |

## ADR-01 Microservicios por bounded context con base de datos propia
- **Decisión:** nueve microservicios (Identidad, Usuarios, Seguridad, Documentos, Pagos/Billetera, Notificaciones, Compliance, Académico y Auditoría), cada uno con su base `payid_<servicio>`.
- **Consecuencias:** despliegue y escalado independientes. A cambio, la consistencia es eventual y hay que mantener contratos de eventos.
- **Código:** `src/Services/*`, `deploy/docker/mysql-init`, `deploy/azure/main.bicep` (`databases`).

## ADR-02 API Gateway con Ocelot
- **Decisión:** un único punto de entrada con rutas `/api/v1/*` y `/mobile/v1/*`. Los servicios no se exponen a Internet.
- **Código:** `src/ApiGateway/PayId.ApiGateway/ocelot.json`. En Azure, solo `api-gateway` tiene ingreso externo.

## ADR-03 Arquitectura hexagonal en Identidad y Pagos
- **Decisión:** puertos (`Application/Ports/Out`) y adaptadores (`Infrastructure`) para RENIEC, la pasarela de pagos, los operadores de transporte y la persistencia.
- **Motivo:** son los contextos con más integraciones externas. Permite cambiar los simuladores por integraciones reales sin tocar el dominio.
- **Código:** `IReniecGateway`, `IPaymentGateway`, `ITransportOperatorGateway`.

## ADR-04 Comunicación asíncrona con Kafka y outbox transaccional
- **Decisión:** los eventos del capítulo IV se publican en Kafka (`payid.<evento>`) mediante outbox. Los consumidores son idempotentes.
- **Consecuencias:** si Kafka está caído, el evento queda en la tabla outbox y se reintenta hasta 10 veces; los que agotan los intentos quedan registrados para revisión. Puede haber duplicados, y se descartan por `EventId`.
- **Código:** `PayId.Shared/Messaging` (`OutboxEventPublisher`, `OutboxDispatcher`, `KafkaConsumerService`).

## ADR-05 Resiliencia con Polly
- **Decisión:** reintento con backoff, circuit breaker y timeout en cada llamada a un tercero. Las validaciones de RENIEC que no pueden completarse quedan `Pending` y un job las reintenta.
- **Código:** `AddPayIdResilience`, `ReniecValidationProcessor`, `PendingValidationsRetryJob`, `PaymentProcessor` (saga con compensación).

## ADR-06 Idempotencia y concurrencia en pagos
- **Decisión:** el encabezado `Idempotency-Key` es obligatorio y tiene un índice único por usuario. La billetera y las tarjetas usan un token de concurrencia (`Version`).
- **Código:** `PaymentsDbContext` traduce `DuplicateKeyEntry` y los conflictos de concurrencia a 409.

## ADR-07 Seguridad
- **Decisión:** JWT HS256 con secreto de al menos 32 caracteres. Los refresh tokens se guardan en Redis como hash SHA-256. Contraseñas y PIN con BCrypt. Bloqueo de 15 minutos tras 5 intentos fallidos. Los secretos se leen solo de variables de entorno o de Key Vault.
- **Código:** `JwtTokenService`, `DistributedRefreshTokenStore`, `UserAccount`, `.env.example`, `main.bicep` (Key Vault).

## ADR-08 Observabilidad
- **Decisión:** OpenTelemetry para trazas y métricas de ASP.NET Core y HttpClient, exportadas por OTLP (Jaeger en local). También health checks en `/health` y errores en formato ProblemDetails.
- **Código:** `AddPayIdServiceDefaults`, `PayIdExceptionHandler`, `docker-compose.yml` (Jaeger en el puerto 16686).

## ADR-09 Despliegue en Azure Container Apps
- **Decisión:** Container Apps + ACR + MySQL Flexible Server + Event Hubs (Kafka) + Azure Cache for Redis + Key Vault, desplegados con Bicep y GitHub Actions (OIDC). AKS queda como alternativa.
- **Código y guía:** `deploy/azure/main.bicep`, `.github/workflows/deploy-azure.yml`, [../despliegue-azure.md](../despliegue-azure.md).
