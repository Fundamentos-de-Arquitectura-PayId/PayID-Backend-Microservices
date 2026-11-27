# language: es
Característica: US3 - Validación de identidad con RENIEC
  Como usuario que registra su DNI
  Quiero que PayID valide mi identidad con RENIEC
  Para usar mi documento digital con respaldo oficial

  Antecedentes:
    Dado que existe una cuenta registrada con la contraseña "Segura2025"

  Escenario: DNI válido queda verificado
    Cuando solicito la validación del DNI "45678912"
    Entonces la respuesta tiene el código 201
    Y el estado de la validación es "Verified"
    Y se publica el evento IdentityValidated de mi cuenta

  Escenario: DNI inexistente es rechazado
    Cuando solicito la validación del DNI "99123456"
    Entonces la respuesta tiene el código 201
    Y el estado de la validación es "Rejected"

  Escenario: RENIEC no disponible deja la validación pendiente
    Cuando solicito la validación del DNI "55123456"
    Entonces la respuesta tiene el código 202
    Y el estado de la validación es "Pending"
    Y al consultar la validación su estado sigue siendo "Pending"

  Escenario: El registro de un DNI en Documentos inicia la validación
    Cuando el servicio de Documentos publica DocumentRegistered de tipo "DNI" con número "45670000"
    Entonces se publica el evento IdentityValidated de mi cuenta
