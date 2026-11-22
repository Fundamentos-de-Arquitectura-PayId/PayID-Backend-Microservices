# PayID academic API

Generado desde `academic.swagger.json`. Ruta base vía API Gateway: `http://<gateway>` (local: `http://localhost:8080`).

## `GET /api/v1/academic/credentials`

Lista las credenciales del usuario.


**Respuestas**

| Código | Descripción | Cuerpo |
|---|---|---|
| 200 | Credenciales. | CredentialDto[] |

**Ejemplo de respuesta 200**

```json
[
  {
    "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "university": "string",
    "degreeName": "string",
    "degreeType": "string",
    "diplomaCode": "string",
    "status": "string",
    "statusReason": "string",
    "requestedAtUtc": "2026-01-15T10:30:00Z",
    "verifiedAtUtc": "2026-01-15T10:30:00Z"
  }
]
```


## `POST /api/v1/academic/credentials`

Registra una credencial y la verifica con SUNEDU.


**Request** (`RegisterCredentialRequest`)

```json
{
  "university": "Universidad Peruana de Ciencias Aplicadas",
  "degreeName": "Bachiller en Ingeniería de Software",
  "degreeType": "Bachelor",
  "diplomaCode": "UPC-2025-004512"
}
```


**Respuestas**

| Código | Descripción | Cuerpo |
|---|---|---|
| 201 | Credencial registrada (Verified, Rejected o Pending). | CredentialDto |
| 400 | Datos inválidos. | ProblemDetails |
| 409 | Ya estaba registrada. | ProblemDetails |

**Ejemplo de respuesta 201**

```json
{
  "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "university": "string",
  "degreeName": "string",
  "degreeType": "string",
  "diplomaCode": "string",
  "status": "string",
  "statusReason": "string",
  "requestedAtUtc": "2026-01-15T10:30:00Z",
  "verifiedAtUtc": "2026-01-15T10:30:00Z"
}
```


## `GET /api/v1/academic/credentials/{id}`

Detalle de una credencial propia.


| Parámetro | Ubicación | Tipo | Requerido | Descripción |
|---|---|---|---|---|
| `id` | path | uuid | Sí |  |


**Respuestas**

| Código | Descripción | Cuerpo |
|---|---|---|
| 200 | Credencial. | CredentialDto |
| 403 | Pertenece a otro usuario. | ProblemDetails |
| 404 | No existe. | ProblemDetails |

**Ejemplo de respuesta 200**

```json
{
  "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "university": "string",
  "degreeName": "string",
  "degreeType": "string",
  "diplomaCode": "string",
  "status": "string",
  "statusReason": "string",
  "requestedAtUtc": "2026-01-15T10:30:00Z",
  "verifiedAtUtc": "2026-01-15T10:30:00Z"
}
```

