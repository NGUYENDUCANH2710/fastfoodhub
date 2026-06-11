using System;
using System.Net;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;

namespace FastFoodHubAPI.Middlewares
{
    public class ExceptionMiddleware
    {
        private readonly RequestDelegate _next;

        public ExceptionMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext httpContext)
        {
            try
            {
                await _next(httpContext);
            }
            catch (Exception ex)
            {
                await HandleExceptionAsync(httpContext, ex);
            }
        }

        private static Task HandleExceptionAsync(HttpContext context, Exception exception)
        {
            context.Response.ContentType = "application/json";

            var statusCode = HttpStatusCode.InternalServerError;
            string message = "Đã xảy ra lỗi hệ thống. Vui lòng liên hệ quản trị viên hoặc thử lại sau.";

            if (exception is ValidationException validationEx)
            {
                statusCode = HttpStatusCode.BadRequest;
                message = validationEx.Message;
            }
            else if (exception is UnauthorizedAccessException unauthorizedEx)
            {
                statusCode = HttpStatusCode.Unauthorized;
                message = unauthorizedEx.Message;
            }
            else
            {
                // Log exception internally to Console
                Console.WriteLine($"[Global Error] Exception: {exception.Message}\nStacktrace: {exception.StackTrace}");
            }

            context.Response.StatusCode = (int)statusCode;

            var response = new { message = message };
            return context.Response.WriteAsync(JsonSerializer.Serialize(response));
        }
    }
}
