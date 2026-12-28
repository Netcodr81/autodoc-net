namespace SampleSite.Shared;

/// <summary>Provides read-only access to catalog products.</summary>
public interface IProductCatalog
{
    /// <summary>Returns every available product.</summary>
    /// <returns>The available products in catalog order.</returns>
    IReadOnlyList<Product> GetAll();

    /// <summary>Returns the product with the requested identifier, if it exists.</summary>
    /// <param name="id">Identifier to find.</param>
    /// <returns>The matching product, or <see langword="null"/> when it is absent.</returns>
    Product? Find(int id);
}
