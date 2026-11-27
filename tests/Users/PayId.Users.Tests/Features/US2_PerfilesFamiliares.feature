# language: es
Característica: US2 - Perfiles familiares
  Como titular de la cuenta
  Quiero administrar los perfiles de mis familiares
  Para gestionar sus documentos desde mi cuenta

  Escenario: Agregar un perfil familiar
    Dado que soy un titular autenticado
    Cuando agrego el perfil de "Lucía Torres" con parentesco "Child" nacida el "2015-04-02"
    Entonces la respuesta tiene el código 201
    Y al listar mis perfiles familiares aparece "Lucía Torres"

  Escenario: Editar un perfil familiar
    Dado que soy un titular autenticado
    Y agrego el perfil de "Mateo Torres" con parentesco "Child" nacida el "2018-09-10"
    Cuando cambio el nombre del perfil a "Mateo Torres Ramos"
    Entonces la respuesta tiene el código 200
    Y al listar mis perfiles familiares aparece "Mateo Torres Ramos"

  Escenario: Eliminar un perfil familiar
    Dado que soy un titular autenticado
    Y agrego el perfil de "Rosa Quispe" con parentesco "Parent" nacida el "1960-01-20"
    Cuando elimino el perfil
    Entonces la respuesta tiene el código 204
    Y al listar mis perfiles familiares no aparece "Rosa Quispe"

  Escenario: No se pueden registrar más de 5 perfiles
    Dado que soy un titular autenticado
    Y tengo 5 perfiles familiares registrados
    Cuando agrego el perfil de "Sexto Perfil" con parentesco "Other" nacida el "2000-01-01"
    Entonces la respuesta tiene el código 400

  Escenario: Otro titular no puede ver mis perfiles
    Dado que soy un titular autenticado
    Y agrego el perfil de "Ana Privada" con parentesco "Spouse" nacida el "1995-02-02"
    Cuando otro titular consulta ese perfil
    Entonces la respuesta tiene el código 403
