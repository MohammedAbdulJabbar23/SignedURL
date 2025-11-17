using Microsoft.Extensions.DependencyInjection;
using AppService.Services;

namespace AppService.Extensions;

public static partial class ServiceCollectionExtensions
{
    public static IServiceCollection AddAuthServices(this IServiceCollection services)
    {
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<ITokenService, TokenService>();
        services.AddScoped<IPasswordHasher, PasswordHasherService>();
        services.AddScoped<IUserRepository, UserRepository>();
        return services;
    }
}
