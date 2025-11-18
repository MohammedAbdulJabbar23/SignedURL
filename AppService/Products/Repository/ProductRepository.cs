using System.Collections.Concurrent;

namespace AppService.Repositories;

public interface IProductRepository
{
    Task<Product?> GetProductAsync(string productId);
    Task<IEnumerable<Product>> GetProductsAsync(int page, int pageSize);
    Task AddProductAsync(Product product);
    Task<Product?> UpdateProductAsync(Product product);
    Task<bool> DeleteProductAsync(string productId);
    Task<IEnumerable<Product>> GetProductsBySellerAsync(string sellerId);
}

public class InMemoryProductRepository : IProductRepository
{
    private readonly ConcurrentDictionary<string, Product> _products = new();
    private readonly ILogger<InMemoryProductRepository> _logger;

    public InMemoryProductRepository(ILogger<InMemoryProductRepository> logger)
    {
        _logger = logger;
        _logger.LogInformation("InMemoryProductRepository initialized");
    }

    public Task<Product?> GetProductAsync(string productId)
    {
        _logger.LogDebug("Retrieving product {ProductId}", productId);
        
        _products.TryGetValue(productId, out var product);
        
        if (product != null)
        {
            _logger.LogDebug("Product found: {ProductId}", productId);
        }
        else
        {
            _logger.LogDebug("Product not found: {ProductId}", productId);
        }
        
        return Task.FromResult(product);
    }

    public Task<IEnumerable<Product>> GetProductsAsync(int page, int pageSize)
    {
        _logger.LogDebug(
            "Retrieving products list. Page: {Page}, PageSize: {PageSize}, Total products: {Total}",
            page,
            pageSize,
            _products.Count
        );

        var products = _products.Values
            .OrderByDescending(p => p.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        _logger.LogDebug("Retrieved {Count} products for page {Page}", products.Count, page);

        return Task.FromResult<IEnumerable<Product>>(products);
    }

    public Task AddProductAsync(Product product)
    {
        if (product == null)
        {
            throw new ArgumentNullException(nameof(product));
        }

        if (string.IsNullOrWhiteSpace(product.ProductId))
        {
            throw new ArgumentException("Product ID is required", nameof(product));
        }

        if (_products.TryAdd(product.ProductId, product))
        {
            _logger.LogInformation(
                "Product added successfully. ProductId: {ProductId}, Name: {Name}, Price: {Price}, SellerId: {SellerId}",
                product.ProductId,
                product.Name,
                product.Price,
                product.SellerId
            );
        }
        else
        {
            _logger.LogWarning(
                "Failed to add product - Product ID already exists: {ProductId}",
                product.ProductId
            );
            throw new InvalidOperationException($"Product with ID {product.ProductId} already exists");
        }

        return Task.CompletedTask;
    }

    public Task<Product?> UpdateProductAsync(Product product)
    {
        if (product == null)
        {
            throw new ArgumentNullException(nameof(product));
        }

        if (string.IsNullOrWhiteSpace(product.ProductId))
        {
            throw new ArgumentException("Product ID is required", nameof(product));
        }

        if (_products.TryGetValue(product.ProductId, out var existingProduct))
        {
            if (_products.TryUpdate(product.ProductId, product, existingProduct))
            {
                _logger.LogInformation(
                    "Product updated successfully. ProductId: {ProductId}, Name: {Name}, Price: {Price}",
                    product.ProductId,
                    product.Name,
                    product.Price
                );
                return Task.FromResult<Product?>(product);
            }
            else
            {
                _logger.LogWarning(
                    "Failed to update product due to concurrency conflict: {ProductId}",
                    product.ProductId
                );
                return Task.FromResult<Product?>(null);
            }
        }

        _logger.LogWarning("Cannot update - Product not found: {ProductId}", product.ProductId);
        return Task.FromResult<Product?>(null);
    }

    public Task<bool> DeleteProductAsync(string productId)
    {
        if (string.IsNullOrWhiteSpace(productId))
        {
            throw new ArgumentException("Product ID is required", nameof(productId));
        }

        var removed = _products.TryRemove(productId, out var deletedProduct);

        if (removed && deletedProduct != null)
        {
            _logger.LogInformation(
                "Product deleted successfully. ProductId: {ProductId}, Name: {Name}",
                productId,
                deletedProduct.Name
            );
        }
        else
        {
            _logger.LogWarning("Cannot delete - Product not found: {ProductId}", productId);
        }

        return Task.FromResult(removed);
    }

    public Task<IEnumerable<Product>> GetProductsBySellerAsync(string sellerId)
    {
        if (string.IsNullOrWhiteSpace(sellerId))
        {
            throw new ArgumentException("Seller ID is required", nameof(sellerId));
        }

        _logger.LogDebug("Retrieving products for seller: {SellerId}", sellerId);

        var products = _products.Values
            .Where(p => p.SellerId == sellerId)
            .OrderByDescending(p => p.CreatedAt)
            .ToList();

        _logger.LogDebug(
            "Found {Count} products for seller {SellerId}",
            products.Count,
            sellerId
        );

        return Task.FromResult<IEnumerable<Product>>(products);
    }

    public int GetTotalCount()
    {
        return _products.Count;
    }

    public void Clear()
    {
        _products.Clear();
        _logger.LogInformation("All products cleared from repository");
    }
}