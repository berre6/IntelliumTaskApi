
using IntelliumTaskApi.Middleware;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using System.Text.Json;

namespace IntelliumTaskApi.Tests;

public class GlobalExceptionMiddlewareTests
{
    [Fact]
    public async Task InvokeAsync_ShouldReturn500WhenUnexpectedExceptionOccurs()
    {
        // Hata oluşturan örnek bir sonraki middleware.
        RequestDelegate next = _ =>
            throw new InvalidOperationException("Sensitive error details");

        var middleware = new GlobalExceptionMiddleware(
            next,
            NullLogger<GlobalExceptionMiddleware>.Instance);

        var context = new DefaultHttpContext();
        context.TraceIdentifier = "test-trace-id";

        context.Response.Body = new MemoryStream();

        await middleware.InvokeAsync(context);

        Assert.Equal(
            StatusCodes.Status500InternalServerError,
            context.Response.StatusCode);

        context.Response.Body.Position = 0;

        using var document = await JsonDocument.ParseAsync(
            context.Response.Body);

        var response = document.RootElement;

        Assert.Equal(
            "An unexpected error occurred.",
            response.GetProperty("error").GetString());

        Assert.Equal(
            "test-trace-id",
            response.GetProperty("traceId").GetString());

        Assert.DoesNotContain(
            "Sensitive error details",
            response.ToString());
    }

    [Fact]
    public async Task InvokeAsync_ShouldPreserveUnauthorizedResponse()
    {
        // Sonraki middleware'in 401 döndürdüğü senaryo.
        RequestDelegate next = context =>
        {
            context.Response.StatusCode =
                StatusCodes.Status401Unauthorized;

            return Task.CompletedTask;
        };

        var middleware = new GlobalExceptionMiddleware(
            next,
            NullLogger<GlobalExceptionMiddleware>.Instance);

        var context = new DefaultHttpContext();

        await middleware.InvokeAsync(context);

        Assert.Equal(
            StatusCodes.Status401Unauthorized,
            context.Response.StatusCode);
    }

    [Fact]
    public async Task InvokeAsync_ShouldPreserveExistingSuccessfulResponse()
    {
        // Hata oluşmayan normal istek senaryosu.
        RequestDelegate next = context =>
        {
            context.Response.StatusCode =
                StatusCodes.Status200OK;

            return Task.CompletedTask;
        };

        var middleware = new GlobalExceptionMiddleware(
            next,
            NullLogger<GlobalExceptionMiddleware>.Instance);

        var context = new DefaultHttpContext();

        await middleware.InvokeAsync(context);

        Assert.Equal(
            StatusCodes.Status200OK,
            context.Response.StatusCode);
    }
}
