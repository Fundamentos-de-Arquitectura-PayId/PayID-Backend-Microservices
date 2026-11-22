# PayID notifications API

Generado desde `notifications.swagger.json`. Ruta base vía API Gateway: `http://<gateway>` (local: `http://localhost:8080`).

## `GET /api/v1/notifications`

Bandeja de notificaciones paginada.


| Parámetro | Ubicación | Tipo | Requerido | Descripción |
|---|---|---|---|---|
| `page` | query | int32 | No | Página (desde 1). |
| `size` | query | int32 | No | Tamaño de página (1 a 100). |
| `unreadOnly` | query | boolean | No | Solo no leídas. |


**Respuestas**

| Código | Descripción | Cuerpo |
|---|---|---|
| 200 | Página de notificaciones. | NotificationDtoPagedResult |

**Ejemplo de respuesta 200**

```json
{
  "items": [
    {
      "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "category": "string",
      "title": "string",
      "message": "string",
      "isRead": true,
      "createdAtUtc": "2026-01-15T10:30:00Z",
      "readAtUtc": "2026-01-15T10:30:00Z"
    }
  ],
  "page": 1,
  "size": 1,
  "total": 1
}
```


## `GET /api/v1/notifications/unread-count`

Cantidad de notificaciones no leídas (propuesto, para el badge de la app).


**Respuestas**

| Código | Descripción | Cuerpo |
|---|---|---|
| 200 | Contador. | UnreadCountDto |

**Ejemplo de respuesta 200**

```json
{
  "unread": 1
}
```


## `PATCH /api/v1/notifications/{id}/read`

Marca una notificación como leída.


| Parámetro | Ubicación | Tipo | Requerido | Descripción |
|---|---|---|---|---|
| `id` | path | uuid | Sí |  |


**Respuestas**

| Código | Descripción | Cuerpo |
|---|---|---|
| 204 | Marcada como leída. | — |
| 403 | Pertenece a otro usuario. | ProblemDetails |
| 404 | No existe. | ProblemDetails |
