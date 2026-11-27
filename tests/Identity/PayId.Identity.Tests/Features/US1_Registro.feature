# language: es
Característica: US1 - Registro de usuario con correo o celular
  Como ciudadano
  Quiero crear una cuenta con mi correo o mi número de celular
  Para acceder a mis documentos y pagos en PayID

  Escenario: Registro exitoso con correo electrónico
    Dado que no existe una cuenta con un correo nuevo
    Cuando me registro con ese correo y la contraseña "Segura2025"
    Entonces la respuesta tiene el código 201
    Y se publica el evento UserRegistered de mi cuenta

  Escenario: Registro exitoso con número de celular
    Dado que no existe una cuenta con un celular nuevo
    Cuando me registro con ese celular y la contraseña "Segura2025"
    Entonces la respuesta tiene el código 201

  Escenario: Registro rechazado por correo duplicado
    Dado que ya existe una cuenta con un correo registrado
    Cuando me registro con ese correo y la contraseña "Segura2025"
    Entonces la respuesta tiene el código 409

  Escenario: Registro rechazado por contraseña débil
    Dado que no existe una cuenta con un correo nuevo
    Cuando me registro con ese correo y la contraseña "corta"
    Entonces la respuesta tiene el código 400
