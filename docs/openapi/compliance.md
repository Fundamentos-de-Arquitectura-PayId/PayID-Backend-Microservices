# PayID compliance API

Generado desde `compliance.swagger.json`. Ruta base vía API Gateway: `http://<gateway>` (local: `http://localhost:8080`).

## `GET /api/v1/compliance/consents`

Consentimientos vigentes del usuario.


**Respuestas**

| Código | Descripción | Cuerpo |
|---|---|---|
| 200 | Un elemento por tipo de consentimiento. | ConsentDto[] |

**Ejemplo de respuesta 200**

```json
[
  {
    "type": "string",
    "granted": true,
    "mandatory": true,
    "version": "string",
    "updatedAtUtc": "2026-01-15T10:30:00Z"
  }
]
```


## `PUT /api/v1/compliance/consents/{type}`

Otorga o revoca un consentimiento (propuesto). Publica ConsentUpdated.


| Parámetro | Ubicación | Tipo | Requerido | Descripción |
|---|---|---|---|---|
| `type` | path | ConsentType | Sí | TermsAndConditions, PrivacyPolicy, ReniecDataSharing o Marketing. |


**Request** (`UpdateConsentRequest`)

```json
{
  "granted": true,
  "version": "2026-01"
}
```


**Respuestas**

| Código | Descripción | Cuerpo |
|---|---|---|
| 200 | Consentimiento actualizado. | ConsentDto |
| 400 | Intento de revocar un consentimiento obligatorio. | ProblemDetails |

**Ejemplo de respuesta 200**

```json
{
  "type": "string",
  "granted": true,
  "mandatory": true,
  "version": "string",
  "updatedAtUtc": "2026-01-15T10:30:00Z"
}
```


## `GET /api/v1/compliance/consents/history`

Historial de cambios de consentimiento (propuesto).


**Respuestas**

| Código | Descripción | Cuerpo |
|---|---|---|
| 200 | Cambios, más recientes primero. | ConsentRecordDto[] |

**Ejemplo de respuesta 200**

```json
[
  {
    "type": "string",
    "granted": true,
    "version": "string",
    "recordedAtUtc": "2026-01-15T10:30:00Z"
  }
]
```

