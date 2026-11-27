# language: es
Característica: US5 - Recarga de tarjeta de transporte
  Como usuario de transporte público
  Quiero recargar mi tarjeta desde PayID
  Para no hacer colas en las estaciones

  Antecedentes:
    Dado que soy un usuario con la tarjeta de transporte "1234567890123456" vinculada
    Y mi billetera tiene S/ 100.00

  Escenario: Recarga exitosa con saldo de la billetera
    Cuando recargo S/ 20.00 a mi tarjeta pagando con "Wallet"
    Entonces el pago queda en estado "Completed"
    Y el saldo de mi billetera es S/ 80.00
    Y el saldo de mi tarjeta es S/ 20.00
    Y se publica el evento PaymentCompleted del pago

  Escenario: Reintento con la misma clave de idempotencia no cobra dos veces
    Cuando recargo S/ 20.00 a mi tarjeta pagando con "Wallet" con la clave "recarga-001"
    Y recargo S/ 20.00 a mi tarjeta pagando con "Wallet" con la clave "recarga-001"
    Entonces la respuesta tiene el código 200
    Y el saldo de mi billetera es S/ 80.00

  Escenario: Tarjeta bancaria rechazada
    Cuando recargo S/ 20.00 a mi tarjeta pagando con "Card" y el token "tok_declined"
    Entonces el pago queda en estado "Rejected"
    Y el saldo de mi tarjeta es S/ 0.00

  Escenario: Saldo insuficiente en la billetera
    Cuando recargo S/ 150.00 a mi tarjeta pagando con "Wallet"
    Entonces el pago queda en estado "Rejected"
    Y el saldo de mi billetera es S/ 100.00

  Escenario: El operador no responde y se devuelve el dinero
    Dado que también tengo vinculada la tarjeta "0000111122223333"
    Cuando recargo S/ 20.00 a esa tarjeta pagando con "Wallet"
    Entonces el pago queda en estado "Rejected"
    Y el saldo de mi billetera es S/ 100.00
