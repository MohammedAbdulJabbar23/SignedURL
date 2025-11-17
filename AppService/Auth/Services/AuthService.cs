using AppService.Auth;
using AppService.DTOs;
using AppService.Services;
using AppService.Shared;
using Microsoft.Extensions.Logging;


public interface IAuthService
{
    Task<ApiResponse<LoginResponse>> LoginAsync(string username, string password, CancellationToken ct);
    Task<ApiResponse<RegisterResponse>> RegisterAsync(RegisterRequest request, CancellationToken ct);
}

public class AuthService : IAuthService
{
    private readonly IUserRepository _repo;
    private readonly IPasswordHasher _hasher;
    private readonly ITokenService _tokenService;
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        IUserRepository repo,
        IPasswordHasher hasher,
        ITokenService tokenService,
        ILogger<AuthService> logger)
    {
        _repo = repo;
        _hasher = hasher;
        _tokenService = tokenService;
        _logger = logger;
    }

    public async Task<ApiResponse<LoginResponse>> LoginAsync(string username, string password, CancellationToken ct)
    {
        var user = await _repo.GetByUsernameAsync(username, ct);

        if (user == null || !_hasher.Verify(user.PasswordHash, password))
            return ApiResponse<LoginResponse>.Error("Invalid username or password");

        await _repo.UpdateAsync(user, ct);

        var token = _tokenService.GenerateToken(user);

        var response = new LoginResponse
        {
            UserId = user.Id,
            Username = user.Username,
            Token = token
        };

        return ApiResponse<LoginResponse>.Ok(response);
    }

    public async Task<ApiResponse<RegisterResponse>> RegisterAsync(RegisterRequest request, CancellationToken ct)
    {
        if (await _repo.ExistsByUsernameAsync(request.Username, ct))
            return ApiResponse<RegisterResponse>.Error("Username already exists");

        var user = new User
        {
            Username = request.Username,
            PasswordHash = _hasher.Hash(request.Password)
        };

        var created = await _repo.CreateAsync(user, ct);

        var token = _tokenService.GenerateToken(created);

        var response = new RegisterResponse
        {
            UserId = created.Id,
            Username = created.Username,
            Token = token
        };

        return ApiResponse<RegisterResponse>.Ok(response);
    }
}
