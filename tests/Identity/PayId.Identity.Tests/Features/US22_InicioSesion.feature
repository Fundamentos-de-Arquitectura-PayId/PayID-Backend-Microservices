# language: es
Característica: US22 - Inicio de sesión con bloqueo por intentos fallidos
  Como usuario
  Quiero que mi cuenta se bloquee tras varios intentos fallidos
  Para evitar accesos no autorizados

  Antecedentes:
    Dado que existe una cuenta registrada con la contraseña "Segura2025"

  Escenario: Inicio de sesión exitoso
    Cuando inicio sesión con la contraseña "Segura2025"
    Entonces la respuesta tiene el código 200

  Escenario: La cuenta se bloquea al quinto intento fallido
    Cuando inicio sesión 4 veces con la contraseña "Incorrecta1"
    Y inicio sesión con la contraseña "Incorrecta1"
    Entonces la respuesta tiene el código 423
    Y se publica el evento AccountLocked de mi cuenta

  Escenario: Una cuenta bloqueada no permite ingresar aunque la contraseña sea correcta
    Cuando inicio sesión 5 veces con la contraseña "Incorrecta1"
    Y inicio sesión con la contraseña "Segura2025"
    Entonces la respuesta tiene el código 423
