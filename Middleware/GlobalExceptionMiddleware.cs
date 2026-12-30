
namespace IntelliumTaskApi.Middleware;

// Beklenmeyen hataları merkezi olarak yakalar.
public class GlobalExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;

    public GlobalExceptionMiddleware(
        RequestDelegate next,
        ILogger<GlobalExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            // İsteği sonraki middleware'e aktar.
            await _next(context);
        }
        catch (Exception exception)
        {
            // Yanıt gönderilmeye başladıysa yeni bir yanıt oluşturulamaz.
            if (context.Response.HasStarted)
            {
                throw;
            }

            // Hatayı sunucu tarafında ayrıntılı olarak kaydet.
            _logger.LogError(
                exception,
                "Beklenmeyen bir hata oluştu. HTTP {Method} {Path}",
                context.Request.Method,
                context.Request.Path);

            // İstemciye hata detaylarını gösterme.
            context.Response.Clear();
            context.Response.StatusCode =
                StatusCodes.Status500InternalServerError;

            await context.Response.WriteAsJsonAsync(new
            {
                error = "An unexpected error occurred.",
                traceId = context.TraceIdentifier
            });
        }
    }
}
