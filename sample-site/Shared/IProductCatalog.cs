namespace SampleSite.Shared;

/// <summary>Provides read-only access to catalog products.</summary>
public interface IProductCatalog
{
    /// <summary>Returns every available product.</summary>
    IReadOnlyList<Product> GetAll();

    /// <summary>Returns the product with the requested identifier, if it exists.</summary>
    Product? Find(int id);
}
