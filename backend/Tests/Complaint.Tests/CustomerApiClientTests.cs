using System.Net;
using System.Text;
using Complaint.API.Configuration;
using Complaint.API.Exceptions;
using Complaint.API.Middleware;
using Complaint.API.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;

namespace Complaint.Tests;

public sealed class CustomerApiClientTests
{
    private static readonly Guid CustomerId = Guid.Parse("38cb754f-4fdb-4915-862b-1e52b10bd5bf");

    [Fact]
    public async Task Active_customer_is_returned_and_bearer_token_is_forwarded()
    {
        var handler = new StubHttpMessageHandler((request, _) =>
        {
            Assert.Equal(HttpMethod.Get, request.Method);
            Assert.Equal($"/api/customers/{CustomerId:D}", request.RequestUri!.AbsolutePath);
            Assert.Equal("Bearer", request.Headers.Authorization?.Scheme);
            Assert.Equal("access-token", request.Headers.Authorization?.Parameter);

            return Task.FromResult(JsonResponse(
                HttpStatusCode.OK,
                $$"""{"id":"{{CustomerId}}","status":"Active","firstName":"Ada","lastName":"Lovelace"}"""));
        });
        using var httpClient = CreateHttpClient(handler);
        var client = new CustomerApiClient(httpClient);

        var customer = await client.GetActiveCustomerAsync(
            CustomerId,
            "Bearer access-token",
            CancellationToken.None);

        Assert.Equal(CustomerId, customer.Id);
        Assert.Equal("Ada Lovelace", customer.DisplayName);
    }

    [Fact]
    public async Task Inactive_customer_is_not_accepted()
    {
        using var httpClient = CreateHttpClient(new StubHttpMessageHandler((_, _) =>
            Task.FromResult(JsonResponse(
                HttpStatusCode.OK,
                $$"""{"id":"{{CustomerId}}","status":"Inactive","firstName":"Ada","lastName":"Lovelace"}"""))));
        var client = new CustomerApiClient(httpClient);

        await Assert.ThrowsAsync<CustomerReferenceException>(() =>
            client.GetActiveCustomerAsync(CustomerId, "Bearer access-token", CancellationToken.None));
    }

