

namespace StorageService.Upload.DTOs;

public class ImageData
{
    public byte[] Bytes { get; set; } = Array.Empty<byte>();
    public string ContentType { get; set; } = string.Empty;
}