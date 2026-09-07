# Tablo — Multi-Tenant Restaurant Operating System

Tablo is a clean-architecture, multi-tenant SaaS platform built for restaurant operations and self-service QSR workflows.

This repository is currently in **Phase 1: Core Platform Build**.

## Technology Stack
- **Backend**: ASP.NET Core (.NET 8), Entity Framework Core 8, PostgreSQL, Serilog, FluentValidation, Swagger/OpenAPI.
- **Frontend**: React, TypeScript, Vite, Tailwind CSS.
- **Testing**: xUnit, FluentAssertions.

## Project Structure
- `/src/`: Application source code split into Clean Architecture layers:
  - `Tablo.Domain`: Domain Core. Entities, enums, domain exceptions, and business rules.
  - `Tablo.Application`: Application Core. Use cases, validation, interfaces, DTOs, services.
  - `Tablo.Infrastructure`: Data access (EF Core, PostgreSQL), JWT, security services.
  - `Tablo.Api`: Web API presentation layer (controllers, middleware, filters).
- `/tests/`: Automated test suites:
  - `Tablo.UnitTests`: Unit testing focusing on core domain and application rules.
  - `Tablo.IntegrationTests`: Integration testing verifying API, database, and pipeline behavior.
- `/frontend/`: Frontend React applications:
  - `tablo-web`: React + TypeScript + Vite staff/admin portal.
- `/docs/`: Developer and architecture documentation.

## Implemented Features (Phase 1)
- Multi-tenant authentication (JWT + refresh tokens, role/permission model)
- Order domain (Placed → Accepted → Preparing → Ready → Served)
- Payment architecture (server-side webhook verification, idempotent processing)
- Customer self-service ordering flow (QR → Menu → Cart → Checkout → Payment)
- Secure order collection QR / barcode token generation
- Scanner + order handover system
- Kitchen Display System (KDS) — three-column kanban, FIFO queue, idempotent transitions

## Database
- Engine: PostgreSQL
- Development database: `tablo`
- Connection string key: `DefaultConnection` in `appsettings.json`

## Running the Application

For setup instructions and local execution requirements, see [Development Setup Guide](docs/development-setup.md).
