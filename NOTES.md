# Notes

Design decisions, assumptions, and the things I deliberately left out. Anything that isn't obvious from reading the code belongs here.

## Assumptions and simplifications

### Pricing

- **Volume discount thresholds use total units across the order**, not units per product, and not lifetime units per customer. So ordering 3 of product A and 7 of product B counts as 10 units → tier 2 (20% off). The spec just says "if a customer purchases X or more units", and a single-order interpretation matches how the endpoint is shaped (one customer, one set of products, one decision).

- **"Most expensive product" = the line with the highest unit price after the regional multiplier**. The 15% holiday discount applies to that line's full subtotal (unit price × quantity), not just one unit. Reasoning: discounting only one unit out of a bulk line would make the rule almost meaningless for real orders. Easy to switch to "discount one unit" if the business prefers.

- **Region comes from `Customer.Region`** and is set at customer creation. No IP lookup, no per-order override. The spec explicitly allowed this.

- **Polish bank holidays = 10 fixed + 4 floating dates**. Fixed: Jan 1, Jan 6, May 1, May 3, Aug 15, Nov 1, Nov 11, Dec 24, 25, 26. Floating: Easter Sunday and Monday, Pentecost (Easter + 49), Corpus Christi (Easter + 60). Easter date is computed using the Gauss algorithm — pure math, no lookup table, works for any year.

- **Black Friday = Friday after the 4th Thursday of November** (US definition). It's a sales event, not a Polish bank holiday — treated as a separate discount category per the spec.

- **Discounts don't stack**. The engine computes every applicable discount candidate (volume, Black Friday, holiday, "no discount"), and picks the one that gives the customer the lowest total. Equivalent to "apply the highest discount from the customer's perspective".

- **"Today" is injectable** via the `IClock` abstraction. Production uses `SystemClock` (UTC). Tests pin "today" to any date through `FakeClock`, which makes discount logic deterministic regardless of when the suite runs.

- **All money values are rounded to 2 decimal places** using `MidpointRounding.AwayFromZero` (banker's rounding would be more correct for finance, but predictable rounding is more important here).

### Persistence

- **SQLite, file-based**. Trivial to set up, zero ops, fine for a coding task. Schema is generated from EF Core migrations applied at startup (`Database.MigrateAsync`), plus a small seed (3 customers — one per region — and 3 products) so the API is usable out of the box.

- **No `DesignTimeDbContextFactory`**. EF Core tools can discover the `DbContext` through the startup project's DI registration, so a dedicated factory just duplicates the connection string config in another place. Adding new migrations is a one-liner documented in the README.

- **No soft deletes, no audit columns, no created/updated timestamps**. Out of scope.

### API

- **No authentication or authorization**. Out of scope.

- **No pagination, filtering, or sorting on `GET /products`**. With a handful of seeded products it's overkill. For a real catalog you'd want skip/take and indexing.

- **No `PATCH` or `DELETE` on products**. Only the endpoints the spec asked for.

- **No idempotency keys on `POST /orders`**. Retrying the same order would create two of them. Out of scope but worth flagging — in production you'd want a deduplication mechanism for non-idempotent POSTs.

- **OpenAPI / Scalar exposed in every environment**, not just Development. Recruiters shouldn't have to mess with `ASPNETCORE_ENVIRONMENT` to see the API surface.

### Testing

- **Integration tests share a single in-memory SQLite database per test class** via `IClassFixture`. Faster than per-test isolation, but tests don't start with an empty DB — they either create their own fixtures through the API (e.g. `Post_order_decreases_stock_in_database` creates its own product) or tolerate seeded data. Documented trade-off; full isolation per test would be cleaner but slower.

- **`EnsureCreatedAsync` in tests, `MigrateAsync` in production**. Tests build the schema directly from the model — fast, and we're not trying to verify migrations there. Production replays migration history so the schema matches what's been deployed.

- **`FakeClock` lives in both test projects**. Two copies, deliberate. The alternative (a shared test-doubles package) didn't feel proportional for two files; if either test project grew significantly I'd extract them.

## Trade-offs

- **MediatR vs. plain handlers** — added a dependency, but the pipeline behaviors (validation today, easily logging or transactions tomorrow) and the uniform shape of every feature pay it back fast.

- **FluentValidation vs. data annotations** — more verbose setup, but rules are first-class code (testable, composable). Cross-field rules like "no duplicate product IDs in an order" are trivial to express here and awkward with annotations.

- **Clean Architecture for a small project** — definitely overkill on file count. But it mirrors how a real system would scale, makes responsibilities obvious for a reviewer, and means the Domain has zero external dependencies. Worth the trade for clarity.

- **`AddInfrastructure(string)` instead of `AddInfrastructure(IConfiguration)`** — Infrastructure shouldn't know about ASP.NET hosting abstractions. The composition root in `Program.cs` reads config, the layers below get plain values. Easier to test and reuse.

- **In-memory SQLite for integration tests vs. Testcontainers Postgres** — order of magnitude faster, no Docker dependency. Doesn't catch Postgres-specific behavior, but for a CRUD-heavy task with simple SQL the trade is fine.

- **One file per CQRS feature** — `CreateOrderCommand.cs` contains the command record, validator, and handler. Fewer files to navigate, related code together. Loses strict one-class-per-file purity but improves signal-to-noise for small features.

- **Domain entities expose `private set` properties and factory-style constructors with business invariants in methods** (e.g. `Product.DecreaseStock`) — proper DDD, prevents invalid state. The downside is EF Core needs the private parameterless constructor (it's there) and migration tooling stays happy.

## What was deliberately left out

- Authentication / authorization / rate limiting
- Pagination, filtering, sorting on collections
- Domain events / outbox pattern for orders
- Idempotency keys on POST endpoints
- Structured logging (Serilog), OpenTelemetry tracing
- Dockerfile / docker-compose
- CI/CD pipeline (GitHub Actions, etc.)
- Health checks endpoint
- API versioning
- Concurrency control (no `RowVersion` / optimistic locking on stock)
