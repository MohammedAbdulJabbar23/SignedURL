namespace AppService.Shared;

public class ApiResponse<T>
{
    public bool Success { get; set; }
    public string? Message { get; set; }
    public T? Data { get; set; }

    public static ApiResponse<T> Ok(T data) =>
        new ApiResponse<T> { Success = true, Data = data };

    public static ApiResponse<T> OkMessage(string message) =>
        new ApiResponse<T> { Success = true, Message = message };

    public static ApiResponse<T> Error(string message) =>
        new ApiResponse<T> { Success = false, Message = message };
}