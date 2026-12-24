using Complaint.API.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Complaint.API.Middleware;

public sealed class ComplaintExceptionHandler(ILogger<ComplaintExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (statusCode, title, detail) = exception switch
        {
            ComplaintValidationException validation =>
                (StatusCodes.Status400BadRequest, "Invalid complaint request", validation.Message),
            ComplaintConflictException conflict =>
                (StatusCodes.Status409Conflict, "Complaint conflict", conflict.Message),
            CustomerReferenceException customer =>
                (StatusCodes.Status404NotFound, "Customer not found", customer.Message),
            _ => (0, null, null)
        };

        if (statusCode == 0)
        {
            return false;
        }

        logger.LogWarning(exception, "Complaint API request rejected with status {StatusCode}.", statusCode);
        httpContext.Response.StatusCode = statusCode;
        await httpContext.Response.WriteAsJsonAsync(
            new ProblemDetails
            {
                Status = statusCode,
                Title = title,
                Detail = detail,
                Instance = httpContext.Request.Path
            },
            cancellationToken);
        return true;
    }
}
