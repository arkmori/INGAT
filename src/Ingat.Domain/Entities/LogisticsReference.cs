namespace Ingat.Domain.Entities;

public sealed record Warehouse(string Code, string Name, string Use);

public sealed record CatalogItem(
    string Sku, string Name, string Category, string Unit,
    long UnitValueCentavos, decimal UnitWeightKg, int ReorderLevel, IReadOnlyList<string> Handling);

/// <summary>A supplier, shipper or customer. The contact fields are fictional and sensitive: they are masked in the UI.</summary>
public sealed record Partner(
    string Name, string Role, string Place, string Country, bool IsInbound, bool IsVerified,
    string EmailDomain, string ContactPerson, string ContactNumber, string ContactEmail);
