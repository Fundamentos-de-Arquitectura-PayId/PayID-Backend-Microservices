# Evidencia pendiente

Este archivo lista lo que **no** se pudo verificar ni producir desde el repositorio. No se inventaron URLs, capturas ni resultados: cada punto necesita una acción del equipo.

| # | Pendiente | Por qué falta | Qué hacer | Criterio TF1 |
|---|---|---|---|---|
| E1 | **Despliegue real en Azure** y URL pública del gateway | No hay acceso a la suscripción ni a las credenciales OIDC | Seguir [docs/despliegue-azure.md](docs/despliegue-azure.md), ejecutar *Deploy Azure* y anotar aquí la URL y el enlace del run | Despliegue en la nube |
| E2 | Prueba de humo en la nube | Depende de E1 | `./scripts/smoke-test.sh https://<gateway>` y guardar la salida en `docs/evidencias/` | Despliegue en la nube |
| E3 | Capturas de Swagger UI, Jaeger y el portal de Azure | No se generan capturas sin la ejecución real | Tomarlas tras E1 y agregarlas a `docs/evidencias/` | Documentación |
| E4 | Integración real con **RENIEC** | Sin convenio ni credenciales; se usa el simulador o `Reniec__BaseUrl` | Configurar `Reniec__BaseUrl` (y la autenticación que exija el proveedor) en Key Vault | Requisitos funcionales (US3) |
| E5 | Integración real con **SUNEDU** | Sin API pública ni convenio | Implementar un adaptador HTTP de `ISuneduGateway` | Propuesto |
| E6 | Pasarela de pagos y operadores de transporte reales | Sin cuenta comercial ni API de los operadores | Implementar adaptadores de `IPaymentGateway` y `ITransportOperatorGateway` | Requisitos funcionales (US5, US6) |
| E7 | **Notificaciones push (FCM)** | `LoggingPushSender` solo registra en el log (TODO en el código) | Crear el proyecto de Firebase, guardar las credenciales en Key Vault e implementar `IPushSender` con FCM | US10, US21 |
| E8 | Un usuario MySQL por servicio en Azure | Por simplicidad se usa el administrador del servidor (D9) | Crear usuarios con permisos sobre su base y actualizar los secretos `db-<servicio>` | Seguridad |
| E9 | Red privada (VNet y endpoints privados) para MySQL, Redis y Event Hubs | La plantilla usa acceso público restringido a servicios de Azure | Agregar la VNet al entorno de Container Apps y endpoints privados | Seguridad |
| E10 | Resultados de pruebas de carga o rendimiento | No se ejecutaron | Opcional: k6 o Azure Load Testing contra el gateway | Atributos de calidad |
| E11 | Merge de `release/1.0.0` a `main` | Lo decide el equipo | Revisar y aprobar el PR de release | GitFlow |

## Evidencia ya disponible

- Pruebas unitarias, de integración y BDD: se ejecutan en GitHub Actions en cada PR (artefacto `test-results`).
- Ejecución local con `docker compose up` y prueba de humo extremo a extremo: [docs/evidencias/ejecucion-local.md](docs/evidencias/ejecucion-local.md).
- Contratos OpenAPI exportados de los servicios en ejecución: [docs/openapi/](docs/openapi/README.md).
