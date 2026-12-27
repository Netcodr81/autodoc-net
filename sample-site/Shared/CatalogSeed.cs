namespace SampleSite.Shared;

/// <summary>Provides deterministic data without an external dependency.</summary>
public sealed class CatalogSeed
{
    /// <summary>Gets a small set of products for demonstrations.</summary>
    public IReadOnlyList<Product> Products { get; } =
    [
        new(1, "Trail bottle", "Insulated stainless steel bottle.", 24.00m),
        new(2, "Daypack", "A lightweight pack for short hikes.", 59.00m),
        new(3, "Trail socks", "Cushioned socks for everyday adventures.", 16.00m)
    ];
}
