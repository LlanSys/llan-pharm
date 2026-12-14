namespace LP.Domain.Features.Operations.Contracts;

/// <summary>An approved catalog product as other contexts see it. IsActive is false once the product is retired.</summary>
public sealed record ProductReference(Guid Id, string Sku, string Name, string Category, bool IsActive);