    [Fact]
    public async Task Missing_customer_is_distinguished_from_dependency_failures()
    {
        using var httpClient = CreateHttpClient(new StubHttpMessageHandler((_, _) =>
            Task.FromResult(JsonResponse(HttpStatusCode.NotFound, "{}"))));
        var client = new CustomerApiClient(httpClient);

        await Assert.ThrowsAsync<CustomerReferenceException>(() =>
            client.GetActiveCustomerAsync(CustomerId, "Bearer access-token", CancellationToken.None));
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.Forbidden)]
    public async Task Downstream_authentication_failures_are_not_customer_not_found(
        HttpStatusCode statusCode)
    {
        using var httpClient = CreateHttpClient(new StubHttpMessageHandler((_, _) =>
            Task.FromResult(JsonResponse(statusCode, "{}"))));
        var client = new CustomerApiClient(httpClient);

        await Assert.ThrowsAsync<CustomerApiAuthenticationException>(() =>
            client.GetActiveCustomerAsync(CustomerId, "Bearer access-token", CancellationToken.None));
    }

    [Theory]
    [InlineData("""{"id":"00000000-0000-0000-0000-000000000000","status":"Active"}""")]
    [InlineData("""{"id":"38cb754f-4fdb-4915-862b-1e52b10bd5bf","status":"Unknown"}""")]
    [InlineData("""not-json""")]
    public async Task Malformed_or_mismatched_customer_responses_are_rejected(string body)
    {
        using var httpClient = CreateHttpClient(new StubHttpMessageHandler((_, _) =>
            Task.FromResult(JsonResponse(HttpStatusCode.OK, body))));
        var client = new CustomerApiClient(httpClient);

        await Assert.ThrowsAsync<CustomerApiResponseException>(() =>
            client.GetActiveCustomerAsync(CustomerId, "Bearer access-token", CancellationToken.None));
    }

    [Theory]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task Downstream_dependency_failures_are_not_customer_not_found(
        HttpStatusCode statusCode)
    {
        using var httpClient = CreateHttpClient(new StubHttpMessageHandler((_, _) =>
            Task.FromResult(JsonResponse(statusCode, "{}"))));
        var client = new CustomerApiClient(httpClient);

        await Assert.ThrowsAsync<CustomerApiUnavailableException>(() =>
            client.GetActiveCustomerAsync(CustomerId, "Bearer access-token", CancellationToken.None));
    }

    [Fact]
    public async Task Network_failures_are_reported_as_dependency_unavailable()
    {
        using var httpClient = CreateHttpClient(new StubHttpMessageHandler((_, _) =>
            Task.FromException<HttpResponseMessage>(new HttpRequestException())));
        var client = new CustomerApiClient(httpClient);

        await Assert.ThrowsAsync<CustomerApiUnavailableException>(() =>
            client.GetActiveCustomerAsync(CustomerId, "Bearer access-token", CancellationToken.None));
    }

    [Fact]
    public async Task Caller_cancellation_is_not_mapped_to_dependency_timeout()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        using var httpClient = CreateHttpClient(new StubHttpMessageHandler((_, token) =>
            Task.FromCanceled<HttpResponseMessage>(token)));
        var client = new CustomerApiClient(httpClient);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            client.GetActiveCustomerAsync(CustomerId, "Bearer access-token", cancellation.Token));
    }

    [Fact]
    public async Task Timed_out_downstream_request_is_reported_as_dependency_unavailable()
    {
        using var httpClient = CreateHttpClient(new StubHttpMessageHandler((_, _) =>
            Task.FromException<HttpResponseMessage>(new OperationCanceledException())));
        httpClient.Timeout = TimeSpan.FromMilliseconds(1);
        var client = new CustomerApiClient(httpClient);

        await Assert.ThrowsAsync<CustomerApiUnavailableException>(() =>
            client.GetActiveCustomerAsync(CustomerId, "Bearer access-token", CancellationToken.None));
    }

    [Theory]
    [InlineData("http://localhost:5001")]
    [InlineData("https://customer.internal")]
    public void Customer_api_configuration_accepts_an_http_origin(string baseUrl)
    {
        Assert.True(new CustomerApiOptions { BaseUrl = baseUrl }.IsValid);
    }

    [Theory]
    [InlineData("http://localhost:5001/api/customers")]
    [InlineData("http://localhost:5001/?forward=https://untrusted.example")]
    [InlineData("http://user@localhost:5001")]
    [InlineData("http://customer.internal")]
    [InlineData("file:///tmp/customer-api")]
    public void Customer_api_configuration_rejects_non_origin_destinations(string baseUrl)
    {
        Assert.False(new CustomerApiOptions { BaseUrl = baseUrl }.IsValid);
    }

    [Theory]
    [MemberData(nameof(CustomerErrorMappings))]
    public async Task Customer_reference_and_dependency_failures_map_to_distinct_http_statuses(
        Exception exception,
        int expectedStatus)
    {
        var context = new DefaultHttpContext();
        context.Request.Path = "/api/complaints";
        await using var responseBody = new MemoryStream();
        context.Response.Body = responseBody;
        var exceptionHandler = new ComplaintExceptionHandler(
            NullLogger<ComplaintExceptionHandler>.Instance);

        var handled = await exceptionHandler.TryHandleAsync(
            context,
            exception,
            CancellationToken.None);

        Assert.True(handled);
        Assert.Equal(expectedStatus, context.Response.StatusCode);
    }

    public static IEnumerable<object[]> CustomerErrorMappings =>
    [
        [new CustomerReferenceException(), StatusCodes.Status404NotFound],
        [new CustomerApiAuthenticationException(), StatusCodes.Status502BadGateway],
        [new CustomerApiResponseException("bad response"), StatusCodes.Status502BadGateway],
        [new CustomerApiUnavailableException("unavailable"), StatusCodes.Status503ServiceUnavailable]
    ];

    private static HttpClient CreateHttpClient(HttpMessageHandler handler)
    {
        return new HttpClient(handler)
        {
            BaseAddress = new Uri("http://localhost:5001/")
        };
    }

    private static HttpResponseMessage JsonResponse(HttpStatusCode statusCode, string body) =>
        new(statusCode)
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json")
        };

    private sealed class StubHttpMessageHandler(
        Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> send) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken) =>
            send(request, cancellationToken);
    }
}
