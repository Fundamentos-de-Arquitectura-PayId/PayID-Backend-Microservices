# language: es
Característica: US19 - Billetera digital
  Como usuario
  Quiero recargar mi billetera y transferir saldo
  Para pagar servicios desde PayID

  Escenario: Recargar la billetera con tarjeta
    Dado que soy un usuario de la billetera
    Cuando recargo mi billetera con S/ 100.00
    Entonces la respuesta tiene el código 201
    Y el saldo de mi billetera es S/ 100.00

  Escenario: Monto de recarga fuera de rango
    Dado que soy un usuario de la billetera
    Cuando recargo mi billetera con S/ 5.00
    Entonces la respuesta tiene el código 400

  Escenario: Transferir saldo a otro usuario
    Dado que soy un usuario de la billetera
    Y mi billetera tiene S/ 100.00
    Cuando transfiero S/ 30.00 a otro usuario
    Entonces el pago queda en estado "Completed"
    Y el saldo de mi billetera es S/ 70.00
    Y el saldo del destinatario es S/ 30.00

  Escenario: Transferencia sin saldo suficiente
    Dado que soy un usuario de la billetera
    Cuando transfiero S/ 30.00 a otro usuario
    Entonces el pago queda en estado "Rejected"
