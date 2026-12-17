using AuditLog.Api.Errors;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using System.Text.Json;
using System.Text;

namespace AuditLog.Api.Tests.Errors;

public class ApiExceptionHandlerTests
{
    [Theory]
    [InlineData("argument", 400)]
    [InlineData("domain-validation", 400)]
    [InlineData("conflict", 409)]
    public async Task TryHandleAsync_KnownErrors_ReturnsProblemDetails(
        string errorType,
        int expectedStatus)
    {
        Exception exception = errorType switch
        {
            "argument" => new ArgumentException("Invalid input."),
            "domain-validation" => new AuditValidationException("Invalid operation."),
            "conflict" => new AuditConflictException("Audit integrity conflict."),
            _ => throw new ArgumentOutOfRangeException(nameof(errorType))
        };

        var response = await HandleAsync(exception);

        Assert.Equal(expectedStatus, response.StatusCode);
        Assert.StartsWith("application/problem+json", response.ContentType);

        using var document = JsonDocument.Parse(response.Body);
        Assert.Equal(expectedStatus, document.RootElement.GetProperty("status").GetInt32());
        Assert.Equal("test-trace-id", document.RootElement.GetProperty("traceId").GetString());
    }

    [Fact]
    public async Task TryHandleAsync_UnexpectedError_HidesInternalDetails()
    {
        const string internalDetail = "private database connection detail";
        var exception = new InvalidOperationException(internalDetail);
        exception.Data["stackTrace"] = "private stack detail";

        var response = await HandleAsync(exception);

        Assert.Equal(StatusCodes.Status500InternalServerError, response.StatusCode);

        using var document = JsonDocument.Parse(response.Body);
        Assert.Equal(
            "An unexpected error occurred.",
            document.RootElement.GetProperty("detail").GetString());
        Assert.DoesNotContain(internalDetail, response.Body, StringComparison.Ordinal);
        Assert.DoesNotContain("private stack detail", response.Body, StringComparison.Ordinal);
        Assert.DoesNotContain("stackTrace", response.Body, StringComparison.Ordinal);
        Assert.Equal("test-trace-id", document.RootElement.GetProperty("traceId").GetString());
    }

    private static async Task<(int StatusCode, string ContentType, string Body)> HandleAsync(
        Exception exception)
    {
        using var services = new ServiceCollection()
            .AddLogging()
            .AddProblemDetails()
            .BuildServiceProvider();

        var httpContext = new DefaultHttpContext
        {
            RequestServices = services
        };
        httpContext.TraceIdentifier = "test-trace-id";
        httpContext.Request.Path = "/test";
        httpContext.Response.Body = new MemoryStream();

        var handler = new ApiExceptionHandler(
            services.GetRequiredService<IProblemDetailsService>(),
            NullLogger<ApiExceptionHandler>.Instance);

        Assert.True(await handler.TryHandleAsync(
            httpContext,
            exception,
            CancellationToken.None));

        httpContext.Response.Body.Position = 0;
        using var reader = new StreamReader(
            httpContext.Response.Body,
            Encoding.UTF8);
        string body = await reader.ReadToEndAsync();

        return (
            httpContext.Response.StatusCode,
            httpContext.Response.ContentType ?? string.Empty,
            body);
    }
}
