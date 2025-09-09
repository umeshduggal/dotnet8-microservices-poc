# Run ShopLite locally

## Prereqs
- .NET 8 SDK
- Docker Desktop
- (optional) VS Code + C# Dev Kit

## 1) Bring up infra
```bash
docker compose up -d
# RabbitMQ mgmt: http://localhost:15672 (guest/guest)
# Postgres: localhost:5432  (user: postgres / pass: pgpw)
# SQL Server: localhost:14333 (sa / Strong!Passw0rd)
# Jaeger UI: http://localhost:16686
# Seq UI:    http://localhost:8081
```
> First run may take a minute for SQL Server to be ready.

## 2) Start services (separate terminals)
```bash
dotnet restore
dotnet run --project src/services/identity.api
dotnet run --project src/services/catalog.api --urls http://localhost:5001
dotnet run --project src/services/orders.api  --urls http://localhost:5002
dotnet run --project src/services/notifications.worker
dotnet run --project src/gateway --urls http://localhost:5100
```

Swagger UIs:
- Identity:  http://localhost:5003/swagger (default Kestrel port)
- Catalog:   http://localhost:5001/swagger
- Orders:    http://localhost:5002/swagger

## 3) Test end-to-end
```bash
# Create a product
curl -X POST http://localhost:5001/products   -H "Content-Type: application/json"   -d '{"name":"Keyboard","price":1999.99}'

# Get ID (from response), then change price (publishes event)
PRODUCT_ID=<paste-id>
curl -X PUT "http://localhost:5001/products/$PRODUCT_ID/price?newPrice=1499.50"

# Create an order (uses latest price consumed by Orders service)
curl -X POST http://localhost:5002/orders   -H "Content-Type: application/json"   -d "{"productId":"$PRODUCT_ID","quantity":2}"
```

## 4) Observe
- RabbitMQ queues (http://localhost:15672)
- Seq logs (http://localhost:8081)
- Jaeger traces (http://localhost:16686)

## Troubleshooting
- If SQL Server isn't ready, Orders API may error; retry after a minute.
- On Windows, allocate 4–6 GB RAM to Docker.

---
# Run the Angular UI

## 1) Install Node deps
```bash
cd ui/shoplite-ui
npm install
```

## 2) Start the dev server (with proxy to APIs)
```bash
npm start
# UI: http://localhost:4200
# Proxy: /identity -> :5003, /catalog -> :5001, /orders -> :5002
```

> With the proxy, you **don’t** need to enable CORS on the APIs for dev.

## 3) Try the flow in the browser
1. Open http://localhost:4200
2. (Optional) Click **Login** and use `alice` / `Pass#1234` (first register via Swagger: Identity `/auth/register`).
3. Create a product in **Catalog**, update its price, place an order.

If you prefer calling APIs directly by port from the UI (no proxy), enable CORS in each API (see `docs/UI-INTEGRATION.md`).

---
# Run everything in Docker (optional)

> This uses service Dockerfiles and `docker-compose.override.yml`.

```bash
docker compose -f docker-compose.yml -f docker-compose.override.yml up --build
# Gateway:   http://localhost:5100 (JWT enforced for /api/catalog and /api/orders)
# Identity:  http://localhost:5003/swagger
# Catalog:   http://localhost:5001/swagger
# Orders:    http://localhost:5002/swagger
```

**JWT at the gateway**
- Login via Identity (direct or via gateway):
  - Direct:  `POST http://localhost:5003/auth/login?user=alice&pass=Pass#1234`
  - Gateway: `POST http://localhost:5100/api/identity/auth/login?user=alice&pass=Pass#1234`
- Use the returned token in the UI or in any request to `/api/catalog/*` or `/api/orders/*` via the gateway.

**Angular UI via gateway**
```bash
cd ui/shoplite-ui
npm install
npm start  # http://localhost:4200
# UI calls /api/* which the dev proxy forwards to the gateway :5100
```

If calling services directly (no gateway), adjust the UI proxy and/or enable CORS on the APIs.
**Stop all docket container and restart the all and rebuild**
docker compose down -v
docker compose -f docker-compose.yml -f docker-compose.override.yml up --build

**to rebuild any service quickly**
docker compose build orders.api
docker compose up -d orders.api

docker compose logs -f orders.api


