# Documentación OpenAPI de PayID

Cada microservicio expone Swagger UI en `/swagger` y el documento en `/swagger/v1/swagger.json`.
Estos archivos se generaron desde los servicios en ejecución (`scripts/export-openapi.sh`) y `scripts/openapi_to_markdown.py`.

| Microservicio | Operaciones | Documentadas | Markdown | OpenAPI |
|---|---|---|---|---|
| PayID academic API | 3 | 3 | [academic.md](academic.md) | [academic.swagger.json](academic.swagger.json) |
| PayID audit API | 1 | 1 | [audit.md](audit.md) | [audit.swagger.json](audit.swagger.json) |
| PayID compliance API | 3 | 3 | [compliance.md](compliance.md) | [compliance.swagger.json](compliance.swagger.json) |
| PayID documents API | 7 | 7 | [documents.md](documents.md) | [documents.swagger.json](documents.swagger.json) |
| PayID identity API | 6 | 6 | [identity.md](identity.md) | [identity.swagger.json](identity.swagger.json) |
| PayID notifications API | 3 | 3 | [notifications.md](notifications.md) | [notifications.swagger.json](notifications.swagger.json) |
| PayID payments API | 11 | 11 | [payments.md](payments.md) | [payments.swagger.json](payments.swagger.json) |
| PayID security API | 4 | 4 | [security.md](security.md) | [security.swagger.json](security.swagger.json) |
| PayID users API | 8 | 8 | [users.md](users.md) | [users.swagger.json](users.swagger.json) |
| **Total** | **46** | **46** (100 %) | | |

Una operación cuenta como documentada si tiene resumen y todas sus respuestas tienen descripción.

Autenticación: todas las operaciones exigen `Authorization: Bearer <JWT>` salvo `POST /api/v1/users`, `POST /api/v1/auth/login` y `POST /api/v1/auth/refresh`.
Los ejemplos usan los valores `<example>` de los DTO; si un campo no declara ejemplo se muestra un valor genérico de su tipo.
