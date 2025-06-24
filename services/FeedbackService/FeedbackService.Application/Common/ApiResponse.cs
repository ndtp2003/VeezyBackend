namespace FeedbackService.Application.Common
{
    public class ApiResponse<T>
    {
        public bool Flag { get; set; }
        public string Message { get; set; } = null!;
        public T? Data { get; set; }
        public int Code { get; set; }

        public static ApiResponse<T> Success(T data, string message = "Success")
        {
            return new ApiResponse<T>
            {
                Flag = true,
                Message = message,
                Data = data,
                Code = 200
            };
        }

        public static ApiResponse<T> Fail(int code, string message)
        {
            return new ApiResponse<T>
            {
                Flag = false,
                Message = message,
                Data = default,
                Code = code
            };
        }
    }
} 