using System.Data;
using System.Data.SqlClient;
using Dapper;
using Contracts;
using MassTransit;

var builder = WebApplication.CreateBuilder(args);

var rabbitHost = builder.Environment.IsDevelopment()
    ? (builder.Configuration["Rabbit:Host"] ?? "localhost")   // dev on host
    : (builder.Configuration["Rabbit:Host"] ?? "rabbitmq");   // in Docker

builder.Services.AddMassTransit(x =>
{
    x.AddConsumer<ProductPriceChangedConsumer>();
    x.UsingRabbitMq((ctx, cfg) =>
    {
        cfg.Host(rabbitHost, "/", h =>
        {
            h.Username(builder.Configuration["Rabbit:User"] ?? "guest");
            h.Password(builder.Configuration["Rabbit:Pass"] ?? "guest");
        });
        cfg.ConfigureEndpoints(ctx);
    });
});

builder.Services.AddSingleton<IDbConnection>(_ =>
    new SqlConnection(builder.Configuration.GetConnectionString("mssql")));

var connString = builder.Configuration.GetConnectionString("mssql")
    ?? "Server=sqlserver,1433;User Id=sa;Password=Strong!Passw0rd;Encrypt=False;TrustServerCertificate=True;Database=orders";
// ---- Ensure SQL is reachable + DB exists (with retries) ----
async Task EnsureSqlAndDbAsync()
{
    // connect to master to create DB if needed
    var csb = new SqlConnectionStringBuilder(connString);
    var targetDb = csb.InitialCatalog;
    csb.InitialCatalog = "master";
    var masterConnStr = csb.ConnectionString;

    const int maxAttempts = 20;
    for (var attempt = 1; attempt <= maxAttempts; attempt++)
    {
        try
        {
            using var master = new SqlConnection(masterConnStr);
            await master.OpenAsync();

            using (var cmd = master.CreateCommand())
            {
                cmd.CommandText = "IF DB_ID(@db) IS NULL EXEC('CREATE DATABASE [' + @db + ']')";
                cmd.Parameters.AddWithValue("@db", targetDb);
                await cmd.ExecuteNonQueryAsync();
            }

            // create tables in target DB if not exist
            using var db = new SqlConnection(connString);
            await db.OpenAsync();
            var ddl = @"
IF NOT EXISTS (SELECT 1 FROM sys.objects WHERE name='Orders' AND type='U')
BEGIN
  CREATE TABLE Orders(
    Id UNIQUEIDENTIFIER PRIMARY KEY,
    ProductId UNIQUEIDENTIFIER NOT NULL,
    Quantity INT NOT NULL,
    UnitPrice DECIMAL(18,2) NOT NULL,
    Total DECIMAL(18,2) NOT NULL,
    CreatedAtUtc DATETIME2 NOT NULL
  );
END
IF NOT EXISTS (SELECT 1 FROM sys.objects WHERE name='ProductPrices' AND type='U')
BEGIN
  CREATE TABLE ProductPrices(
    ProductId UNIQUEIDENTIFIER PRIMARY KEY,
    Price DECIMAL(18,2) NOT NULL
  );
END";
            await db.ExecuteAsync(ddl);
            return; // success
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[orders.api] SQL not ready (attempt {attempt}/{maxAttempts}): {ex.Message}");
            await Task.Delay(TimeSpan.FromSeconds(Math.Min(3 * attempt, 20)));
        }
    }
    throw new Exception("SQL Server not reachable after retries");
}

// run it synchronously during startup
await EnsureSqlAndDbAsync();
//

builder.Services.AddEndpointsApiExplorer(); builder.Services.AddSwaggerGen();
var app = builder.Build(); app.UseSwagger(); app.UseSwaggerUI();

app.MapPost("/orders", async (CreateOrderRequest req, IDbConnection db) =>
{
    var unitPrice = await db.ExecuteScalarAsync<decimal?>(
        "SELECT Price FROM ProductPrices WHERE ProductId=@pid", new { pid = req.ProductId }
    ) ?? 0m;

    var createTablesSql = @"
IF NOT EXISTS (SELECT 1 FROM sys.objects WHERE name='Orders')
BEGIN
  CREATE TABLE Orders(
    Id UNIQUEIDENTIFIER PRIMARY KEY,
    ProductId UNIQUEIDENTIFIER NOT NULL,
    Quantity INT NOT NULL,
    UnitPrice DECIMAL(18,2) NOT NULL,
    Total DECIMAL(18,2) NOT NULL,
    CreatedAtUtc DATETIME2 NOT NULL
  );
END
IF NOT EXISTS (SELECT 1 FROM sys.objects WHERE name='ProductPrices')
BEGIN
  CREATE TABLE ProductPrices(
    ProductId UNIQUEIDENTIFIER PRIMARY KEY,
    Price DECIMAL(18,2) NOT NULL
  );
END";

    await db.ExecuteAsync(createTablesSql);

    var id = Guid.NewGuid();
    await db.ExecuteAsync(
        "INSERT INTO Orders(Id,ProductId,Quantity,UnitPrice,Total,CreatedAtUtc) VALUES(@Id,@ProductId,@Quantity,@UnitPrice,@Total, SYSUTCDATETIME())",
        new { Id = id, req.ProductId, req.Quantity, UnitPrice = unitPrice, Total = unitPrice * req.Quantity });

    return Results.Created($"/orders/{id}", new { id });
});

app.Run();

class ProductPriceChangedConsumer(ILogger<ProductPriceChangedConsumer> log, IDbConnection db) : IConsumer<ProductPriceChanged>
{
    public async Task Consume(ConsumeContext<ProductPriceChanged> ctx)
    {
        var e = ctx.Message;
        log.LogInformation("Price changed {ProductId} {Old}->{New}", e.ProductId, e.OldPrice, e.NewPrice);

        var ensureTableSql = @"
IF NOT EXISTS (SELECT 1 FROM sys.objects WHERE name='ProductPrices')
  CREATE TABLE ProductPrices(ProductId UNIQUEIDENTIFIER PRIMARY KEY, Price DECIMAL(18,2) NOT NULL);";
        await db.ExecuteAsync(ensureTableSql);

        var mergeSql = @"
MERGE ProductPrices AS tgt
USING (SELECT @ProductId AS ProductId, @NewPrice AS Price) AS src
ON tgt.ProductId = src.ProductId
WHEN MATCHED THEN UPDATE SET Price = src.Price
WHEN NOT MATCHED THEN INSERT(ProductId, Price) VALUES(src.ProductId, src.Price);";

        await db.ExecuteAsync(mergeSql, new { e.ProductId, e.NewPrice });
    }
}
