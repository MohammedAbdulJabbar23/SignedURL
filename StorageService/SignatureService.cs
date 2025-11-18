

using System.Security.Cryptography;
using System.Text;

namespace StorageService.Services;

public interface ISignatureService
{
    string GenerateSignature(string fileName, string contentType, long fileSizeBytesBytes, DateTime expiresAt, string userId);
    bool ValidateSignature(string signature, string fileName, string contentType, long fileSizeBytes, DateTime expiresAt, string userId);
}

public class SignatureService : ISignatureService
{
    private readonly string _secretKey;
    private readonly ILogger<SignatureService> _logger;
    public SignatureService(IConfiguration configuration, ILogger<SignatureService> logger)
    {
        _secretKey = configuration["HmacSettings:SecretKey"]
            ?? throw new InvalidOperationException("HMAC secret key not configured");
        _logger = logger;
    }
    public string GenerateSignature(string fileName, string contentType, long fileSizeBytes, DateTime expiresAt, string userId)
    {
        var message = BuildSignatureMessage(fileName, contentType, fileSizeBytes, expiresAt, userId);
        return ComputeHmacSha256(message);
    }

    public bool ValidateSignature(string signature, string fileName, string contentType, long fileSizeBytes, DateTime expiresAt, string userId)
    {
        try
        {
            var expectedSignature = GenerateSignature(fileName, contentType, fileSizeBytes, expiresAt, userId);
            var isValid = CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(signature),
                Encoding.UTF8.GetBytes(expectedSignature)
            );

            if (!isValid)
            {
                _logger.LogWarning(
                    "Signature validation failed. Expected: {Expected}, Received: {Received}",
                    expectedSignature,
                    signature
                );
            }
            return isValid;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error validating signature");
            return false;
        }
    }

    private string BuildSignatureMessage(string fileName, string contentType, long fileSizeBytes, DateTime expiresAt, string userId)
    {
        return $"{fileName}|{contentType}|{fileSizeBytes}|{expiresAt:O}|{userId}";
    }
    private string ComputeHmacSha256(string message)
    {
        var keyBytes = Encoding.UTF8.GetBytes(this._secretKey);
        var messageBytes = Encoding.UTF8.GetBytes(message);
        using var hmac = new HMACSHA256(keyBytes);
        var hashBytes = hmac.ComputeHash(messageBytes);
        return Convert.ToBase64String(hashBytes);
    }

}