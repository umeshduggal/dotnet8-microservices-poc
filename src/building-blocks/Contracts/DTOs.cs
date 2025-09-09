namespace Contracts;
public record ProductDto(Guid Id, string Name, decimal Price);
public record CreateOrderRequest(Guid ProductId, int Quantity);
public record OrderDto(Guid Id, Guid ProductId, int Quantity, decimal UnitPrice, decimal Total, DateTime CreatedAtUtc);
