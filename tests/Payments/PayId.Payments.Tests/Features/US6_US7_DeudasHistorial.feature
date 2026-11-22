# language: es
Característica: US6 y US7 - Pago de deudas e historial de transacciones

  Escenario: US6 - Pagar una deuda con tarjeta
    Dado que soy un usuario de la billetera
    Y consulto mis deudas pendientes
    Cuando pago la primera deuda con tarjeta
    Entonces el pago queda en estado "Completed"
    Y la deuda figura como "Paid"

  Escenario: US6 - Una deuda pagada no se puede pagar otra vez
    Dado que soy un usuario de la billetera
    Y consulto mis deudas pendientes
    Y pago la primera deuda con tarjeta
    Cuando pago la primera deuda con tarjeta con una nueva clave
    Entonces la respuesta tiene el código 409

  Escenario: US7 - Consultar el historial paginado
    Dado que soy un usuario de la billetera
    Y mi billetera tiene S/ 100.00
    Y transfiero S/ 30.00 a otro usuario
    Cuando consulto mi historial con tamaño de página 1
    Entonces el historial tiene 2 movimientos en total
    Y el primer movimiento es de tipo "TransferOut" por S/ -30.00
