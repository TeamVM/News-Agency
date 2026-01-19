using System.Text.Json;
using NewsApi.Api.Models;
using NewsApi.Domain.Exceptions;

namespace NewsApi.Api.Middleware;

public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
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

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        _logger.LogError(exception, "An error occurred: {Message}", exception.Message);

        var (statusCode, response) = exception switch
        {
            NotFoundException ex => (StatusCodes.Status404NotFound, new ErrorResponse
            {
                Error = ex.Message
            }),
            LockConflictException ex => (StatusCodes.Status409Conflict, new ErrorResponse
            {
                Error = ex.Message,
                Details = $"Locked by {ex.LockedBy}"
            }),
            UnauthorizedException ex => (StatusCodes.Status401Unauthorized, new ErrorResponse
            {
                Error = ex.Message,
                Details = "Please provide X-User-Id header"
            }),
            ForbiddenException ex => (StatusCodes.Status403Forbidden, new ErrorResponse
            {
                Error = ex.Message
            }),
            DomainException ex => (StatusCodes.Status400BadRequest, new ErrorResponse
            {
                Error = ex.Message
            }),
            _ => (StatusCodes.Status500InternalServerError, new ErrorResponse
            {
                Error = "An unexpected error occurred",
                Details = exception.Message
            })
        };

        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json";

        var json = JsonSerializer.Serialize(response, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });

        await context.Response.WriteAsync(json);
    }
}
