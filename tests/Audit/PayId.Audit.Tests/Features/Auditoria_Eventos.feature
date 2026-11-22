# language: es
Característica: Auditoría - Registro inmutable de eventos
  Como responsable de cumplimiento
  Quiero un registro de todos los eventos del sistema
  Para reconstruir lo que pasó con cada cuenta

  Escenario: Un pago completado queda auditado
    Dado que soy un usuario de PayID
    Cuando Pagos publica PaymentCompleted para mi cuenta
    Entonces mi registro de auditoría contiene el evento "PaymentCompleted"

  Escenario: Un evento repetido se registra una sola vez
    Dado que soy un usuario de PayID
    Cuando el mismo evento AccountLocked llega 2 veces
    Entonces mi registro de auditoría tiene 1 evento "AccountLocked"
