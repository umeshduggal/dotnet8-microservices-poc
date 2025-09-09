using Contracts;
using MassTransit;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<CatalogDb>(o =>
    o.UseNpgsql(builder.Configuration.GetConnectionString("pg")));

// builder.Services.AddMassTransit(x =>
// {
//     x.UsingRabbitMq((ctx, cfg) => cfg.Host("localhost", "/", _ => { }));
// });
var rabbitHost = builder.Environment.IsDevelopment()
    ? (builder.Configuration["Rabbit:Host"] ?? "localhost")   // dev on host
    : (builder.Configuration["Rabbit:Host"] ?? "rabbitmq");   // in Docker

builder.Services.AddMassTransit(x =>
{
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

builder.Services.AddEndpointsApiExplorer(); builder.Services.AddSwaggerGen();

var app = builder.Build();

// 👇 Auto-create DB + apply migrations
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<CatalogDb>();
    db.Database.EnsureCreated();
}

app.UseSwagger(); app.UseSwaggerUI();

app.MapGet("/products", async (CatalogDb db) =>
    await db.Products.Select(p => new ProductDto(p.Id, p.Name, p.Price)).ToListAsync());

app.MapPost("/products", async (CatalogDb db, ProductDto input) =>
{
    var entity = new Product { Id = input.Id == Guid.Empty ? Guid.NewGuid() : input.Id, Name = input.Name, Price = input.Price };
    db.Products.Add(entity);
    await db.SaveChangesAsync();
    return Results.Created($"/products/{entity.Id}", new ProductDto(entity.Id, entity.Name, entity.Price));
});

app.MapPut("/products/{id:guid}/price", async (Guid id, decimal newPrice, CatalogDb db, IPublishEndpoint bus) =>
{
    var p = await db.Products.FindAsync(id);
    if (p is null) return Results.NotFound();
    var old = p.Price;
    p.Price = newPrice;
    await db.SaveChangesAsync();

    await bus.Publish(new ProductPriceChanged(id, old, newPrice, DateTime.UtcNow));
    return Results.NoContent();
});

app.Run();

class CatalogDb(DbContextOptions<CatalogDb> o) : DbContext(o)
{
    public DbSet<Product> Products => Set<Product>();
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Product>().HasKey(p => p.Id);
        b.Entity<Product>().Property(p => p.Name).IsRequired().HasMaxLength(200);
    }
}
class Product { public Guid Id { get; set; } public string Name { get; set; } = ""; public decimal Price { get; set; } }
