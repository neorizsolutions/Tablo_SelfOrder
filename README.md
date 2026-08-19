# Tablu - Multi-Tenant Restaurant SaaS

Tablu is a clean-architecture, multi-tenant Software-as-a-Service (SaaS) platform built for restaurant operations.

This repository is currently in **Phase 0: Project Foundation**.

## Technology Stack
- **Backend**: ASP.NET Core (.NET 8), Entity Framework Core 8, PostgreSQL 17, Serilog, FluentValidation, Swagger/OpenAPI.
- **Frontend**: React, TypeScript, Vite.
- **Testing**: xUnit, FluentAssertions, NSubstitute.

## Project Structure
- `/src/`: Application source code split into Clean Architecture layers:
  - `Tablu.Domain`: Domain Core. Base entity types and domain interfaces.
  - `Tablu.Application`: Application Core. Use cases, validation, interfaces, DTOs.
  - `Tablu.Infrastructure`: Data access (EF Core, PostgreSQL) and external services.
  - `Tablu.Api`: Web API presentation layer.
- `/tests/`: Automated test suites:
  - `Tablu.UnitTests`: Unit testing focusing on core domain and application rules.
  - `Tablu.IntegrationTests`: Integration testing verifying API, database, and pipeline behavior.
- `/frontend/`: Frontend React applications:
  - `tablu-web`: React + TypeScript + Vite portal.
- `/docs/`: Developer and architecture documentation.

## Running the Application

For setup instructions and local execution requirements, see [Development Setup Guide](docs/development-setup.md).
