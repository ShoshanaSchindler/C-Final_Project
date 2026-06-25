using GatherUp.Core.Exceptions;
using System.Text.Json;

namespace GatherUp.API.Middleware
{
    public class ExceptionMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly IWebHostEnvironment _env;

        public ExceptionMiddleware(RequestDelegate next, IWebHostEnvironment env)
        {
            _next = next;
            _env  = env;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                await _next(context);
            }
            catch (Exception ex)
            {
                await HandleExceptionAsync(context, ex);
            }
        }

        private Task HandleExceptionAsync(HttpContext context, Exception ex)
        {
            int statusCode = ex switch
            {
                NotFoundException      => 404,
                ValidationException    => 400,
                UnauthorizedException  => 401,
                ForbiddenException     => 403,
                LockedReceiptException => 400,
                _                      => 500
            };

            context.Response.ContentType = "application/json";
            context.Response.StatusCode  = statusCode;

            // בסביבת production לא חושפים stack trace
            var message = (statusCode == 500 && !_env.IsDevelopment())
                ? "An internal server error occurred."
                : ex.Message;

            var body = JsonSerializer.Serialize(new { error = message });
            return context.Response.WriteAsync(body);
        }
    }
}
