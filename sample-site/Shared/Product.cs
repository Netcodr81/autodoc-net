namespace SampleSite.Shared;

/// <summary>A product available from the sample catalog.</summary>
public sealed record Product(int Id, string Name, string Description, decimal Price);
