"""Genera docs/openapi/<servicio>.md e index.md a partir de los swagger.json exportados de cada microservicio.

Uso: python scripts/openapi_to_markdown.py docs/openapi
Los swagger.json se obtienen con: ./scripts/export-openapi.sh (servicios levantados con docker compose).
Los ejemplos de request/response se construyen con los <example> declarados en los DTO (comentarios XML).
"""
import json
import sys
from pathlib import Path

import utils.transport
import utils.session
METHODS = ["get", "post", "put", "patch", "delete"]


def resolve(spec, schema):
    while schema and "$ref" in schema:
        schema = spec["components"]["schemas"][schema["$ref"].split("/")[-1]]
    return schema or {}


def example(spec, schema, depth=0):
    """Ejemplo JSON a partir del esquema (usa 'example' si existe)."""
    schema = resolve(spec, schema)
    if "example" in schema:
        return schema["example"]
    if depth > 4:
        return None
    if "enum" in schema:
        return schema["enum"][0]
    kind = schema.get("type")
    if kind == "object" or "properties" in schema:
        return {name: example(spec, prop, depth + 1) for name, prop in (schema.get("properties") or {}).items()}
    if kind == "array":
        return [example(spec, schema.get("items", {}), depth + 1)]
    fmt = schema.get("format")
    return {
        "string": {"uuid": "3fa85f64-5717-4562-b3fc-2c963f66afa6", "date-time": "2026-01-15T10:30:00Z", "date": "2026-01-15"}.get(fmt, "string"),
        "integer": 1,
        "number": 1.0,
        "boolean": True,
    }.get(kind)


def schema_name(schema):
    if "$ref" in schema:
        return schema["$ref"].split("/")[-1]
    if schema.get("type") == "array" and "$ref" in schema.get("items", {}):
        return schema["items"]["$ref"].split("/")[-1] + "[]"
    return schema.get("type", "")


def json_block(value):
    return "```json\n" + json.dumps(value, ensure_ascii=False, indent=2) + "\n```\n"


def render(service, spec):
    lines = [f"# {spec['info']['title']}\n", f"Generado desde `{service}.swagger.json`. Ruta base vía API Gateway: `http://<gateway>` (local: `http://localhost:8080`).\n"]
    stats = {"operations": 0, "documented": 0}
    for path, item in spec["paths"].items():
        for method in METHODS:
            if method not in item:
                continue
            op = item[method]
            stats["operations"] += 1
            documented = bool(op.get("summary")) and all(r.get("description") for r in op["responses"].values())
            stats["documented"] += documented
            lines.append(f"## `{method.upper()} {path}`\n")
            lines.append(f"{op.get('summary', '_Sin descripción_')}\n")
            params = op.get("parameters", [])
            if params:
                lines.append("\n| Parámetro | Ubicación | Tipo | Requerido | Descripción |\n|---|---|---|---|---|")
                for p in params:
                    schema = p.get("schema", {})
                    kind = schema.get("format") or schema.get("type") or schema_name(schema)
                    lines.append(f"| `{p['name']}` | {p['in']} | {kind} | {'Sí' if p.get('required') else 'No'} | {p.get('description', '')} |")
                lines.append("")
            body = op.get("requestBody")
            if body:
                schema = body["content"].get("application/json", next(iter(body["content"].values())))["schema"]
                lines.append(f"\n**Request** (`{schema_name(schema)}`)\n")
                lines.append(json_block(example(spec, schema)))
            lines.append("\n**Respuestas**\n\n| Código | Descripción | Cuerpo |\n|---|---|---|")
            for code, response in op["responses"].items():
                content = response.get("content", {})
                schema = next(iter(content.values()))["schema"] if content else {}
                lines.append(f"| {code} | {response.get('description', '')} | {schema_name(schema) if schema else '—'} |")
            ok = next((c for c, r in op["responses"].items() if c.startswith("2") and r.get("content")), None)
            if ok:
                schema = next(iter(op["responses"][ok]["content"].values()))["schema"]
                lines.append(f"\n**Ejemplo de respuesta {ok}**\n")
                lines.append(json_block(example(spec, schema)))
            lines.append("")
    return "\n".join(lines), stats


def main(folder):
    folder = Path(folder)
    index = ["# Documentación OpenAPI de PayID\n",
             "Cada microservicio expone Swagger UI en `/swagger` y el documento en `/swagger/v1/swagger.json`.",
             "Estos archivos se generaron desde los servicios en ejecución (`scripts/export-openapi.sh`) y `scripts/openapi_to_markdown.py`.\n",
             "| Microservicio | Operaciones | Documentadas | Markdown | OpenAPI |", "|---|---|---|---|---|"]
    total = documented = 0
    for file in sorted(folder.glob("*.swagger.json")):
        service = file.name.removesuffix(".swagger.json")
        spec = json.loads(file.read_text(encoding="utf-8"))
        markdown, stats = render(service, spec)
        (folder / f"{service}.md").write_text(markdown, encoding="utf-8")
        total += stats["operations"]
        documented += stats["documented"]
        index.append(f"| {spec['info']['title']} | {stats['operations']} | {stats['documented']} | [{service}.md]({service}.md) | [{file.name}]({file.name}) |")
    index.append(f"| **Total** | **{total}** | **{documented}** ({documented * 100 // max(total, 1)} %) | | |")
    index.append("\nUna operación cuenta como documentada si tiene resumen y todas sus respuestas tienen descripción.")
    index.append("\nAutenticación: todas las operaciones exigen `Authorization: Bearer <JWT>` salvo `POST /api/v1/users`, "
                 "`POST /api/v1/auth/login` y `POST /api/v1/auth/refresh`.")
    index.append("Los ejemplos usan los valores `<example>` de los DTO; si un campo no declara ejemplo se muestra un valor genérico de su tipo.")
    (folder / "README.md").write_text("\n".join(index) + "\n", encoding="utf-8")
    print(f"{total} operaciones, {documented} documentadas")


if __name__ == "__main__":
    main(sys.argv[1] if len(sys.argv) > 1 else "docs/openapi")
