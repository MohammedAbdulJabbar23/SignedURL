public class UploadMetadata
{
    public string Token { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }
    public long MaxSizeBytes { get; set; }
    public DateTime ExpiresAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string Signature { get; set; } = string.Empty;
    public List<string> AllowedContentTypes { get; set; } = new();
}

public class ImageMetadata
{
    public string ImageId { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }
    public DateTime UploadedAt { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string FilePath { get; set; } = string.Empty;
}

