namespace Contracts;
public record ProductPriceChanged(Guid ProductId, decimal OldPrice, decimal NewPrice, DateTime OccurredAtUtc);
