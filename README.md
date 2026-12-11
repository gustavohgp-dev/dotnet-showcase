# dotnet-showcase

[![CI](https://github.com/gustavohgp-dev/dotnet-showcase/actions/workflows/ci.yml/badge.svg)](https://github.com/gustavohgp-dev/dotnet-showcase/actions/workflows/ci.yml)

REST API for game inventory management: ASP.NET Core 10, PostgreSQL, JWT auth, Testcontainers integration tests, GitHub Actions CI.

## Features

- ASP.NET Core 10 Web API with controller-based routing
- JWT bearer authentication for inventory writes
- PostgreSQL persistence through Entity Framework Core 10
- Docker Compose setup with persistent database storage
- EF Core migrations for the PostgreSQL schema
- Data annotations and controller model validation
- Global exception handling middleware
- Swagger UI with bearer-token support in development
- Unit tests with xUnit and EF Core's in-memory provider
- PostgreSQL HTTP integration tests using Testcontainers
- GitHub Actions CI for restore, build, tests, and Docker image build
- Multi-stage Dockerfile for the API

## Tech Stack

| Area | Technology |
|---|---|
| Runtime | .NET 10 / ASP.NET Core |
| Data | Entity Framework Core 10 / Npgsql |
| Database | PostgreSQL 17 |
| Authentication | JWT bearer authentication |
| API documentation | Swagger / OpenAPI |
| Testing | xUnit, EF Core InMemory, ASP.NET Core Mvc.Testing, Testcontainers |
| Containers | Docker and Docker Compose |
| CI | GitHub Actions |

## Solution Structure

| Path | Purpose |
|---|---|
| `DotNetGameInventoryAPI/` | ASP.NET Core API project |
| `DotNetGameInventoryAPI/Controllers/` | Authentication and inventory HTTP endpoints |
| `DotNetGameInventoryAPI/Data/` | EF Core `AppDbContext` |
| `DotNetGameInventoryAPI/Migrations/` | PostgreSQL EF Core migration and model snapshot |
| `DotNetGameInventoryAPI/Models/` | Inventory entities and request DTOs |
| `DotNetGameInventoryAPI/Services/` | Inventory business and persistence service |
| `DotNetGameInventoryAPI/Middleware/` | Global exception handling |
| `DotNetGameInventoryAPI/compose.yaml` | PostgreSQL 17 and API containers |
| `DotNetGameInventoryAPI/.env` | Local Compose database credentials |
| `DotNetGameInventoryAPI/Dockerfile` | Multi-stage API image build |
| `GameInventoryApi.Tests/` | Unit and PostgreSQL integration tests |
| `.github/workflows/ci.yml` | CI workflow |
| `DotNetInventory.sln` | Solution file |

## API Endpoints

| Method | Endpoint | Authentication | Description |
|---|---|---|---|
| `POST` | `/Auth/login` | None | Returns a JWT bearer token |
| `GET` | `/Inventory` | None | Get all inventory items |
| `GET` | `/Inventory/{id}` | None | Get an inventory item by ID |
| `POST` | `/Inventory` | Required | Create an inventory item |
| `PUT` | `/Inventory/{id}` | Required | Update an inventory item |
| `DELETE` | `/Inventory/{id}` | Required | Delete an inventory item |

Swagger UI is available in the Development environment, typically at `http://localhost:5014/swagger`.

## Architecture and Limitations

The controllers handle HTTP concerns, while the inventory service keeps inventory operations and persistence out of the controller layer. This makes the service independently unit-testable and keeps the API layer focused on request and response behavior. Request DTOs are separate from EF Core entities so the API controls which fields clients can submit and does not have to expose its persistence model as its contract.

The exception-handling middleware is registered before the remaining request pipeline so it can catch unhandled downstream request exceptions, log them, and return a consistent JSON error response. In Development, the API applies EF Core migrations during startup; migration failures stop startup instead of leaving the API running against a missing or outdated schema. Production migrations should be applied as a deliberate deployment step rather than automatically by every API instance.

This is a learning/demo project, not production-ready. The checked-in `admin`/`123` login, development JWT signing key, and local Compose database password are deliberately disposable demo values, not credentials for any external account or service. For production, replace the hardcoded user with managed identity storage and password hashing, and inject unique secrets from a secret manager.

Important limitations include:

- Authentication accepts one hardcoded demo user; there is no user store, password hashing, or role-based authorization.
- Inventory reads are public; only create, update, and delete require authentication.
- Automatic migrations run only in Development. Production deployments need a controlled migration step and a database backup/recovery strategy.
- There is no rate limiting, refresh-token flow, or production observability setup.

## Authentication

The demo login credentials are:

```json
{
  "username": "admin",
  "password": "123"
}
```

Request a token:

```powershell
$login = Invoke-RestMethod `
  -Method Post `
  -Uri "http://localhost:5014/Auth/login" `
  -ContentType "application/json" `
  -Body '{"username":"admin","password":"123"}'

$headers = @{ Authorization = "Bearer $($login.token)" }
```

The POST, PUT, and DELETE inventory endpoints require `Authorization: Bearer <token>`.

> The credentials and JWT settings are development/demo values. Replace them with secure configuration and a production secrets manager before deploying.

## Run with Docker Compose

From the repository root, start PostgreSQL and the API:

```powershell
docker compose -f DotNetGameInventoryAPI/compose.yaml up --build -d
```

Compose provides:

- PostgreSQL 17 on host port `5433`
- The API on host port `8080`
- A persistent named volume named `inventory_pg_data`
- A database health check before the API starts

The API container runs in Development, so it applies pending EF Core migrations at startup. Once both services are healthy, open `http://localhost:8080/swagger`.

Stop the containers without deleting data:

```powershell
docker compose -f DotNetGameInventoryAPI/compose.yaml down
```

Reset the database volume only when local data should be deleted:

```powershell
docker compose -f DotNetGameInventoryAPI/compose.yaml down -v
```

Changing `.env` does not change credentials in an already initialized PostgreSQL volume.

## Run Locally

Requirements:

- .NET 10 SDK
- Docker Desktop or another Docker-compatible engine

Start the database:

```powershell
docker compose -f DotNetGameInventoryAPI/compose.yaml up -d db
```

Set the host connection string and run the API:

```powershell
$env:ConnectionStrings__InventoryDb = "Host=localhost;Port=5433;Database=inventory;Username=inventory;Password=qwerty"

dotnet run --project DotNetGameInventoryAPI/DotNetGameInventoryAPI.csproj
```

The local launch profile uses `http://localhost:5014`. Configuration precedence allows environment variables to override `appsettings.json` and `appsettings.Development.json`.

The API applies pending migrations automatically in Development. To install the EF Core CLI for creating or inspecting migrations:

```powershell
dotnet tool install --global dotnet-ef
```

## Testing

The test project combines in-memory service tests with HTTP-level PostgreSQL integration tests.

Run the complete solution:

```powershell
dotnet restore DotNetInventory.sln
dotnet build DotNetInventory.sln --no-restore
dotnet test DotNetInventory.sln --no-build --no-restore
```

Docker must be running because `InventoryApiTests` use Testcontainers to start disposable PostgreSQL 17 containers. Each test class resets the PostgreSQL database before tests run, so integration tests do not depend on local Compose data.

There are currently 6 unit tests and 10 PostgreSQL integration tests. The integration tests cover login-protected creation, public inventory reads, invalid create/update input, successful updates and deletes, missing-item behavior, and unauthorized creation.

The integration test fixture verifies that the API's `AppDbContext` uses the Testcontainers connection and applies migrations automatically.

## Build the Docker Image

The Docker build context is the API project directory:

```powershell
docker build `
  --file DotNetGameInventoryAPI/Dockerfile `
  --tag dotnet-game-inventory-api:local `
  DotNetGameInventoryAPI
```

## Continuous Integration

`.github/workflows/ci.yml` runs on pushes and pull requests targeting `main`. The workflow:

1. Checks out the repository.
2. Installs .NET 10.
3. Restores `DotNetInventory.sln`.
4. Builds the complete solution.
5. Runs unit and Testcontainers PostgreSQL integration tests.
6. Builds the API Docker image.

The workflow does not publish an image or depend on a local PostgreSQL database.

## Tutorial

The modernization steps and implementation checkpoints are documented in [UPGRADE_TUTORIAL_PLAN.md](DotNetGameInventoryAPI/UPGRADE_TUTORIAL_PLAN.md).
