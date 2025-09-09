# Services Overview

## Identity API
- **Purpose:** issue JWTs for API clients.
- **Storage:** PostgreSQL (`identity` DB)
- **Key endpoints:**
  - `POST /auth/register?user=alice&pass=Pass#1234`
  - `POST /auth/login?user=alice&pass=Pass#1234` → `{ token }`

## Catalog API
- **Purpose:** CRUD products and publish price-change events.
- **Storage:** PostgreSQL (`catalog` DB)
- **Key endpoints:**
  - `GET /products`
  - `POST /products` body `{ id?, name, price }`
  - `PUT /products/{id}/price?newPrice=123.45` (publishes `ProductPriceChanged`)

## Orders API
- **Purpose:** create orders, maintaining local product prices (eventually consistent).
- **Storage:** SQL Server (`orders` DB)
- **Consumes:** `ProductPriceChanged` (RabbitMQ → MassTransit consumer)
- **Key endpoints:**
  - `POST /orders` body `{ productId, quantity }` → `{ id }`

## Notifications Worker
- **Purpose:** react to `ProductPriceChanged` and fan out notifications (log for demo).
- **Type:** Worker (`IHostedService`); no HTTP endpoints.

## Gateway
- **Purpose:** reverse proxy; front-door that can enforce auth/limits.
- **Routes (dev demo):** host-based:
  - `catalog.local` → http://localhost:5001
  - `orders.local`  → http://localhost:5002
  - `auth.local`    → http://localhost:5003
> For local testing without DNS, hit services directly by port, or add hosts file entries for those names.
