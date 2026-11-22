# language: es
Característica: US17 - API de documentos
  Como desarrollador del frontend
  Quiero registrar y consultar documentos mediante la API
  Para mostrar la billetera de identidad del usuario

  Escenario: Registrar un pasaporte y consultarlo
    Dado que soy un usuario autenticado
    Cuando registro un documento "Passport" con número "P1234567" que vence en 400 días
    Entonces la respuesta tiene el código 201
    Y el documento queda en estado "Active"
    Y al listar mis documentos aparece el número "P1234567"

  Escenario: Registrar un documento duplicado
    Dado que soy un usuario autenticado
    Y registro un documento "Passport" con número "P7654321" que vence en 400 días
    Cuando registro un documento "Passport" con número "P7654321" que vence en 400 días
    Entonces la respuesta tiene el código 409

  Escenario: Consultar sin token
    Cuando consulto mis documentos sin token
    Entonces la respuesta tiene el código 401
