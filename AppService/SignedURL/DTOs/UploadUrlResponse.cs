
namespace AppService.SignedURL.DTOs;

public class UploadUrlResponse
{
    public string UploadUrl { get; set; } = string.Empty;
    public string UploadToken { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public long MaxSizeBytes { get; set; }
    public List<string> AllowedContentTypes { get; set; } = new();
}