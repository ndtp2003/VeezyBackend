using System.Text.Json.Serialization;

namespace IdentityService.Application.Common
{
    public class ApiResponse<T>
    {
        [JsonPropertyName("flag")]
        public bool Flag { get; set; }

        [JsonPropertyName("code")]
        public int Code { get; set; }

        [JsonPropertyName("data")]
        public T? Data { get; set; }

        [JsonPropertyName("message")]
        public string? Message { get; set; }

        public static ApiResponse<T> Success(T data, int code = 200)
        {
            return new ApiResponse<T>
            {
                Flag = true,
                Code = code,
                Data = data,
                Message = null
            };
        }

        public static ApiResponse<T> Fail(int code, string message)
        {
            return new ApiResponse<T>
            {
                Flag = false,
                Code = code,
                Data = default,
                Message = message
            };
        }
    }
} 