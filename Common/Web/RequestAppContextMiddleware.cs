using Microsoft.AspNetCore.Http;

namespace Common.Web
{
    public class RequestAppContextMiddleware
    {
        private readonly RequestDelegate _next;

        public RequestAppContextMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            RequestAppContext.RequestUrl =
                $"{context.Request.Scheme}://" +
                $"{context.Request.Host}{context.Request.Path}";

            RequestAppContext.RemoteAddress =
                context.Connection
                    .RemoteIpAddress?.ToString() ?? "";

            RequestAppContext.UserId = "";

            await _next(context);
        }
    }
}