using AppService.Auth;
using AppService.Data;
using Microsoft.EntityFrameworkCore;

public interface IUserRepository
{
    Task<User?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<User?> GetByUsernameAsync(string username, CancellationToken ct = default);
    Task<bool> ExistsByUsernameAsync(string username, CancellationToken ct = default);
    Task<User> CreateAsync(User user, CancellationToken ct = default);
    Task UpdateAsync(User user, CancellationToken ct = default);
    Task DeleteAsync(Guid id, CancellationToken ct = default);
    Task<List<User>> GetAllAsync(int page = 1, int pageSize = 10, CancellationToken ct = default);
}

public class UserRepository : IUserRepository
{
    private readonly AppDbContext _context;
    private readonly ILogger<UserRepository> _logger;

    public UserRepository(AppDbContext context, ILogger<UserRepository> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<User?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        _logger.LogInformation("Getting user by ID: {UserId}", id);
        return await _context.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == id, ct);
    }

    public async Task<User?> GetByUsernameAsync(string username, CancellationToken ct = default)
    {
        _logger.LogInformation("Getting user by username: {Username}", username);
        return await _context.Users
            .FirstOrDefaultAsync(u => u.Username == username, ct);
    }

    public async Task<bool> ExistsByUsernameAsync(string username, CancellationToken ct = default)
    {
        return await _context.Users
            .AnyAsync(u => u.Username == username, ct);
    }

    public async Task<User> CreateAsync(User user, CancellationToken ct = default)
    {
        _logger.LogInformation("Creating new user: {Username}", user.Username);
        
        user.Id = Guid.NewGuid();
        user.CreatedAt = DateTime.UtcNow;
        
        _context.Users.Add(user);
        await _context.SaveChangesAsync(ct);
        
        _logger.LogInformation("User created successfully: {UserId}", user.Id);
        return user;
    }

    public async Task UpdateAsync(User user, CancellationToken ct = default)
    {
        _logger.LogInformation("Updating user: {UserId}", user.Id);
        
        user.UpdatedAt = DateTime.UtcNow;
        _context.Users.Update(user);
        await _context.SaveChangesAsync(ct);
        
        _logger.LogInformation("User updated successfully: {UserId}", user.Id);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        _logger.LogInformation("Soft deleting user: {UserId}", id);
        
        var user = await _context.Users.FindAsync(new object[] { id }, ct);
        if (user != null)
        {
            user.DeletedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync(ct);
            
            _logger.LogInformation("User deleted successfully: {UserId}", id);
        }
    }

    public async Task<List<User>> GetAllAsync(int page = 1, int pageSize = 10, CancellationToken ct = default)
    {
        _logger.LogInformation("Getting all users, page: {Page}, pageSize: {PageSize}", page, pageSize);
        
        return await _context.Users
            .AsNoTracking()
            .OrderByDescending(u => u.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);
    }
}

