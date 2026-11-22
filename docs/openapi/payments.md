# PayID payments API

Generado desde `payments.swagger.json`. Ruta base vía API Gateway: `http://<gateway>` (local: `http://localhost:8080`).

## `POST /api/v1/payments/top-ups`

Recarga una tarjeta de transporte. Repetir la misma Idempotency-Key devuelve el pago original sin cobrar de nuevo.


| Parámetro | Ubicación | Tipo | Requerido | Descripción |
|---|---|---|---|---|
| `Idempotency-Key` | header | string | Sí | Clave única por operación (por ejemplo, un UUID generado por la app). |


**Request** (`TopUpRequest`)

```json
{
  "cardId": "8c6f5a52-3b1e-4a8e-9a77-0f9f2d3c4b10",
  "amount": 20,
  "method": "Wallet",
  "paymentToken": "tok_visa_4242"
}
```


**Respuestas**

| Código | Descripción | Cuerpo |
|---|---|---|
| 201 | Pago procesado (Completed o Rejected con motivo). | PaymentDto |
| 200 | Reintento con la misma Idempotency-Key: se devuelve el pago original. | PaymentDto |
| 400 | Monto fuera de rango o falta Idempotency-Key. | ProblemDetails |
| 404 | La tarjeta no existe. | ProblemDetails |

**Ejemplo de respuesta 201**

```json
{
  "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "type": "string",
  "method": "string",
  "amount": 1.0,
  "status": "string",
  "targetId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "reference": "string",
  "failureReason": "string",
  "createdAtUtc": "2026-01-15T10:30:00Z",
  "completedAtUtc": "2026-01-15T10:30:00Z"
}
```


## `GET /api/v1/payments/debts`

Lista las deudas del usuario (SAT, MTC) sincronizadas con el proveedor (propuesto).


**Respuestas**

| Código | Descripción | Cuerpo |
|---|---|---|
| 200 | Deudas. | DebtDto[] |

**Ejemplo de respuesta 200**

```json
[
  {
    "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "creditor": "string",
    "concept": "string",
    "amount": 1.0,
    "dueDate": "2026-01-15",
    "status": "string"
  }
]
```


## `POST /api/v1/payments/debts/{id}/pay`

Paga una deuda pendiente.


| Parámetro | Ubicación | Tipo | Requerido | Descripción |
|---|---|---|---|---|
| `id` | path | uuid | Sí | Deuda. |
| `Idempotency-Key` | header | string | Sí | Clave única por operación. |


**Request** (`PayDebtRequest`)

```json
{
  "method": "Wallet",
  "paymentToken": "tok_visa_4242"
}
```


**Respuestas**

| Código | Descripción | Cuerpo |
|---|---|---|
| 201 | Pago procesado. | PaymentDto |
| 200 | Reintento idempotente. | PaymentDto |
| 404 | La deuda no existe. | ProblemDetails |
| 409 | La deuda ya fue pagada. | ProblemDetails |

**Ejemplo de respuesta 201**

```json
{
  "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "type": "string",
  "method": "string",
  "amount": 1.0,
  "status": "string",
  "targetId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "reference": "string",
  "failureReason": "string",
  "createdAtUtc": "2026-01-15T10:30:00Z",
  "completedAtUtc": "2026-01-15T10:30:00Z"
}
```


## `GET /api/v1/payments/{id}`

Consulta un pago propio.


| Parámetro | Ubicación | Tipo | Requerido | Descripción |
|---|---|---|---|---|
| `id` | path | uuid | Sí |  |


**Respuestas**

| Código | Descripción | Cuerpo |
|---|---|---|
| 200 | Pago. | PaymentDto |
| 403 | Pertenece a otro usuario. | ProblemDetails |
| 404 | No existe. | ProblemDetails |

**Ejemplo de respuesta 200**

```json
{
  "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "type": "string",
  "method": "string",
  "amount": 1.0,
  "status": "string",
  "targetId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "reference": "string",
  "failureReason": "string",
  "createdAtUtc": "2026-01-15T10:30:00Z",
  "completedAtUtc": "2026-01-15T10:30:00Z"
}
```


## `GET /api/v1/transactions`

Movimientos de billetera y tarjetas, del más reciente al más antiguo.


| Parámetro | Ubicación | Tipo | Requerido | Descripción |
|---|---|---|---|---|
| `page` | query | int32 | No | Página (desde 1). |
| `size` | query | int32 | No | Tamaño de página (1 a 100). |


**Respuestas**

| Código | Descripción | Cuerpo |
|---|---|---|
| 200 | Página de movimientos. | TransactionDtoPagedResult |

**Ejemplo de respuesta 200**

