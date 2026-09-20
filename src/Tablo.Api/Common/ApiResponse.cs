using System.Collections.Generic;

namespace Tablo.Api.Common
{
    public class ApiResponse<T>
    {
        public bool Succeeded { get; set; }
        public T? Data { get; set; }
        public string? Message { get; set; }
        public IDictionary<string, string[]>? Errors { get; set; }
        public string? CorrelationId { get; set; }

        public static ApiResponse<T> Success(T data, string? message = null)
        {
            return new ApiResponse<T>
            {
                Succeeded = true,
                Data = data,
                Message = message
            };
        }

        public static ApiResponse<T> Failure(IDictionary<string, string[]> errors, string? message = "One or more validation errors occurred.")
        {
            return new ApiResponse<T>
            {
                Succeeded = false,
                Message = message,
                Errors = errors
            };
        }

        public static ApiResponse<T> Failure(string errorMessage)
        {
            return new ApiResponse<T>
            {
                Succeeded = false,
                Message = errorMessage
            };
        }
    }
}
