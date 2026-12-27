using Account.API.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Account.API.Middleware;

public sealed class AccountExceptionHandler(ILogger<AccountExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        var (status, title, detail) = exception switch
        {
            CustomerReferenceException customer => (404, "Customer not found", customer.Message),
            CustomerApiAuthenticationException => (502, "Customer service authentication failed", "Customer.API did not accept the forwarded authentication."),
            CustomerApiUnavailableException => (503, "Customer service unavailable", "Customer.API could not complete the request."),
            CustomerApiResponseException => (502, "Invalid customer service response", "Customer.API returned a response Account.API could not process."),
            _ => (0, null, null)
        };
        if (status == 0) return false;
        logger.LogWarning("Account API request rejected with status {StatusCode} ({ExceptionType}).", status, exception.GetType().Name);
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
