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
            CustomerApiAuthenticationException =>
                (StatusCodes.Status502BadGateway, "Customer service authentication failed",
                    "Customer.API did not accept the forwarded authentication."),
            CustomerApiUnavailableException =>
                (StatusCodes.Status503ServiceUnavailable, "Customer service unavailable",
                    "Customer.API could not complete the request."),
            CustomerApiResponseException =>
                (StatusCodes.Status502BadGateway, "Invalid customer service response",
                    "Customer.API returned a response that Complaint.API could not process."),
            _ => (0, null, null)
        };

        if (statusCode == 0)
        {
            return false;
        }

        logger.LogWarning(
            "Complaint API request rejected with status {StatusCode} ({ExceptionType}).",
            statusCode,
            exception.GetType().Name);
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
