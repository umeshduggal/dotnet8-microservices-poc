using Contracts;
using MassTransit;
using Microsoft.Extensions.Hosting;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddMassTransit(x =>
{
    x.AddConsumer<ProductPriceChangedNotifyConsumer>();
    x.UsingRabbitMq((ctx, cfg) => { cfg.Host("localhost", "/", _ => { }); cfg.ConfigureEndpoints(ctx); });
});

await builder.Build().RunAsync();

class ProductPriceChangedNotifyConsumer(ILogger<ProductPriceChangedNotifyConsumer> log) : IConsumer<ProductPriceChanged>
{
    public Task Consume(ConsumeContext<ProductPriceChanged> ctx)
    {
        var e = ctx.Message;
        log.LogInformation("Notify subscribers: product {ProductId} new price {NewPrice}", e.ProductId, e.NewPrice);
        return Task.CompletedTask;
    }
}
