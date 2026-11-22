# PayID Backend — Microservicios

Backend de PayID (billetera de identidad y pagos) refactorizado a microservicios según el capítulo IV y V del Trabajo Final de Fundamentos de Arquitectura de Software (1ASI0657).

> En construcción: la guía completa de ejecución se completa en las siguientes ramas `feature/*`.

## Requisitos

- Docker Desktop (Compose v2)
- .NET SDK 9 (opcional, solo para compilar y probar fuera de Docker)

## Ejecución local

```bash
cp .env.example .env   # y reemplaza los valores
docker compose up --build
```
