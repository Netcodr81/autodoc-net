using SampleSite.Shared;

namespace SampleSite.Services;

/// <summary>Provides the in-memory trail catalog.</summary>
public sealed class ProductCatalog(CatalogSeed seed) : IProductCatalog
{
    /// <summary>Returns all products in deterministic order.</summary>
    public IReadOnlyList<Product> GetAll() => seed.Products;

    /// <summary>Finds a product by its identifier.</summary>
    public Product? Find(int id) => seed.Products.FirstOrDefault(product => product.Id == id);
}
