# language: es
Característica: Compliance - Consentimientos de datos personales (Ley 29733)
  Como usuario
  Quiero gestionar mis consentimientos de tratamiento de datos
  Para decidir cómo PayID usa mi información

  Escenario: Aceptar la política de privacidad
    Dado que soy un usuario autenticado en Compliance
    Cuando otorgo el consentimiento "PrivacyPolicy" versión "2026-01"
    Entonces la respuesta tiene el código 200
    Y el consentimiento "PrivacyPolicy" figura como otorgado

  Escenario: No se puede revocar un consentimiento obligatorio
    Dado que soy un usuario autenticado en Compliance
    Y otorgo el consentimiento "TermsAndConditions" versión "2026-01"
    Cuando revoco el consentimiento "TermsAndConditions" versión "2026-01"
    Entonces la respuesta tiene el código 400

  Escenario: Revocar el consentimiento de marketing
    Dado que soy un usuario autenticado en Compliance
    Y otorgo el consentimiento "Marketing" versión "2026-01"
    Cuando revoco el consentimiento "Marketing" versión "2026-01"
    Entonces la respuesta tiene el código 200
    Y el consentimiento "Marketing" figura como no otorgado
