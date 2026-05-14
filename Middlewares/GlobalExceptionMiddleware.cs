using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.SqlClient;
using System.Text.Json;
using System.Threading.Tasks;

namespace HRMS.Middlewares
{
    // You may need to install the Microsoft.AspNetCore.Http.Abstractions package into your project
    public class GlobalExceptionMiddleware
    {
        private readonly RequestDelegate _next;
        public GlobalExceptionMiddleware(RequestDelegate next)
        {
            _next = next;
        }
        public async Task Invoke(HttpContext httpContext)
        {
            try
            {
                 await _next(httpContext);
            }catch(Exception ex)
            {
                var isAjax = httpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest";
                if (isAjax)
                {
                    await HandelAjaxExceptionAsync(httpContext,ex);
                }
                else
                {
                    throw;
                }
            }
        }
        private static async Task HandelAjaxExceptionAsync(HttpContext httpContext,Exception ex)
        {
            httpContext.Response.ContentType = "application/json";
            var code = StatusCodes.Status500InternalServerError;
            string message = "Something went wrong. Please try again later.";
            if (ex.InnerException is SqlException sqlEx)
            {
                switch (sqlEx.Number)
                {
                    case 2601:
                    case 2627:
                        code = StatusCodes.Status400BadRequest;
                        message = "A record with this name already exists.";
                        break;
                    case 547:
                        code = StatusCodes.Status400BadRequest;
                        message = "This record cannot be deleted because it is being used in another table.";
                        break;
                }
            }
            else if (ex is JsonException jsonEx && (jsonEx.Message.Contains("cycle") || jsonEx.Message.Contains("circular reference")))
            {
                code = StatusCodes.Status500InternalServerError;
                message = "A data serialization error occurred. Please contact administrator.";
            }
            else if (ex is System.Data.SqlTypes.SqlNullValueException)
            {
                code = StatusCodes.Status500InternalServerError;
                message = "Invalid data found. Some required fields are missing.";
            }
            else if (ex is ArgumentException || ex is ArgumentNullException)
            {
                code = StatusCodes.Status400BadRequest;
                message = ex.Message;
            }
            else if (ex is UnauthorizedAccessException)
            {
                code = StatusCodes.Status401Unauthorized;
                message = "You don't have permission to perform this action.";
            }
            else if (ex is KeyNotFoundException)
            {
                code = StatusCodes.Status404NotFound;
                message = "The requested resource was not found.";
            }
            else if (ex.Message.Length < 200)
            {
                message = ex.Message;
            }
            httpContext.Response.StatusCode = code;
            httpContext.Response.ContentType = "application/json";
            await httpContext.Response.WriteAsJsonAsync(new { success = false, message });
        }
    }
    // Extension method used to add the middleware to the HTTP request pipeline.
    public static class GlobalExceptionMiddlewareExtensions
    {
        public static IApplicationBuilder UseGlobalExceptionMiddleware(this IApplicationBuilder builder)
        {
            return builder.UseMiddleware<GlobalExceptionMiddleware>();
        }
    }
}
