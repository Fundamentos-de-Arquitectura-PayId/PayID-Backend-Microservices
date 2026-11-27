# PayID security API

Generado desde `security.swagger.json`. Ruta base vía API Gateway: `http://<gateway>` (local: `http://localhost:8080`).

## `GET /api/v1/devices`

Lista los dispositivos activos.


**Respuestas**

| Código | Descripción | Cuerpo |
|---|---|---|
| 200 | Dispositivos. | DeviceDto[] |

**Ejemplo de respuesta 200**

```json
[
  {
    "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "deviceId": "string",
    "name": "string",
    "platform": "string",
    "registeredAtUtc": "2026-01-15T10:30:00Z",
    "lastSeenAtUtc": "2026-01-15T10:30:00Z"
  }
]
```


## `POST /api/v1/devices`

Registra un dispositivo; si ya existe, actualiza su última conexión.


**Request** (`RegisterDeviceRequest`)

```json
{
  "deviceId": "a3f1c9e2-pixel7",
  "name": "Pixel 7 de Ana",
  "platform": "Android",
  "pushToken": "fcm:dX3k..."
}
```


**Respuestas**

| Código | Descripción | Cuerpo |
|---|---|---|
| 201 | Dispositivo nuevo. | DeviceDto |
| 200 | Dispositivo existente actualizado. | DeviceDto |
| 400 | Límite de 5 dispositivos activos. | ProblemDetails |

**Ejemplo de respuesta 201**

```json
{
  "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "deviceId": "string",
  "name": "string",
  "platform": "string",
  "registeredAtUtc": "2026-01-15T10:30:00Z",
  "lastSeenAtUtc": "2026-01-15T10:30:00Z"
}
```


## `DELETE /api/v1/devices/{id}`

Revoca un dispositivo.


| Parámetro | Ubicación | Tipo | Requerido | Descripción |
|---|---|---|---|---|
| `id` | path | uuid | Sí |  |


**Respuestas**

| Código | Descripción | Cuerpo |
|---|---|---|
| 204 | Revocado. | — |
| 403 | Pertenece a otro usuario. | ProblemDetails |
| 404 | No existe. | ProblemDetails |

## `GET /api/v1/security/incidents`

Lista los incidentes de seguridad del usuario (por ejemplo, bloqueos de cuenta).


**Respuestas**

| Código | Descripción | Cuerpo |
|---|---|---|
| 200 | Incidentes. | IncidentDto[] |

**Ejemplo de respuesta 200**

```json
[
  {
    "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "type": "string",
    "detail": "string",
    "occurredAtUtc": "2026-01-15T10:30:00Z"
  }
]
```

