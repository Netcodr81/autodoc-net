using SampleSite.Shared;

namespace SampleSite.Services;

/// <summary>Provides the in-memory trail catalog.</summary>
/// <param name="seed">Shared, deterministic source of sample products.</param>
public sealed class ProductCatalog(CatalogSeed seed) : IProductCatalog
{
    /// <summary>Returns all products in deterministic order.</summary>
    /// <returns>The seeded products.</returns>
    public IReadOnlyList<Product> GetAll() => seed.Products;

    /// <summary>Finds a product by its identifier.</summary>
    /// <param name="id">Identifier to find.</param>
    /// <returns>The matching product, or <see langword="null"/> when it is absent.</returns>
    public Product? Find(int id) => seed.Products.FirstOrDefault(product => product.Id == id);
}
