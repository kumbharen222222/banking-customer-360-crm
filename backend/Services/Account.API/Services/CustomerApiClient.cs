using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;
using Account.API.Exceptions;
using Account.API.Interfaces;

namespace Account.API.Services;

public sealed class CustomerApiClient(HttpClient httpClient) : ICustomerApiClient
{
    public const int TimeoutSeconds = 5;
    private const int MaximumResponseBytes = 128 * 1024;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task VerifyActiveCustomerAsync(Guid customerId, string authorizationHeader, CancellationToken cancellationToken)
    {
        if (!AuthenticationHeaderValue.TryParse(authorizationHeader, out var authorization) ||
            !string.Equals(authorization.Scheme, "Bearer", StringComparison.OrdinalIgnoreCase) ||
            string.IsNullOrWhiteSpace(authorization.Parameter))
            throw new CustomerApiAuthenticationException();

        using var request = new HttpRequestMessage(HttpMethod.Get, $"api/customers/{customerId:D}");
        request.Headers.Authorization = authorization;
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(TimeoutSeconds));
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeout.Token);

        HttpResponseMessage response;
        try
        {
            response = await httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, linked.Token);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new CustomerApiUnavailableException("Customer.API request timed out.");
        }
        catch (HttpRequestException)
        {
            throw new CustomerApiUnavailableException("Customer.API could not be reached.");
        }

        using (response)
        {
            if (response.StatusCode == HttpStatusCode.NotFound)
                throw new CustomerReferenceException();
            if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
                throw new CustomerApiAuthenticationException();
            if ((int)response.StatusCode >= 500)
                throw new CustomerApiUnavailableException("Customer.API is unavailable.");
            if (!response.IsSuccessStatusCode)
                throw new CustomerApiResponseException("Customer.API returned an unexpected response.");
            if (!string.Equals(response.Content.Headers.ContentType?.MediaType, "application/json", StringComparison.OrdinalIgnoreCase))
                throw new CustomerApiResponseException("Customer.API returned a non-JSON response.");

            try
            {
                var content = await response.Content.ReadAsByteArrayAsync(linked.Token);
                if (content.Length > MaximumResponseBytes)
                    throw new CustomerApiResponseException("Customer.API returned an oversized response.");
                var customer = JsonSerializer.Deserialize<CustomerApiResponse>(content, JsonOptions);
                if (customer is null || customer.Id != customerId)
                    throw new CustomerApiResponseException("Customer.API returned an invalid customer identity.");
                if (string.Equals(customer.Status, "Inactive", StringComparison.OrdinalIgnoreCase))
                    throw new CustomerReferenceException();
                if (!string.Equals(customer.Status, "Active", StringComparison.OrdinalIgnoreCase))
                    throw new CustomerApiResponseException("Customer.API returned an unsupported customer status.");
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                throw new CustomerApiUnavailableException("Customer.API request timed out.");
            }
            catch (JsonException)
            {
                throw new CustomerApiResponseException("Customer.API returned malformed customer data.");
            }
        }
    }

    private sealed record CustomerApiResponse(
        [property: JsonPropertyName("id")] Guid Id,
        [property: JsonPropertyName("status")] string? Status);
}