```json
{
  "items": [
    {
      "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "paymentId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "account": "string",
      "type": "string",
      "amount": 1.0,
      "balanceAfter": 1.0,
      "description": "string",
      "createdAtUtc": "2026-01-15T10:30:00Z"
    }
  ],
  "page": 1,
  "size": 1,
  "total": 1
}
```


## `GET /api/v1/wallet/cards`

Tarjetas de transporte vinculadas.


**Respuestas**

| Código | Descripción | Cuerpo |
|---|---|---|
| 200 | Tarjetas (número enmascarado). | TransportCardDto[] |

**Ejemplo de respuesta 200**

```json
[
  {
    "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "cardNumber": "string",
    "operator": "string",
    "alias": "string",
    "balance": 1.0
  }
]
```


## `POST /api/v1/wallet/cards`

Vincula una tarjeta de transporte (propuesto).


**Request** (`LinkCardRequest`)

```json
{
  "cardNumber": "1234567890123456",
  "operator": "Metropolitano",
  "alias": "Tarjeta trabajo"
}
```


**Respuestas**

| Código | Descripción | Cuerpo |
|---|---|---|
| 201 | Tarjeta vinculada. | TransportCardDto |
| 400 | Número inválido. | ProblemDetails |
| 409 | Ya estaba vinculada. | ProblemDetails |

**Ejemplo de respuesta 201**

```json
{
  "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "cardNumber": "string",
  "operator": "string",
  "alias": "string",
  "balance": 1.0
}
```


## `GET /api/v1/wallet/balance`

Saldo de la billetera.


**Respuestas**

| Código | Descripción | Cuerpo |
|---|---|---|
| 200 | Saldo en soles. | WalletBalanceDto |

**Ejemplo de respuesta 200**

```json
{
  "userId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "balance": 1.0,
  "currency": "string"
}
```


## `POST /api/v1/wallet/recharge`

Recarga la billetera con tarjeta.


| Parámetro | Ubicación | Tipo | Requerido | Descripción |
|---|---|---|---|---|
| `Idempotency-Key` | header | string | Sí | Clave única por operación. |


**Request** (`WalletRechargeRequest`)

```json
{
  "amount": 100,
  "paymentToken": "tok_visa_4242"
}
```


**Respuestas**

| Código | Descripción | Cuerpo |
|---|---|---|
| 201 | Recarga procesada. | PaymentDto |
| 200 | Reintento idempotente. | PaymentDto |
| 400 | Monto fuera de rango. | ProblemDetails |

**Ejemplo de respuesta 201**

```json
{
  "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "type": "string",
  "method": "string",
  "amount": 1.0,
  "status": "string",
  "targetId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "reference": "string",
  "failureReason": "string",
  "createdAtUtc": "2026-01-15T10:30:00Z",
  "completedAtUtc": "2026-01-15T10:30:00Z"
}
```


## `POST /api/v1/wallet/transfer`

Transfiere saldo a otra billetera PayID.


| Parámetro | Ubicación | Tipo | Requerido | Descripción |
|---|---|---|---|---|
| `Idempotency-Key` | header | string | Sí | Clave única por operación. |


**Request** (`TransferRequest`)

```json
{
  "toUserId": "5b1d2c3e-1111-4c5d-8e9f-a0b1c2d3e4f5",
  "amount": 30,
  "description": "Pasaje compartido"
}
```


**Respuestas**

| Código | Descripción | Cuerpo |
|---|---|---|
| 201 | Transferencia procesada (Rejected si no hay saldo). | PaymentDto |
| 200 | Reintento idempotente. | PaymentDto |
| 400 | Monto fuera de rango o transferencia a sí mismo. | ProblemDetails |

**Ejemplo de respuesta 201**

```json
{
  "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "type": "string",
  "method": "string",
  "amount": 1.0,
  "status": "string",
  "targetId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "reference": "string",
  "failureReason": "string",
  "createdAtUtc": "2026-01-15T10:30:00Z",
  "completedAtUtc": "2026-01-15T10:30:00Z"
}
```


## `GET /api/v1/wallet/transactions`

Movimientos de la billetera.


| Parámetro | Ubicación | Tipo | Requerido | Descripción |
|---|---|---|---|---|
| `page` | query | int32 | No | Página (desde 1). |
| `size` | query | int32 | No | Tamaño de página (1 a 100). |


**Respuestas**

| Código | Descripción | Cuerpo |
|---|---|---|
| 200 | Página de movimientos de la billetera. | TransactionDtoPagedResult |

**Ejemplo de respuesta 200**

```json
{
  "items": [
    {
      "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "paymentId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "account": "string",
      "type": "string",
      "amount": 1.0,
      "balanceAfter": 1.0,
      "description": "string",
      "createdAtUtc": "2026-01-15T10:30:00Z"
    }
  ],
  "page": 1,
  "size": 1,
  "total": 1
}
```

