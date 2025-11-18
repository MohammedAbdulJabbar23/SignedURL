
namespace StorageService.Upload.DTOs;


public class UploadResponse
{
    public string ImageId { get; set; } = string.Empty;
    public DateTime UploadedAt { get; set; }
    public long FileSizeBytes { get; set; }
}