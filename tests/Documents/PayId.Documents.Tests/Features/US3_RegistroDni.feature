# language: es
Característica: US3 - Registro del DNI con validación RENIEC
  Como usuario
  Quiero registrar mi DNI y que se valide con RENIEC
  Para que mi documento digital tenga validez

  Escenario: El DNI queda pendiente hasta que Identidad lo valida
    Dado que soy un usuario autenticado
    Cuando registro un documento "DNI" con número "45678912" que vence en 2000 días
    Entonces el documento queda en estado "PendingValidation"
    Y se publica el evento DocumentRegistered del documento
    Cuando Identidad publica IdentityValidated para el documento
    Entonces al consultar el documento su estado es "Active"

  Escenario: El DNI rechazado por RENIEC queda rechazado
    Dado que soy un usuario autenticado
    Cuando registro un documento "DNI" con número "99123456" que vence en 2000 días
    Y Identidad publica IdentityValidationRejected para el documento
    Entonces al consultar el documento su estado es "Rejected"
