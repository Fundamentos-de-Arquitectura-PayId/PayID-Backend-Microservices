# language: es
Característica: US4, US9 y US11 - Renovación, alertas de vencimiento y uso sin conexión

  Escenario: US4 - Solicitar la renovación de un documento
    Dado que soy un usuario autenticado
    Y registro un documento "DriverLicense" con número "Q12345678" que vence en 20 días
    Cuando solicito la renovación del documento
    Entonces la respuesta tiene el código 201
    Y la renovación queda en estado "Requested"
    Y se publica el evento RenewalStatusChanged del documento

  Escenario: US4 - No se permite una segunda renovación en curso
    Dado que soy un usuario autenticado
    Y registro un documento "DriverLicense" con número "Q87654321" que vence en 20 días
    Y solicito la renovación del documento
    Cuando solicito la renovación del documento
    Entonces la respuesta tiene el código 409

  Escenario: US9 - Alerta de documento por vencer
    Dado que soy un usuario autenticado
    Y registro un documento "Passport" con número "P5550001" que vence en 10 días
    Cuando se ejecuta la revisión de vencimientos
    Entonces se publica el evento DocumentExpiring del documento con 10 días restantes

  Escenario: US11 - Descargar el paquete de documentos para uso sin conexión
    Dado que soy un usuario autenticado
    Y registro un documento "Passport" con número "P5550002" que vence en 400 días
    Cuando descargo el paquete sin conexión
    Entonces la respuesta tiene el código 200
    Y el paquete contiene el documento y una firma "HMAC-SHA256"
