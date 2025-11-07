namespace UserManagementAPI.Middleware;

public class RequestLoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RequestLoggingMiddleware> _logger;

    public RequestLoggingMiddleware(RequestDelegate next, ILogger<RequestLoggingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // Log incoming request
        var startTime = DateTime.UtcNow;
        var requestMethod = context.Request.Method;
        var requestPath = context.Request.Path;
        var queryString = context.Request.QueryString.HasValue ? context.Request.QueryString.Value : "";

        _logger.LogInformation("Incoming Request: {Method} {Path}{QueryString}", 
            requestMethod, requestPath, queryString);

        // Call the next middleware in the pipeline
        await _next(context);

        // Log response information
        var statusCode = context.Response.StatusCode;
        var duration = (DateTime.UtcNow - startTime).TotalMilliseconds;

        var logLevel = statusCode >= 500 ? LogLevel.Error :
                       statusCode >= 400 ? LogLevel.Warning :
                       LogLevel.Information;

        _logger.Log(logLevel, 
            "Completed Request: {Method} {Path} - Status: {StatusCode} - Duration: {Duration}ms",
            requestMethod, requestPath, statusCode, duration);
    }
}

// Extension method to register the middleware
public static class RequestLoggingMiddlewareExtensions
{
    public static IApplicationBuilder UseRequestLogging(this IApplicationBuilder builder)
    {
        return builder.UseMiddleware<RequestLoggingMiddleware>();
    }
}
