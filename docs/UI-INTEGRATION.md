# UI Integration (Angular) — included sample

The Angular app in `ui/shoplite-ui` is wired to the backend via a **dev proxy** that maps:
- `/identity` → http://localhost:5003
- `/catalog`  → http://localhost:5001
- `/orders`   → http://localhost:5002

Start it with:
```bash
cd ui/shoplite-ui
npm install
npm start
# open http://localhost:4200
```

If you remove the proxy and call the services by absolute URLs, enable CORS in each API:
```csharp
builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
    p.AllowAnyHeader().AllowAnyMethod().WithOrigins("http://localhost:4200")));
app.UseCors();
```

The sample includes:
- `Login` page (stores JWT in localStorage; add `[Authorize]` to your APIs to enforce).
- `Catalog` page (list, create product, update price, place order).

For production behind the gateway, point the UI to the gateway base URL and expose routes like `/api/catalog`, `/api/orders`, `/api/identity` from YARP.
