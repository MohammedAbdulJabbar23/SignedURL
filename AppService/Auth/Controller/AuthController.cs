using Microsoft.AspNetCore.Mvc;
using AppService.DTOs;
using AppService.Services;
using AppService.Shared;

namespace AppService.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly ILogger<AuthController> _logger;

    public AuthController(IAuthService authService, ILogger<AuthController> logger)
    {
        _authService = authService;
        _logger = logger;
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken ct)
    {
        var correlationId = HttpContext.TraceIdentifier;

        _logger.LogInformation("[{CorrelationId}] Login attempt for user {Username}", correlationId, request.Username);

        if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Password))
        {
            return BadRequest(ApiResponse<string>.Error("Username and password are required"));
        }

        var result = await _authService.LoginAsync(request.Username, request.Password, ct);

        if (!result.Success)
        {
            _logger.LogWarning("[{CorrelationId}] Failed login for user {Username}", correlationId, request.Username);
            return Unauthorized(result);
        }

        _logger.LogInformation("[{CorrelationId}] User {Username} logged in successfully", correlationId, request.Username);
        return Ok(result);
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request, CancellationToken ct)
    {
        var correlationId = HttpContext.TraceIdentifier;

        _logger.LogInformation("[{CorrelationId}] Registration attempt for username {Username}", correlationId, request.Username);

        if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Password))
        {
            return BadRequest(ApiResponse<string>.Error("Username and password are required"));
        }

        var result = await _authService.RegisterAsync(request, ct);

        if (!result.Success)
        {
            _logger.LogWarning("[{CorrelationId}] Failed registration for username {Username}", correlationId, request.Username);
            return BadRequest(result);
        }

        _logger.LogInformation("[{CorrelationId}] User {Username} registered successfully", correlationId, request.Username);
        return Ok(result);
    }
}
