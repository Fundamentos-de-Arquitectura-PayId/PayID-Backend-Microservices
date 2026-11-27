# PayID audit API

Generado desde `audit.swagger.json`. Ruta base vía API Gateway: `http://<gateway>` (local: `http://localhost:8080`).

## `GET /api/v1/audit/events`

Eventos registrados, del más reciente al más antiguo. Sin rol "auditor" solo se ven los eventos propios.


| Parámetro | Ubicación | Tipo | Requerido | Descripción |
|---|---|---|---|---|
| `userId` | query | uuid | No | Usuario (solo auditores pueden indicar otro usuario). |
| `eventType` | query | string | No | Tipo de evento, por ejemplo PaymentCompleted. |
| `from` | query | date-time | No | Desde (UTC). |
| `to` | query | date-time | No | Hasta (UTC). |
| `page` | query | int32 | No | Página (desde 1). |
| `size` | query | int32 | No | Tamaño de página (1 a 200). |


**Respuestas**

| Código | Descripción | Cuerpo |
|---|---|---|
| 200 | Página de eventos. | AuditEntryDtoPagedResult |
| 403 | Consulta de otro usuario sin rol auditor. | ProblemDetails |

**Ejemplo de respuesta 200**

```json
{
  "items": [
    {
      "eventId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "eventType": "string",
      "topic": "string",
      "userId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "payload": null,
      "occurredAtUtc": "2026-01-15T10:30:00Z",
      "recordedAtUtc": "2026-01-15T10:30:00Z"
    }
  ],
  "page": 1,
  "size": 1,
  "total": 1
}
```

