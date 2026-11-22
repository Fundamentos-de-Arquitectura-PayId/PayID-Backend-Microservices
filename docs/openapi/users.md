# PayID users API

Generado desde `users.swagger.json`. Ruta base vía API Gateway: `http://<gateway>` (local: `http://localhost:8080`).

## `GET /api/v1/profiles`

Lista los perfiles familiares del titular.


**Respuestas**

| Código | Descripción | Cuerpo |
|---|---|---|
| 200 | Perfiles. | FamilyProfileDto[] |

**Ejemplo de respuesta 200**

```json
[
  {
    "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "ownerUserId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "fullName": "string",
    "relationship": "string",
    "birthDate": "2026-01-15",
    "dni": "string",
    "createdAtUtc": "2026-01-15T10:30:00Z"
  }
]
```


## `POST /api/v1/profiles`

Agrega un perfil familiar (máximo 5).


**Request** (`FamilyProfileRequest`)

```json
{
  "fullName": "Lucía Torres Ramos",
  "relationship": "Child",
  "birthDate": "2015-04-02",
  "dni": "78901234"
}
```


**Respuestas**

| Código | Descripción | Cuerpo |
|---|---|---|
| 201 | Perfil creado. | FamilyProfileDto |
| 400 | Datos inválidos o límite alcanzado. | ProblemDetails |

**Ejemplo de respuesta 201**

```json
{
  "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "ownerUserId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "fullName": "string",
  "relationship": "string",
  "birthDate": "2026-01-15",
  "dni": "string",
  "createdAtUtc": "2026-01-15T10:30:00Z"
}
```


## `GET /api/v1/profiles/{id}`

Detalle de un perfil familiar.


| Parámetro | Ubicación | Tipo | Requerido | Descripción |
|---|---|---|---|---|
| `id` | path | uuid | Sí |  |


**Respuestas**

| Código | Descripción | Cuerpo |
|---|---|---|
| 200 | Perfil. | FamilyProfileDto |
| 403 | Pertenece a otro titular. | ProblemDetails |
| 404 | No existe. | ProblemDetails |

**Ejemplo de respuesta 200**

```json
{
  "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "ownerUserId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "fullName": "string",
  "relationship": "string",
  "birthDate": "2026-01-15",
  "dni": "string",
  "createdAtUtc": "2026-01-15T10:30:00Z"
}
```


## `PUT /api/v1/profiles/{id}`

Actualiza un perfil familiar.


| Parámetro | Ubicación | Tipo | Requerido | Descripción |
|---|---|---|---|---|
| `id` | path | uuid | Sí |  |


**Request** (`FamilyProfileRequest`)

```json
{
  "fullName": "Lucía Torres Ramos",
  "relationship": "Child",
  "birthDate": "2015-04-02",
  "dni": "78901234"
}
```


**Respuestas**

| Código | Descripción | Cuerpo |
|---|---|---|
| 200 | Perfil actualizado. | FamilyProfileDto |
| 403 | Pertenece a otro titular. | ProblemDetails |
| 404 | No existe. | ProblemDetails |

**Ejemplo de respuesta 200**

```json
{
  "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "ownerUserId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "fullName": "string",
  "relationship": "string",
  "birthDate": "2026-01-15",
  "dni": "string",
  "createdAtUtc": "2026-01-15T10:30:00Z"
}
```


## `DELETE /api/v1/profiles/{id}`

Elimina un perfil familiar.


| Parámetro | Ubicación | Tipo | Requerido | Descripción |
|---|---|---|---|---|
| `id` | path | uuid | Sí |  |


**Respuestas**

| Código | Descripción | Cuerpo |
|---|---|---|
| 204 | Eliminado. | — |
| 403 | Pertenece a otro titular. | ProblemDetails |
| 404 | No existe. | ProblemDetails |

## `GET /api/v1/users/{id}/profile`

Consulta el perfil propio.


| Parámetro | Ubicación | Tipo | Requerido | Descripción |
|---|---|---|---|---|
| `id` | path | uuid | Sí |  |


**Respuestas**

| Código | Descripción | Cuerpo |
|---|---|---|
| 200 | Perfil. | UserProfileDto |
| 403 | No es el propio usuario. | ProblemDetails |
| 404 | El perfil aún no existe. | ProblemDetails |

**Ejemplo de respuesta 200**

```json
{
  "userId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "fullName": "string",
  "email": "string",
  "phone": "string",
  "address": "string",
  "birthDate": "2026-01-15",
  "hasPin": true,
  "updatedAtUtc": "2026-01-15T10:30:00Z"
}
```


## `PUT /api/v1/users/{id}/profile`

Actualiza los datos personales.


| Parámetro | Ubicación | Tipo | Requerido | Descripción |
|---|---|---|---|---|
| `id` | path | uuid | Sí |  |


**Request** (`UpdateProfileRequest`)

```json
{
  "fullName": "Ana Torres Quispe",
  "phone": "+51987654321",
  "address": "Av. Primavera 2390, Santiago de Surco",
  "birthDate": "1998-07-21"
}
```


**Respuestas**

| Código | Descripción | Cuerpo |
|---|---|---|
| 200 | Perfil actualizado. | UserProfileDto |
| 400 | Datos inválidos. | ProblemDetails |
| 403 | No es el propio usuario. | ProblemDetails |

**Ejemplo de respuesta 200**

```json
{
  "userId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "fullName": "string",
  "email": "string",
  "phone": "string",
  "address": "string",
  "birthDate": "2026-01-15",
  "hasPin": true,
  "updatedAtUtc": "2026-01-15T10:30:00Z"
}
```


## `PUT /api/v1/users/{id}/pin`

Define o cambia el PIN transaccional.


| Parámetro | Ubicación | Tipo | Requerido | Descripción |
|---|---|---|---|---|
| `id` | path | uuid | Sí |  |


**Request** (`ChangePinRequest`)

```json
{
  "currentPin": "4826",
  "newPin": "7391"
}
```


**Respuestas**

| Código | Descripción | Cuerpo |
|---|---|---|
| 204 | PIN actualizado. | — |
| 400 | PIN inválido o predecible. | ProblemDetails |
| 401 | PIN actual incorrecto. | ProblemDetails |
| 403 | No es el propio usuario. | ProblemDetails |
