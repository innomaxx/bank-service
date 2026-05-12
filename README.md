# BankService API

A .NET 10 Web API for ingesting, deduplicating, and querying customer transaction data.

## How to Run

**Prerequisites:** Docker and Docker Compose.

```bash
docker-compose up --build
```

The API will be available at `http://localhost:8080`. EF Core migrations run automatically on startup.

To run tests locally:

```bash
dotnet test tests/MaxInno.BankService.Tests/
```

---

## Endpoints

### POST /ingest/batch

Upload a CSV file. Accepts `multipart/form-data` with a `file` field.

CSV columns: `customer_id`, `transaction_date`, `amount`, `currency`, `source_channel`, `external_id` (optional).

```bash
curl -X POST http://localhost:8080/ingest/batch -F "file=@transactions.csv"
```

Response `200`:
```json
{
  "totalRows": 10000,
  "accepted": 9985,
  "rejected": 15,
  "errors": [
    { "row": 5, "field": "Amount", "message": "Amount must be a positive number." },
    { "row": 12, "message": "Duplicate transaction." }
  ]
}
```

### POST /ingest/transaction

```bash
curl -X POST http://localhost:8080/ingest/transaction \
  -H "Content-Type: application/json" \
  -d '{"customerId":"CUST-001","transactionDate":"2026-05-10T12:00:00Z","amount":250.00,"currency":"USD","sourceChannel":"web","externalId":"txn-abc"}'
```

Returns `201` on success, `409` if duplicate, `400` if validation fails.

### GET /customers/{id}/transactions

```bash
curl "http://localhost:8080/customers/CUST-001/transactions?page=1&pageSize=20&currency=USD"
```

Query params: `page`, `pageSize` (max 100), `from`, `to`, `currency`, `sourceChannel`.

### GET /stats/summary

```bash
curl http://localhost:8080/stats/summary
```

Returns: total count, volume by currency, count by channel, unique customers, 30-day daily trend.

---

## Architecture

Three-layer solution:

```
MaxInno.BankService.Api            Controllers, middleware, DI wiring
MaxInno.BankService.Application    Business logic, validators, DTOs, interfaces
MaxInno.BankService.Infrastructure EF Core, PostgreSQL, CSV parsing
```

**Dependency direction:** Api → Application ← Infrastructure. Application defines interfaces; Infrastructure implements them. Application has no external project dependencies, making it fully unit-testable without a database.

---

## Trade-offs Considered

**Streaming CSV vs loading into memory** — the batch endpoint streams rows via CsvHelper rather than reading the whole file, keeping memory constant regardless of file size.

**ExternalId + content-based dedup** — callers can supply a stable `external_id` for explicit idempotency. Falling back to `(customerId, transactionDate, amount, currency)` catches accidental double-submits when no key is provided. Both are backed by unique DB indexes.

**Chunked `SaveChanges` vs Npgsql COPY** — rows are inserted in batches of 1000 via EF Core. Simpler to implement; Npgsql binary COPY would be faster at extreme scale.

**Partial success on batch (200)** — the batch endpoint always returns 200 with a summary. Individual row errors don't abort the whole request.

## I Used .NET 10 Because…

The task spec said .NET 8, but I chose .NET 10 deliberately. Here's why, and where it shows up in this project.

**.NET 10 is the current LTS.** .NET 8 was the previous LTS (supported until November 2026). .NET 10 shipped in November 2025 and is now the active long-term support release, meaning it gets security patches until 2027 and beyond. Starting a new project on .NET 8 today would mean planning a migration in under a year.

**Built-in OpenAPI replaces Swashbuckle.** .NET 9 introduced `Microsoft.AspNetCore.OpenApi` — a first-party, zero-configuration OpenAPI document generator baked into the framework. This project uses `AddOpenApi()` and `MapOpenApi()` to serve the spec at `/openapi/v1.json`, with Scalar UI wired to it. In .NET 8 you had to pull in Swashbuckle, wire up `AddSwaggerGen()`, `UseSwagger()`, and `UseSwaggerUI()` separately, and keep package versions aligned manually. As demonstrated during development here, Swashbuckle 8.x is not compatible with `Microsoft.OpenApi` v2.0 that .NET 10 ships — mixing them causes a fatal `ReflectionTypeLoadException` at startup.

**Primary constructors for classes (C# 12).** C# 12 ships with .NET 8, so this one is technically available there too — but it's worth calling out because the entire codebase uses it. Every controller, service, repository, and middleware in this project uses constructor injection via the concise `public class Foo(IDep dep)` syntax rather than a full constructor body with `this.dep = dep` assignments. That's a meaningful reduction in boilerplate across a dozen classes.

**`DateOnly` in stats.** The `DailyTrend` DTO uses `DateOnly` (available since .NET 6) rather than `DateTime` or a string for the date field in the 30-day trend response. It maps cleanly to a calendar date without carrying timezone or time-of-day noise, and serialises as `"2026-05-12"` rather than `"2026-05-12T00:00:00"`.

**Performance.** .NET 10 ships measurable throughput improvements over .NET 8 in the JIT compiler, GC, and the Kestrel HTTP stack. For a transaction ingestion API that processes CSV rows in tight loops and runs multiple DB queries per request, these improvements come for free just by targeting the newer runtime.

---

## AI Usage

**Tool used:** Claude Sonnet (Anthropic)

**What I used it for:**
- Generating the initial boilerplate project structure using my own instructions and architectural preferences as the prompt
- Major refactorings across the codebase (service layer restructuring, repository pattern, middleware, validation wiring)
- Answering my questions throughout development about project design, architecture decisions, deduplication algorithms, EF Core index strategies, CSV streaming approaches, and PostgreSQL-specific behaviour

**What I accepted as-is, modified, or wrote from scratch:**
- Accepted as-is: scaffolded project structure, most DTO/entity definitions, controller boilerplate, CSV parser skeleton
- Modified: deduplication logic (reviewed and adjusted the content-fingerprint index filter), migration generation (the AI initially produced migrations that modified existing files rather than creating new ones — I redirected it to recreate migrations cleanly)
- Wrote from scratch / directed explicitly: architectural boundaries (Application having no infrastructure dependencies), the dual deduplication strategy (ExternalId vs content-based fallback), batch chunking behaviour, the partial-success response contract for batch ingest

**Did the AI get anything wrong?**
- Yes — the initial migrations had a wrong filter on the content-based deduplication index (`ExternalId IS NOT NULL` instead of `IS NULL`), which would have silently allowed duplicate no-external-id transactions through the DB constraint. It was caught during code review of the generated migration against the `AppDbContext` model configuration.
- The AI also patched the bug by directly editing the existing migration files, which is incorrect practice. I caught this by inspecting the git diff and instructed it to revert those edits and recreate the migrations from scratch instead.

---

## What I'd Do Differently With More Time

- JWT authentication
- Integration tests with Testcontainers (real PostgreSQL)
- Cursor-based pagination for large result sets
- Background job queue for batch processing (offload from HTTP request lifetime)
- OpenTelemetry for metrics and traces
