# DomainDrivenOrderSystem — Chapter 05 Sample

Runnable companion to **Chapter 05 — Domain-Driven Design with AI Assistance**.

This sample demonstrates a small but explicit DDD tactical model for an order workflow:
- a protected `Order` aggregate with invariant-enforcing state transitions;
- value objects (`OrderId`, `Money`);
- domain events recorded by the aggregate and published after successful application handling;
- repository ports in `Application` with in-memory adapters in `Infrastructure`;
- a currency-aware order total specification and an active-customer rule;
- a minimal API plus a Blazor Server verification UI for end-to-end manual checks.

## Prerequisites
- .NET 10 SDK (`net10.0`)
- No database, broker, or Docker container is required (in-memory adapters only)

## Build and test
```powershell
dotnet restore DomainDrivenOrderSystem.slnx
dotnet build DomainDrivenOrderSystem.slnx -c Release
dotnet test DomainDrivenOrderSystem.slnx -c Release
```

## Run (API + verification UI)
```powershell
dotnet run --project src/DomainDrivenOrderSystem.Web/DomainDrivenOrderSystem.Web.csproj -c Release --urls http://127.0.0.1:5095
```
Open `http://127.0.0.1:5095` for the verification UI (create customer -> create order -> add item -> place/ship/complete). The same host exposes the API:
- `GET /health`
- `GET /api/customers` / `POST /api/customers` / `POST /api/customers/{id}/deactivate|activate`
- `GET /api/orders/{id}` / `GET /api/customers/{customerId}/orders`
- `POST /api/orders` / `POST /api/orders/{id}/items` / `place` / `ship` / `complete` / `cancel`

Example (PowerShell):
```powershell
$c = Invoke-RestMethod -Method Post http://127.0.0.1:5095/api/customers -ContentType application/json -Body '{"name":"Ada Lovelace","email":"ada@example.com"}'
$o = Invoke-RestMethod -Method Post http://127.0.0.1:5095/api/orders -ContentType application/json -Body (@{customerId=$c.id} | ConvertTo-Json)
Invoke-RestMethod -Method Post "http://127.0.0.1:5095/api/orders/$($o.orderId)/items" -ContentType application/json -Body '{"productId":"SKU-1","productName":"Keyboard","quantity":2,"unitPrice":120,"currency":"USD"}'
Invoke-RestMethod -Method Post "http://127.0.0.1:5095/api/orders/$($o.orderId)/place"
```

## What it demonstrates
- Bounded, explicit domain model (aggregate + value objects + domain events).
- Application-layer orchestration behind ports (repositories/event publisher).
- Domain rules enforced in the model, not in controllers.
- Testable behavior with `MSTest` + `Jeninnet.Assertions`.

## Intentional limitations
- In-memory persistence and in-memory event publication (no outbox, no concurrency control).
- Single bounded context, no authentication, no production observability.
- UI is a verification surface, not a product front-end.

