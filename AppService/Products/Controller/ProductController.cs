using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using AppService.Services;
using System.Security.Claims;

namespace AppService.Controllers;

[ApiController]
[Route("api/products")]
[Authorize]
public class ProductsController : ControllerBase
{
    private readonly IProductService _productService;
    private readonly ILogger<ProductsController> _logger;

    public ProductsController(
        IProductService productService,
        ILogger<ProductsController> logger)
    {
        _productService = productService;
        _logger = logger;
    }

    [HttpPost]
    public async Task<IActionResult> CreateProduct([FromBody] CreateProductRequest request)
    {
        var correlationId = HttpContext.TraceIdentifier;
        var userId = GetUserId();
        var username = GetUsername();

        var result = await _productService.CreateProductAsync(
            request,
            userId,
            username,
            correlationId
        );

        if (result.Success)
        {
            return CreatedAtAction(
                nameof(GetProduct),
                new { id = result.Data!.ProductId },
                result
            );
        }

        return BadRequest(result);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetProduct(string id)
    {
        var correlationId = HttpContext.TraceIdentifier;

        var result = await _productService.GetProductAsync(id, correlationId);

        if (result.Success)
        {
            return Ok(result);
        }

        return result.Message?.Contains("not found", StringComparison.OrdinalIgnoreCase) == true
            ? NotFound(result)
            : StatusCode(500, result);
    }

    [HttpGet]
    public async Task<IActionResult> GetProducts([FromQuery] int page = 1, [FromQuery] int pageSize = 10)
    {
        var correlationId = HttpContext.TraceIdentifier;

        var result = await _productService.GetProductsAsync(page, pageSize, correlationId);

        if (result.Success)
        {
            return Ok(result);
        }

        return BadRequest(result);
    }

    private string GetUserId()
    {
        return User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "unknown";
    }

    private string GetUsername()
    {
        return User.Identity?.Name ?? "unknown";
    }
}