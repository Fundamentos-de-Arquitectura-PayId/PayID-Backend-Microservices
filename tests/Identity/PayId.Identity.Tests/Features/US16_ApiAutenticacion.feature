# language: es
Característica: US16 - API de autenticación
  Como desarrollador del frontend
  Quiero una API de autenticación con tokens
  Para proteger los recursos de PayID

  Antecedentes:
    Dado que existe una cuenta registrada con la contraseña "Segura2025"

  Escenario: Credenciales válidas devuelven un token de acceso
    Cuando inicio sesión con la contraseña "Segura2025"
    Entonces la respuesta tiene el código 200
    Y recibo un access token y un refresh token

  Escenario: Credenciales inválidas devuelven 401
    Cuando inicio sesión con la contraseña "Incorrecta1"
    Entonces la respuesta tiene el código 401

  Escenario: Un recurso protegido sin token devuelve 401
    Cuando consulto una validación de identidad sin token
    Entonces la respuesta tiene el código 401
