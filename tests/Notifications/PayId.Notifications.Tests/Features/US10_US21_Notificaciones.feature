# language: es
Característica: US9, US10 y US21 - Alertas y centro de notificaciones
  Como usuario
  Quiero recibir notificaciones de mis documentos, trámites y pagos
  Para enterarme a tiempo de lo que pasa con mi cuenta

  Escenario: US9 - Alerta de documento por vencer
    Dado que soy un usuario con el centro de notificaciones vacío
    Cuando Documentos publica que mi pasaporte vence en 15 días
    Entonces tengo 1 notificación no leída
    Y la notificación más reciente tiene el título "Documento por vencer"

  Escenario: US10 - Notificación de cambio de estado de un trámite
    Dado que soy un usuario con el centro de notificaciones vacío
    Cuando Documentos publica que mi renovación cambió a "InProgress"
    Entonces la notificación más reciente tiene el título "Actualización de trámite"
    Y el mensaje de la notificación más reciente contiene "en proceso"

  Escenario: US21 - Marcar una notificación como leída
    Dado que soy un usuario con el centro de notificaciones vacío
    Y Pagos publica que completé un pago de S/ 20.00
    Cuando marco la notificación más reciente como leída
    Entonces la respuesta tiene el código 204
    Y tengo 0 notificaciones no leídas

  Escenario: US21 - Bandeja paginada
    Dado que soy un usuario con el centro de notificaciones vacío
    Y Pagos publica que completé un pago de S/ 20.00
    Y Pagos publica que completé un pago de S/ 35.50
    Y Documentos publica que mi pasaporte vence en 5 días
    Cuando consulto mis notificaciones con tamaño de página 2
    Entonces la página tiene 2 notificaciones de un total de 3
