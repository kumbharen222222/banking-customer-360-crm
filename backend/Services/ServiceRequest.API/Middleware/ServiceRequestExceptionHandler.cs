using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using ServiceRequest.API.Exceptions;

namespace ServiceRequest.API.Middleware;

public sealed class ServiceRequestExceptionHandler(ILogger<ServiceRequestExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        var (status, title, detail) = exception switch
        {
            CustomerReferenceException customer => (404, "Customer not found", customer.Message),
            CustomerApiAuthenticationException => (502, "Customer service authentication failed", "Customer.API did not accept the forwarded authentication."),
            CustomerApiUnavailableException => (503, "Customer service unavailable", "Customer.API could not complete the request."),
            CustomerApiResponseException => (502, "Invalid customer service response", "Customer.API returned a response ServiceRequest.API could not process."),
            _ => (0, null, null)
        };
        if (status == 0) return false;
        logger.LogWarning("ServiceRequest API request rejected with status {StatusCode} ({ExceptionType}).", status, exception.GetType().Name);
        context.Response.StatusCode = status;
        await context.Response.WriteAsJsonAsync(new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = detail,
            Instance = context.Request.Path
        }, cancellationToken);
        return true;
    }
}
