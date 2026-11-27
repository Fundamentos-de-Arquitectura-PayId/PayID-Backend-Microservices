# language: es
Característica: Sprint 2 - Dispositivos de confianza e incidentes de seguridad
  Como usuario
  Quiero registrar mis dispositivos de confianza y conocer los incidentes de mi cuenta
  Para proteger el acceso a mis documentos y pagos

  Escenario: Registrar un dispositivo de confianza
    Dado que soy un usuario autenticado en Seguridad
    Cuando registro el dispositivo "iphone-ana" con plataforma "iOS"
    Entonces la respuesta tiene el código 201
    Y mis dispositivos activos son 1

  Escenario: No se permiten más de 5 dispositivos activos
    Dado que soy un usuario autenticado en Seguridad
    Y tengo 5 dispositivos registrados
    Cuando registro el dispositivo "sexto" con plataforma "Web"
    Entonces la respuesta tiene el código 400

  Escenario: Revocar un dispositivo
    Dado que soy un usuario autenticado en Seguridad
    Y registro el dispositivo "tablet-ana" con plataforma "Android"
    Cuando revoco el dispositivo
    Entonces la respuesta tiene el código 204
    Y mis dispositivos activos son 0

  Escenario: Un bloqueo de cuenta queda registrado como incidente (US22)
    Dado que soy un usuario autenticado en Seguridad
    Cuando Identidad publica AccountLocked para mi cuenta
    Entonces mis incidentes incluyen "AccountLocked"
