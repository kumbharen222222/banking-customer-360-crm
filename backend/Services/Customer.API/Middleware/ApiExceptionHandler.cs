using System.ComponentModel.DataAnnotations;
using Customer.API.Exceptions;
using Microsoft.AspNetCore.Diagnostics;

namespace Customer.API.Middleware;

public sealed class ApiExceptionHandler(ILogger<ApiExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (statusCode, title, detail) = exception switch
        {
            ValidationException validation => (
                StatusCodes.Status400BadRequest,
                "Validation failed.",
                validation.Message),
            ConflictException conflict => (
                StatusCodes.Status409Conflict,
                "Conflict.",
                conflict.Message),
            ResourceNotFoundException notFound => (
                StatusCodes.Status404NotFound,
                "Resource not found.",
                notFound.Message),
            ForbiddenOperationException forbidden => (
                StatusCodes.Status403Forbidden,
                "Operation forbidden.",
                forbidden.Message),
            IdentityDependencyUnavailableException => (
                StatusCodes.Status503ServiceUnavailable,
                "Identity service is unavailable.",
                "The required employee validation service could not be reached or returned an invalid response."),
            UnauthorizedAccessException => (
                StatusCodes.Status401Unauthorized,
                "Authentication failed.",
                "The authenticated employee is no longer authorized for this operation."),
            _ => (
                StatusCodes.Status500InternalServerError,
                "An unexpected error occurred.",
                (string?)null)
        };

        if (statusCode >= StatusCodes.Status500InternalServerError)
        {
            logger.LogError(
                "Unhandled {ExceptionType} for {Method} {Path}.",
                exception.GetType().Name,
                httpContext.Request.Method,
                httpContext.Request.Path);
        }

        httpContext.Response.StatusCode = statusCode;
        await Results.Problem(
            statusCode: statusCode,
            title: title,
            detail: detail,
            instance: httpContext.Request.Path)
            .ExecuteAsync(httpContext);
        return true;
    }
}
