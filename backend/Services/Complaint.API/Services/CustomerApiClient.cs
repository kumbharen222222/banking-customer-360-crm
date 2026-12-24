using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;
using Complaint.API.Exceptions;
using Complaint.API.Interfaces;

namespace Complaint.API.Services;

public sealed class CustomerApiClient(HttpClient httpClient) : ICustomerApiClient
{
    public const int TimeoutSeconds = 5;

    private const int MaximumResponseBytes = 128 * 1024;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<CustomerReference> GetActiveCustomerAsync(
        Guid customerId,
        string authorizationHeader,
        CancellationToken cancellationToken)
    {
        if (!AuthenticationHeaderValue.TryParse(authorizationHeader, out var authorization) ||
            !string.Equals(authorization.Scheme, "Bearer", StringComparison.OrdinalIgnoreCase) ||
            string.IsNullOrWhiteSpace(authorization.Parameter))
        {
            throw new CustomerApiAuthenticationException();
        }

        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"api/customers/{customerId:D}");
        request.Headers.Authorization = authorization;
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(TimeoutSeconds));
        using var requestCancellation = CancellationTokenSource.CreateLinkedTokenSource(
            cancellationToken,
            timeout.Token);
        var requestCancellationToken = requestCancellation.Token;

        HttpResponseMessage response;
        try
        {
            response = await httpClient.SendAsync(
                request,
                HttpCompletionOption.ResponseHeadersRead,
                requestCancellationToken);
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
            {
                throw new CustomerReferenceException();
            }

            if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
            {
                throw new CustomerApiAuthenticationException();
            }

            if ((int)response.StatusCode >= 500)
            {
                throw new CustomerApiUnavailableException("Customer.API is unavailable.");
            }

            if (!response.IsSuccessStatusCode)
            {
                throw new CustomerApiResponseException("Customer.API returned an unexpected response.");
            }

            if (response.Content.Headers.ContentLength is > MaximumResponseBytes)
            {
                throw new CustomerApiResponseException("Customer.API returned an oversized response.");
            }

            if (!IsJsonContentType(response.Content.Headers.ContentType?.MediaType))
            {
                throw new CustomerApiResponseException("Customer.API returned a non-JSON response.");
            }

            byte[] content;
            try
            {
                content = await ReadBoundedContentAsync(response, requestCancellationToken);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                throw new CustomerApiUnavailableException("Customer.API request timed out.");
            }
            catch (HttpRequestException)
            {
                throw new CustomerApiUnavailableException("Customer.API response could not be read.");
            }
            catch (IOException)
            {
                throw new CustomerApiUnavailableException("Customer.API response could not be read.");
            }
            CustomerApiResponse? customer;
            try
            {
                customer = JsonSerializer.Deserialize<CustomerApiResponse>(content, JsonOptions);
            }
            catch (JsonException)
            {
                throw new CustomerApiResponseException("Customer.API returned malformed customer data.");
            }

            if (customer is null || customer.Id != customerId)
            {
                throw new CustomerApiResponseException("Customer.API returned an invalid customer identity.");
            }

            if (string.Equals(customer.Status, "Inactive", StringComparison.OrdinalIgnoreCase))
            {
                throw new CustomerReferenceException();
            }

            if (!string.Equals(customer.Status, "Active", StringComparison.OrdinalIgnoreCase))
            {
                throw new CustomerApiResponseException("Customer.API returned an unsupported customer status.");
            }

            var displayName = string.Join(
                ' ',
                new[] { customer.FirstName, customer.LastName }
                    .Where(name => !string.IsNullOrWhiteSpace(name)))
                .Trim();

            return new CustomerReference(customer.Id, displayName.Length == 0 ? null : displayName);
        }
    }

    private static bool IsJsonContentType(string? mediaType) =>
        string.Equals(mediaType, "application/json", StringComparison.OrdinalIgnoreCase) ||
        mediaType?.EndsWith("+json", StringComparison.OrdinalIgnoreCase) == true;

    private static async Task<byte[]> ReadBoundedContentAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var buffer = new MemoryStream();
        var chunk = new byte[8192];

        while (true)
        {
            var bytesRead = await stream.ReadAsync(chunk, cancellationToken);
            if (bytesRead == 0)
            {
                return buffer.ToArray();
            }

            if (buffer.Length + bytesRead > MaximumResponseBytes)
            {
                throw new CustomerApiResponseException("Customer.API returned an oversized response.");
            }

            await buffer.WriteAsync(chunk.AsMemory(0, bytesRead), cancellationToken);
        }
    }

    private sealed record CustomerApiResponse(
        [property: JsonPropertyName("id")] Guid Id,
        [property: JsonPropertyName("status")] string? Status,
        [property: JsonPropertyName("firstName")] string? FirstName,
        [property: JsonPropertyName("lastName")] string? LastName);
}
