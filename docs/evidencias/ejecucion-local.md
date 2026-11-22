# Evidencia: ejecución local con docker compose

- **Fecha:** 2026-11-22 (máquina de desarrollo con Windows 11, Docker Engine 29.9.2 y Docker Compose 5.6.1).
- **Código:** rama `feature/despliegue-azure-docs`, basada en `develop` después del merge del PR #10. Incluye los commits `fix(messaging)` y `fix(gateway)` de esta rama.
- **Comandos:**

```bash
cp .env.example .env    # valores aleatorios locales, no versionados
docker compose down
docker compose up -d --build
./scripts/smoke-test.sh http://localhost:8080
```

## Estado de los contenedores

```
academic-service	running	Up 5 minutes
api-gateway	running	Up 5 minutes
audit-service	running	Up 5 minutes
compliance-service	running	Up 5 minutes
documents-service	running	Up 5 minutes
identity-service	running	Up 5 minutes
jaeger	running	Up 5 minutes
kafka	running	Up 5 minutes
mysql	running	Up 5 minutes (healthy)
notifications-service	running	Up 5 minutes
payments-service	running	Up 5 minutes
redis	running	Up 5 minutes
security-service	running	Up 5 minutes
users-service	running	Up 5 minutes
```

## Salida de `scripts/smoke-test.sh`

Kafka arrancó sin tópicos (contenedor nuevo). Los eventos viajaron entre Identidad, Usuarios, Pagos, Notificaciones y Auditoría por Kafka a través del API Gateway.

```
Gateway: http://localhost:8080
  OK   GET /health (200)
Identidad
  OK   POST /api/v1/users (201)
  OK   POST /api/v1/auth/login (token emitido) (yes)
Eventos UserRegistered por Kafka
  OK   Usuarios crea el perfil (200)
Compliance
  OK   GET /api/v1/compliance/consents (200)
Pagos (recarga idempotente)
  OK   POST /api/v1/payments/top-ups (201)
  OK   POST top-ups repetido (idempotente) (200)
Notificaciones y Auditoría (eventos PaymentCompleted por Kafka)
  OK   Notificaciones registra el pago (True)
  OK   Auditoría registra UserRegistered (1)
  OK   Auditoría registra PaymentCompleted (1)

Resultado: 10 correctas, 0 con error
```

## Hallazgos corregidos en esta ejecución

1. `GET /health` del gateway devolvía 404, porque Ocelot es terminal. Ahora se atiende como middleware antes de Ocelot.
2. Un consumidor suscrito a un tópico aún inexistente tardaba hasta 5 minutos en recibir eventos, por el refresco de metadatos de Kafka. Ahora crea sus tópicos al arrancar y refresca los metadatos cada 15 s.
