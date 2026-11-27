# language: es
Característica: Académico - Credenciales verificadas con SUNEDU
  Como egresado
  Quiero registrar mi grado académico en PayID
  Para mostrarlo verificado junto con mis documentos

  Escenario: Grado que figura en SUNEDU queda verificado
    Dado que soy un egresado autenticado
    Cuando registro el grado "Bachiller en Ingeniería de Software" con código "UPC-2025-0001"
    Entonces la respuesta tiene el código 201
    Y la credencial queda en estado "Verified"

  Escenario: Grado que no figura en SUNEDU es rechazado
    Dado que soy un egresado autenticado
    Cuando registro el grado "Bachiller en Derecho" con código "X-0000-0001"
    Entonces la credencial queda en estado "Rejected"

  Escenario: SUNEDU no disponible deja la credencial pendiente
    Dado que soy un egresado autenticado
    Cuando registro el grado "Título de Ingeniero" con código "UNAV-2025-0009"
    Entonces la credencial queda en estado "Pending"
