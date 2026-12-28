namespace SampleSite.Shared;

/// <summary>A product available from the sample catalog.</summary>
/// <param name="Id">Stable product identifier.</param>
/// <param name="Name">Display name.</param>
/// <param name="Description">Short product description.</param>
/// <param name="Price">Price in the sample catalog's currency.</param>
public sealed record Product(int Id, string Name, string Description, decimal Price);
