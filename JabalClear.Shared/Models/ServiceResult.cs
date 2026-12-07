using System;
using System.Collections.Generic;
using System.Text;

namespace JabalClear.Shared.Models
{
    public class ServiceResult<T>
    {
        public bool Success { get; set; }
        public string? Error { get; set; }
        public T? Data { get; set; }

        public static ServiceResult<T> Ok(T data)
            => new() { Success = true, Data = data };

        public static ServiceResult<T> Fail(string error)
            => new() { Success = false, Error = error };
    }

    public class ServiceResult
    {
        public bool Success { get; set; }
        public string? Message { get; set; }
        public string? Error { get; set; }

        public static ServiceResult Ok(string? message = null)
            => new() { Success = true, Message = message };

        public static ServiceResult Fail(string error)
            => new() { Success = false, Error = error };
    }
}
