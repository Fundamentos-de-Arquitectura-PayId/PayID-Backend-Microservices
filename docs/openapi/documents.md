# PayID documents API

Generado desde `documents.swagger.json`. Ruta base vía API Gateway: `http://<gateway>` (local: `http://localhost:8080`).

## `GET /api/v1/documents`

Lista los documentos del usuario (filtro opcional por perfil familiar).


| Parámetro | Ubicación | Tipo | Requerido | Descripción |
|---|---|---|---|---|
| `profileId` | query | uuid | No | Perfil familiar. |


**Respuestas**

| Código | Descripción | Cuerpo |
|---|---|---|
| 200 | Lista de documentos. | DocumentDto[] |

**Ejemplo de respuesta 200**

```json
[
  {
    "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "ownerUserId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "profileId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "type": "string",
    "number": "string",
    "issueDate": "2026-01-15",
    "expiryDate": "2026-01-15",
    "status": "string",
    "statusReason": "string",
    "daysToExpiry": 1,
    "createdAtUtc": "2026-01-15T10:30:00Z"
  }
]
```


## `POST /api/v1/documents`

Registra un documento del titular o de un perfil familiar.


**Request** (`RegisterDocumentRequest`)

```json
{
  "type": "DNI",
  "number": "45678912",
  "profileId": null,
  "issueDate": "2021-03-15",
  "expiryDate": "2029-03-15"
}
```


**Respuestas**

| Código | Descripción | Cuerpo |
|---|---|---|
| 201 | Documento registrado (DNI queda en PendingValidation). | DocumentDto |
| 400 | Datos inválidos. | ProblemDetails |
| 409 | El documento ya estaba registrado. | ProblemDetails |

**Ejemplo de respuesta 201**

```json
{
  "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "ownerUserId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "profileId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "type": "string",
  "number": "string",
  "issueDate": "2026-01-15",
  "expiryDate": "2026-01-15",
  "status": "string",
  "statusReason": "string",
  "daysToExpiry": 1,
  "createdAtUtc": "2026-01-15T10:30:00Z"
}
```


## `GET /api/v1/documents/{id}`

Detalle de un documento propio.


| Parámetro | Ubicación | Tipo | Requerido | Descripción |
|---|---|---|---|---|
| `id` | path | uuid | Sí |  |


**Respuestas**

| Código | Descripción | Cuerpo |
|---|---|---|
| 200 | Documento. | DocumentDto |
| 403 | Pertenece a otro usuario. | ProblemDetails |
| 404 | No existe. | ProblemDetails |

**Ejemplo de respuesta 200**

```json
{
  "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "ownerUserId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "profileId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "type": "string",
  "number": "string",
  "issueDate": "2026-01-15",
  "expiryDate": "2026-01-15",
  "status": "string",
  "statusReason": "string",
  "daysToExpiry": 1,
  "createdAtUtc": "2026-01-15T10:30:00Z"
}
```


## `DELETE /api/v1/documents/{id}`

Elimina un documento propio.


| Parámetro | Ubicación | Tipo | Requerido | Descripción |
|---|---|---|---|---|
| `id` | path | uuid | Sí |  |


**Respuestas**

| Código | Descripción | Cuerpo |
|---|---|---|
| 204 | Eliminado. | — |
| 403 | Pertenece a otro usuario. | ProblemDetails |
| 404 | No existe. | ProblemDetails |

## `POST /api/v1/documents/{id}/renewals`

Inicia la renovación de un documento (US4).


| Parámetro | Ubicación | Tipo | Requerido | Descripción |
|---|---|---|---|---|
| `id` | path | uuid | Sí |  |


**Request** (`RequestRenewalRequest`)

```json
{
  "notes": "Renovación por vencimiento próximo"
}
```


**Respuestas**

| Código | Descripción | Cuerpo |
|---|---|---|
| 201 | Renovación solicitada. | RenewalDto |
| 400 | El documento no es renovable. | ProblemDetails |
| 409 | Ya hay una renovación en curso. | ProblemDetails |

**Ejemplo de respuesta 201**

```json
{
  "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "documentId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "status": "string",
  "notes": "string",
  "requestedAtUtc": "2026-01-15T10:30:00Z",
  "updatedAtUtc": "2026-01-15T10:30:00Z"
}
```


## `GET /api/v1/documents/offline-package`

Paquete firmado de documentos activos para uso sin conexión (US11). Expuesto en el gateway como /mobile/v1/documents/offline-package.


**Respuestas**

| Código | Descripción | Cuerpo |
|---|---|---|
| 200 | Paquete con firma HMAC-SHA256. | OfflinePackageDto |

**Ejemplo de respuesta 200**

```json
{
  "userId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "generatedAtUtc": "2026-01-15T10:30:00Z",
  "validUntilUtc": "2026-01-15T10:30:00Z",
  "documents": [
    {
      "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "ownerUserId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "profileId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "type": "string",
      "number": "string",
      "issueDate": "2026-01-15",
      "expiryDate": "2026-01-15",
      "status": "string",
      "statusReason": "string",
      "daysToExpiry": 1,
      "createdAtUtc": "2026-01-15T10:30:00Z"
    }
  ],
  "signature": "string",
  "algorithm": "string"
}
```


## `GET /api/v1/renewals/{id}`

Estado de una renovación propia.


| Parámetro | Ubicación | Tipo | Requerido | Descripción |
|---|---|---|---|---|
| `id` | path | uuid | Sí |  |


**Respuestas**

| Código | Descripción | Cuerpo |
|---|---|---|
| 200 | Renovación. | RenewalDto |
| 404 | No existe. | ProblemDetails |

**Ejemplo de respuesta 200**

```json
{
  "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "documentId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "status": "string",
  "notes": "string",
  "requestedAtUtc": "2026-01-15T10:30:00Z",
  "updatedAtUtc": "2026-01-15T10:30:00Z"
}
```

