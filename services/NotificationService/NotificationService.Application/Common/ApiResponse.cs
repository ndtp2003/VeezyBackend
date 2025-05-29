namespace NotificationService.Application.Common
{
    public class ApiResponse<T>
    {
        public bool Flag { get; set; }
        public int Code { get; set; }
        public string Message { get; set; } = null!;
        public T? Data { get; set; }

        public static ApiResponse<T> Success(T data, string message = "Success")
        {
            return new ApiResponse<T>
            {
                Flag = true,
                Code = 200,
                Message = message,
                Data = data
            };
        }

        public static ApiResponse<T> Fail(int code, string message)
        {
            return new ApiResponse<T>
            {
                Flag = false,
                Code = code,
                Message = message
            };
        }
    }
} 