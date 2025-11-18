using AppService.Repositories;
using AppService.Shared;
using StorageService.Protos;
using System.Security.Claims;

namespace AppService.Services;

public interface IProductService
{
    Task<ApiResponse<ProductResponse>> CreateProductAsync(
        CreateProductRequest request,
        string userId,
        string username,
        string correlationId);
        
    Task<ApiResponse<ProductResponse>> GetProductAsync(
        string productId,
        string correlationId);
        
    Task<ApiResponse<ProductListResponse>> GetProductsAsync(
        int page,
        int pageSize,
        string correlationId);
}

public class ProductService : IProductService
{
    private readonly IStorageServiceClient _storageClient;
    private readonly IProductRepository _productRepository;
    private readonly IConfiguration _configuration;
    private readonly ILogger<ProductService> _logger;

    public ProductService(
        IStorageServiceClient storageClient,
        IProductRepository productRepository,
        IConfiguration configuration,
        ILogger<ProductService> logger)
    {
        _storageClient = storageClient;
        _productRepository = productRepository;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<ApiResponse<ProductResponse>> CreateProductAsync(
        CreateProductRequest request,
        string userId,
        string username,
        string correlationId)
    {
        _logger.LogInformation(
            "[{CorrelationId}] Processing create product request by {Username}. Product: {ProductName}",
            correlationId,
            username,
            request.Name
        );

        // Validate request
        var validationError = ValidateCreateProductRequest(request);
        if (validationError != null)
        {
            _logger.LogWarning(
                "[{CorrelationId}] Product creation validation failed for {Username}: {Error}",
                correlationId,
                username,
                validationError
            );
            return ApiResponse<ProductResponse>.Error(validationError);
        }

        try
        {
            // Validate image exists
            var imageValidation = await _storageClient.ValidateImageAsync(new ValidateImageRequest
            {
                ImageId = request.ImageId! ?? "",
                UserId = userId,
                CorrelationId =correlationId
            }
           );

            if (!imageValidation.IsValid)
            {
                _logger.LogWarning(
                    "[{CorrelationId}] Invalid image ID {ImageId} for product creation by {Username}. Reason: {Reason}",
                    correlationId,
                    request.ImageId,
                    username,
                    imageValidation.Message
                );
                return ApiResponse<ProductResponse>.Error($"Invalid image: {imageValidation.Message}");
            }

            // Create product
            var product = new Product
            {
                ProductId = GenerateProductId(),
                Name = request.Name!,
                Description = request.Description ?? string.Empty,
                Price = request.Price,
                ImageId = request.ImageId!,
                SellerId = userId,
                CreatedAt = DateTime.UtcNow
            };

            await _productRepository.AddProductAsync(product);

            _logger.LogInformation(
                "[{CorrelationId}] Product {ProductId} created successfully by {Username}. Name: {Name}, Price: {Price}",
                correlationId,
                product.ProductId,
                username,
                product.Name,
                product.Price
            );

            var response = MapToProductResponse(product);
            return ApiResponse<ProductResponse>.Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "[{CorrelationId}] Error creating product for {Username}. Product name: {ProductName}",
                correlationId,
                username,
                request.Name
            );
            return ApiResponse<ProductResponse>.Error("Failed to create product");
        }
    }

    public async Task<ApiResponse<ProductResponse>> GetProductAsync(
        string productId,
        string correlationId)
    {
        _logger.LogInformation(
            "[{CorrelationId}] Retrieving product {ProductId}",
            correlationId,
            productId
        );

        try
        {
            var product = await _productRepository.GetProductAsync(productId);
            
            if (product == null)
            {
                _logger.LogWarning(
                    "[{CorrelationId}] Product not found: {ProductId}",
                    correlationId,
                    productId
                );
                return ApiResponse<ProductResponse>.Error("Product not found");
            }

            _logger.LogDebug(
                "[{CorrelationId}] Product retrieved successfully: {ProductId}",
                correlationId,
                productId
            );

            var response = MapToProductResponse(product);
            return ApiResponse<ProductResponse>.Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "[{CorrelationId}] Error retrieving product {ProductId}",
                correlationId,
                productId
            );
            return ApiResponse<ProductResponse>.Error("Failed to retrieve product");
        }
    }

    public async Task<ApiResponse<ProductListResponse>> GetProductsAsync(
        int page,
        int pageSize,
        string correlationId)
    {
        _logger.LogInformation(
            "[{CorrelationId}] Retrieving products list. Page: {Page}, PageSize: {PageSize}",
            correlationId,
            page,
            pageSize
        );

        // Validate pagination
        if (page < 1)
        {
            _logger.LogWarning(
                "[{CorrelationId}] Invalid page number: {Page}",
                correlationId,
                page
            );
            return ApiResponse<ProductListResponse>.Error("Page number must be greater than 0");
        }

        if (pageSize < 1 || pageSize > 100)
        {
            _logger.LogWarning(
                "[{CorrelationId}] Invalid page size: {PageSize}",
                correlationId,
                pageSize
            );
            return ApiResponse<ProductListResponse>.Error("Page size must be between 1 and 100");
        }

        try
        {
            var products = await _productRepository.GetProductsAsync(page, pageSize);

            _logger.LogInformation(
                "[{CorrelationId}] Retrieved {Count} products for page {Page}",
                correlationId,
                products.Count(),
                page
            );

            var productResponses = products.Select(MapToProductResponse).ToList();

            var response = new ProductListResponse
            {
                Page = page,
                PageSize = pageSize,
                Products = productResponses
            };

            return ApiResponse<ProductListResponse>.Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "[{CorrelationId}] Error retrieving products list. Page: {Page}, PageSize: {PageSize}",
                correlationId,
                page,
                pageSize
            );
            return ApiResponse<ProductListResponse>.Error("Failed to retrieve products");
        }
    }

    private string? ValidateCreateProductRequest(CreateProductRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
        {
            return "Product name is required";
        }

        if (request.Name.Length > 200)
        {
            return "Product name must not exceed 200 characters";
        }

        if (request.Price <= 0)
        {
            return "Product price must be greater than zero";
        }

        if (request.Price > 1_000_000)
        {
            return "Product price must not exceed 1,000,000";
        }

        if (string.IsNullOrWhiteSpace(request.ImageId))
        {
            return "Image ID is required";
        }

        if (request.Description?.Length > 2000)
        {
            return "Product description must not exceed 2000 characters";
        }

        return null;
    }

    private ProductResponse MapToProductResponse(Product product)
    {
        var storageBaseUrl = _configuration["StorageService:BaseUrl"] ?? "http://localhost:8001";
        
        return new ProductResponse
        {
            ProductId = product.ProductId,
            Name = product.Name,
            Description = product.Description,
            Price = product.Price,
            ImageId = product.ImageId,
            ImageUrl = $"{storageBaseUrl}/images/{product.ImageId}",
            SellerId = product.SellerId,
            CreatedAt = product.CreatedAt
        };
    }

    private static string GenerateProductId()
    {
        return $"prod_{Guid.NewGuid():N}";
    }
}

// Request/Response models
public class CreateProductRequest
{
    public string? Name { get; set; }
    public string? Description { get; set; }
    public decimal Price { get; set; }
    public string? ImageId { get; set; }
}

public class ProductResponse
{
    public string ProductId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public string ImageId { get; set; } = string.Empty;
    public string ImageUrl { get; set; } = string.Empty;
    public string SellerId { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public class ProductListResponse
{
    public int Page { get; set; }
    public int PageSize { get; set; }
    public List<ProductResponse> Products { get; set; } = new();
}