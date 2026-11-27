# PayID identity API

Generado desde `identity.swagger.json`. Ruta base vía API Gateway: `http://<gateway>` (local: `http://localhost:8080`).

## `POST /api/v1/auth/login`

Inicia sesión y emite tokens. Tras 5 intentos fallidos la cuenta se bloquea 15 minutos.


**Request** (`LoginRequest`)

```json
{
  "identifier": "ana.torres@example.com",
  "password": "Segura2025"
}
```


**Respuestas**

| Código | Descripción | Cuerpo |
|---|---|---|
| 200 | Credenciales válidas. | AuthTokensDto |
| 401 | Credenciales inválidas. | ProblemDetails |
| 423 | Cuenta bloqueada temporalmente. | ProblemDetails |

**Ejemplo de respuesta 200**

```json
{
  "accessToken": "string",
  "refreshToken": "string",
  "expiresIn": 1,
  "tokenType": "string",
  "userId": "3fa85f64-5717-4562-b3fc-2c963f66afa6"
}
```


## `POST /api/v1/auth/refresh`

Renueva el access token (rota el refresh token).


**Request** (`RefreshTokenRequest`)

```json
{
  "refreshToken": "3q2-7wEAAAAAa1b2c3d4e5f6g7h8i9j0kLmNoPqRsTuVwXyZ"
}
```


**Respuestas**

| Código | Descripción | Cuerpo |
|---|---|---|
| 200 | Tokens renovados. | AuthTokensDto |
| 401 | Refresh token inválido o expirado. | ProblemDetails |

**Ejemplo de respuesta 200**

```json
{
  "accessToken": "string",
  "refreshToken": "string",
  "expiresIn": 1,
  "tokenType": "string",
  "userId": "3fa85f64-5717-4562-b3fc-2c963f66afa6"
}
```


## `POST /api/v1/auth/logout`

Cierra la sesión revocando el refresh token.


**Request** (`RefreshTokenRequest`)

```json
{
  "refreshToken": "3q2-7wEAAAAAa1b2c3d4e5f6g7h8i9j0kLmNoPqRsTuVwXyZ"
}
```


**Respuestas**

| Código | Descripción | Cuerpo |
|---|---|---|
| 204 | Sesión cerrada. | — |
| 401 | Falta el access token. | ProblemDetails |

## `POST /api/v1/identity/validations`

Solicita la validación del DNI del usuario autenticado.


**Request** (`IdentityValidationRequest`)

```json
{
  "dni": "45678912",
  "documentId": "3fa85f64-5717-4562-b3fc-2c963f66afa6"
}
```


**Respuestas**

| Código | Descripción | Cuerpo |
|---|---|---|
| 201 | RENIEC respondió: la validación quedó Verified o Rejected. | IdentityValidationDto |
| 202 | RENIEC no disponible: la validación quedó Pending y se reintentará. | IdentityValidationDto |
| 400 | DNI inválido. | ProblemDetails |

**Ejemplo de respuesta 201**

```json
{
  "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "userId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "dni": "string",
  "documentId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "status": "string",
  "reason": "string",
  "requestedAtUtc": "2026-01-15T10:30:00Z",
  "resolvedAtUtc": "2026-01-15T10:30:00Z"
}
```


## `GET /api/v1/identity/validations/{id}`

Consulta el estado de una validación propia.


| Parámetro | Ubicación | Tipo | Requerido | Descripción |
|---|---|---|---|---|
| `id` | path | uuid | Sí |  |


**Respuestas**

| Código | Descripción | Cuerpo |
|---|---|---|
| 200 | Estado actual. | IdentityValidationDto |
| 403 | La validación es de otro usuario. | ProblemDetails |
| 404 | No existe. | ProblemDetails |

**Ejemplo de respuesta 200**

```json
{
  "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "userId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "dni": "string",
  "documentId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "status": "string",
  "reason": "string",
  "requestedAtUtc": "2026-01-15T10:30:00Z",
  "resolvedAtUtc": "2026-01-15T10:30:00Z"
}
```


## `POST /api/v1/users`

Crea una cuenta con correo o celular.


**Request** (`RegisterUserRequest`)

```json
{
  "email": "ana.torres@example.com",
  "phone": "+51987654321",
  "fullName": "Ana Torres Quispe",
  "dni": "45678912",
  "password": "Segura2025"
}
```


**Respuestas**

| Código | Descripción | Cuerpo |
|---|---|---|
| 201 | Cuenta creada. | UserDto |
| 400 | Datos inválidos o contraseña débil. | ProblemDetails |
| 409 | El correo o celular ya está registrado. | ProblemDetails |

**Ejemplo de respuesta 201**

```json
{
  "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "email": "string",
  "phone": "string",
  "fullName": "string",
  "identityVerified": true,
  "createdAtUtc": "2026-01-15T10:30:00Z"
}
```

