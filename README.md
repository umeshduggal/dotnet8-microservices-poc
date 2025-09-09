# ShopLite (.NET 8 Microservices Sample)

This bundle contains a minimal microservices demo with:
- **Identity API** (JWT issuing, PostgreSQL)
- **Catalog API** (Products CRUD, PostgreSQL, publishes `ProductPriceChanged`)
- **Orders API** (Dapper + SQL Server, consumes the event)
- **Notifications Worker** (background consumer)
- **Gateway** (YARP reverse proxy)
- **Infra** via Docker Compose: RabbitMQ, PostgreSQL, SQL Server, Jaeger, Seq

See **docs/RUN.md** to run locally, **docs/SERVICES.md** for per-service details, and **docs/UI-INTEGRATION.md** to wire a UI.
