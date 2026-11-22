# Arquitectura de PayID Backend

Los diagramas C4 del equipo están en [StructurizrCodePayID](https://github.com/Fundamentos-de-Arquitectura-PayId/StructurizrCodePayID). Este documento describe cómo los implementa el código de este repositorio.

## Vista general

```
App móvil / Web ──HTTPS──► API Gateway (Ocelot, /api/v1 y /mobile/v1)
                               │ HTTP interno
     ┌──────────┬──────────┬───┴──────┬──────────┬──────────────┬────────────┬──────────┬──────────┐
 Identidad   Usuarios   Seguridad  Documentos  Pagos/Billetera  Notificaciones Compliance Académico Auditoría
     │          │          │          │           │              │             │          │          │
  payid_     payid_     payid_     payid_      payid_         payid_        payid_     payid_     payid_
 identity    users     security  documents   payments     notifications  compliance academic    audit
     └──────────┴──────────┴──────── Kafka (outbox → tópicos payid.*) ──────────┴──────────┴──────────┘
                     Redis: refresh tokens y caché distribuida · OpenTelemetry → Jaeger / OTLP
```

- **Una base de datos por microservicio** (MySQL 8, EF Core + Pomelo). Ningún servicio lee la base de otro: se comunican por eventos.
- **Capas**: `Domain`, `Application` (MediatR: `*Command`, `*Query`, `*Handler`, `*Dto`), `Infrastructure` (EF Core, adaptadores) e `Interfaces` (REST, consumidores y jobs).
- **Hexagonal** en Identidad y Pagos: los puertos de salida están en `Application/Ports/Out` y los adaptadores en `Infrastructure` (`Adapters/` en Pagos).
- **Outbox transaccional**: el evento se guarda en la misma transacción que el cambio de negocio y `OutboxDispatcher` lo publica en Kafka. Los consumidores son idempotentes (índice único por `EventId` o `SourceEventId`).
- **Resiliencia**: Polly (reintentos, circuit breaker y timeout) en RENIEC, SUNEDU, la pasarela de pagos y los operadores de transporte. Al arrancar, las migraciones se reintentan.

## Microservicios

| Servicio | Patrón | Endpoints | Historias | Puerto local |
|---|---|---|---|---|
| API Gateway | Ocelot | Enruta `/api/v1/*` y `/mobile/v1/documents/offline-package` | — | 8080 |
| Identidad | Hexagonal | `POST /users`, `POST /auth/login`, `/auth/refresh`, `/auth/logout`, `POST/GET /identity/validations` | US1, US3, US16, US22 | 5101 |
| Usuarios | Capas | `GET/PUT /users/{id}/profile`, `PUT /users/{id}/pin`, CRUD `/profiles` | US2 + Sprint 2 | 5102 |
| Seguridad | Capas | `POST/GET /devices`, `DELETE /devices/{id}`, `GET /security/incidents` | Sprint 2 | 5103 |
| Documentos | Capas | CRUD `/documents`, `/documents/{id}/renewals`, `/renewals/{id}`, `/documents/offline-package` | US3, US4, US9, US11, US17 | 5104 |
| Pagos/Billetera | Hexagonal | `/wallet/*`, `/payments/top-ups`, `/payments/debts`, `/payments/{id}`, `/transactions` | US5, US6, US7, US19 | 5105 |
| Notificaciones | Capas | `GET /notifications`, `GET /notifications/unread-count`, `PATCH /notifications/{id}/read` | US10, US21 | 5106 |
| Compliance | Capas | `GET /compliance/consents`, `PUT /compliance/consents/{type}`, `GET /compliance/consents/history` | Propuesto (Ley 29733) | 5107 |
| Académico | Capas | `POST/GET /academic/credentials`, `GET /academic/credentials/{id}` | Propuesto | 5108 |
| Auditoría | Capas | `GET /audit/events` | Propuesto | 5109 |

La documentación de cada endpoint (verbo, parámetros y ejemplos) está en [openapi/](openapi/README.md).

## Eventos de integración (Kafka)

Tópico: `payid.<nombre-en-kebab-case>`, por ejemplo `PaymentCompleted` → `payid.payment-completed`.

| Evento | Publica | Consumen |
|---|---|---|
| UserRegistered | Identidad | Usuarios (crea el perfil), Pagos (crea la billetera), Auditoría |
| LoginFailed | Identidad | Auditoría |
| AccountLocked | Identidad | Seguridad (incidente), Notificaciones, Auditoría |
| DniValidationRequested | Identidad | Auditoría |
| IdentityValidated / IdentityValidationRejected | Identidad | Documentos (estado del DNI), Notificaciones, Auditoría |
| DocumentRegistered | Documentos | Identidad (valida el DNI con RENIEC), Auditoría |
| DocumentExpiring / DocumentExpired | Documentos | Notificaciones, Auditoría |
| RenewalStatusChanged | Documentos | Notificaciones, Auditoría |
| PaymentRequested / PaymentApproved / BalanceUpdated | Pagos | Auditoría |
| PaymentCompleted / PaymentRejected | Pagos | Notificaciones, Auditoría |
| ConsentUpdated | Compliance | Auditoría |
| AcademicCredentialVerified | Académico | Auditoría |

## Flujo US3: registro de DNI con validación RENIEC

1. `POST /api/v1/documents` con tipo DNI → Documentos guarda el documento en `PendingValidation` y publica `DocumentRegistered`.
2. Identidad consume el evento y consulta RENIEC (adaptador con Polly). Si RENIEC no responde, la validación queda `Pending` y un job la reintenta.
3. Identidad publica `IdentityValidated` o `IdentityValidationRejected`. Documentos actualiza el estado del DNI y Notificaciones avisa al usuario.

## Flujo US5: recarga de tarjeta de transporte (saga con compensación)

1. `POST /api/v1/payments/top-ups` con `Idempotency-Key`. Si la clave se repite, se devuelve el pago original con 200 y no se cobra de nuevo.
2. `PaymentProcessor` cobra con la pasarela (o descuenta de la billetera) y luego recarga en el operador.
3. Si el operador falla después del cobro, se compensa (reembolso o devolución del saldo) y se publica `PaymentRejected`. Si no, se publica `PaymentCompleted`.
