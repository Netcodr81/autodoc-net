using SampleSite.Shared;

namespace SampleSite.Services;

/// <summary>Tracks selected products for the current circuit.</summary>
public sealed class CartState
{
    private readonly List<Product> products = [];

    /// <summary>Gets the current number of selected products.</summary>
    public int Count => products.Count;

    /// <summary>Adds a product to the cart.</summary>
    /// <param name="product">Product to add; repeated selections are retained.</param>
    public void Add(Product product) => products.Add(product);
}
