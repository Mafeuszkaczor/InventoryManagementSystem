# Inventory Management System

Small REST API for managing products and placing orders. Handles regional pricing, volume discounts, and seasonal promotions on top of a SQLite-backed catalog.

Built as a recruitment task. The design decisions and what was deliberately left out are explained in [NOTES.md](NOTES.md).

## Stack

- .NET 10, ASP.NET Core
- EF Core 10 + SQLite
- MediatR (CQRS)
- FluentValidation
- xUnit + FluentAssertions
- OpenAPI (Microsoft.AspNetCore.OpenApi) + Scalar for the interactive docs

## Running it

You need .NET 10 SDK installed.

```bash
dotnet run --project InventoryManagementSystem
```

On first start the app creates `inventory.db` (SQLite, file in the working directory), applies EF Core migrations, and seeds 3 customers (one per region) and 3 products so you can hit the API immediately.

Once it's running, open the interactive API reference:

```
https://localhost:<port>/scalar/v1
```

The port is in `InventoryManagementSystem/Properties/launchSettings.json`. The raw OpenAPI document lives at `/openapi/v1.json`.

## Tests

```bash
dotnet test
```

Runs unit tests (pricing engine, holiday provider, order handler) and integration tests (full HTTP scenarios). Integration tests use in-memory SQLite via `WebApplicationFactory<Program>` — they do **not** touch the file-based `inventory.db`.

## Endpoints

| Method | Path | What it does |
|---|---|---|
| GET | `/products` | List all products |
| POST | `/products` | Create a product (name, description, price, stock) |
| POST | `/orders` | Create an order; validates stock, computes discounts, decreases stock |

Detailed request/response shapes and possible status codes are in the OpenAPI doc.

### Error responses

Everything follows RFC 7807 `application/problem+json`:

| Scenario | Status |
|---|---|
| Validation error (missing field, wrong length, etc.) | 400 |
| Customer or product not found | 404 |
| Insufficient stock for an order line | 409 |
| Unexpected server error | 500 |

## Project structure

Clean Architecture, four projects + two test projects:

```
InventoryManagementSystem.Domain          ← entities, enums, business invariants
InventoryManagementSystem.Application     ← CQRS handlers, validators, pricing engine, abstractions
InventoryManagementSystem.Infrastructure  ← EF Core, SQLite DbContext, migrations, system clock, holiday provider
InventoryManagementSystem                 ← ASP.NET Core host, controllers, middleware
tests/
  InventoryManagementSystem.UnitTests
  InventoryManagementSystem.IntegrationTests
```

Dependencies flow inward: API → Infrastructure → Application → Domain. The Domain layer depends on nothing.

### CQRS layout per feature

Each command/query is a single file containing the request record, its validator, and its handler:

```
Features/Orders/Commands/CreateOrderCommand.cs
  - CreateOrderCommand               (request record, IRequest<CreateOrderResponse>)
  - CreateOrderCommandValidator      (FluentValidation rules)
  - CreateOrderCommandHandler        (the logic)
```

Response DTOs and input sub-records live separately under `Application/Dtos/<Feature>/`.

## Configuration

`appsettings.json`:

```json
{
  "ConnectionStrings": {
    "Sqlite": "Data Source=inventory.db"
  }
}
```

The connection string is required. If it's missing the app fails fast at startup with a clear error — silent fallbacks for critical config are a smell.

The `IClock` abstraction lets tests inject any "today" (used to verify date-dependent discount logic deterministically). Production uses `SystemClock` (UTC).

## Adding new migrations

There's intentionally no `DesignTimeDbContextFactory` — EF Core tools discover the `DbContext` through the startup project's DI registration:

```bash
dotnet ef migrations add <Name> \
  --project InventoryManagementSystem.Infrastructure \
  --startup-project InventoryManagementSystem
```

Migrations are applied automatically at app startup via `Database.MigrateAsync()`, so you don't need to run `database update` manually.
