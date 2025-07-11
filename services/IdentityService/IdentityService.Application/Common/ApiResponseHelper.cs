using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace IdentityService.Application.Common
{
    public static class ApiResponseHelper
    {
        public static ApiResponse<T> CreateErrorResponse<T>(ModelStateDictionary modelState)
        {
            var errors = modelState
                .Where(x => x.Value?.Errors.Count > 0)
                .SelectMany(x => x.Value!.Errors)
                .Select(x => x.ErrorMessage)
                .ToList();

            var errorMessage = errors.Any() ? string.Join("; ", errors) : "Validation failed";
            return ApiResponse<T>.Fail(400, errorMessage);
        }

        public static ApiResponse<T> CreateErrorResponse<T>(List<string> validationErrors)
        {
            var errorMessage = validationErrors.Any() ? string.Join("; ", validationErrors) : "Validation failed";
            return ApiResponse<T>.Fail(400, errorMessage);
        }
    }
} 