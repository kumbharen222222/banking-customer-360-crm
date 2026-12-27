using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Customer.API.Exceptions;
using Customer.API.Interfaces;

namespace Customer.API.Services;

public sealed class IdentityRelationshipManagerValidator(HttpClient httpClient) : IRelationshipManagerValidator
{
    private const int MaximumResponseBytes = 65536;

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        MaxDepth = 8
    };

    public async Task ValidateAsync(
        Guid employeeId,
        string bearerToken,
        CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"api/employees/{employeeId:D}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearerToken);

        HttpResponseMessage response;
        try
        {
            response = await httpClient.SendAsync(
                request,
                HttpCompletionOption.ResponseHeadersRead,
                cancellationToken);
        }
        catch (HttpRequestException exception)
        {
            throw new IdentityDependencyUnavailableException(
                "Identity.API could not be reached.",
                exception);
        }
        catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            throw new IdentityDependencyUnavailableException(
                "Identity.API did not respond before the request timed out.",
                exception);
        }

        using (response)
        {
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                throw new System.ComponentModel.DataAnnotations.ValidationException(
                    "The selected employee does not exist.");
            }

            if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                throw new UnauthorizedAccessException("Identity.API rejected the current administrator token.");
            }

            if (response.StatusCode == HttpStatusCode.Forbidden)
            {
                throw new ForbiddenOperationException(
                    "Identity.API does not permit the current employee to validate relationship managers.");
            }

            if (!response.IsSuccessStatusCode ||
                (response.Content.Headers.ContentLength is > 65536))
            {
                throw new IdentityDependencyUnavailableException(
                    "Identity.API returned an unsuccessful or oversized employee response.");
            }

            IdentityEmployeeResponse? employee;
            try
            {
                employee = await ReadEmployeeResponseAsync(response.Content, cancellationToken);
            }
            catch (JsonException exception)
            {
                throw new IdentityDependencyUnavailableException(
                    "Identity.API returned an invalid employee response.",
                    exception);
            }
            catch (IOException exception)
            {
                throw new IdentityDependencyUnavailableException(
                    "Identity.API employee response could not be read.",
                    exception);
            }
            catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
            {
                throw new IdentityDependencyUnavailableException(
                    "Identity.API did not complete its employee response before the request timed out.",
                    exception);
            }

            if (employee is null || employee.Id != employeeId || employee.Role is null)
            {
                throw new IdentityDependencyUnavailableException(
                    "Identity.API returned an incomplete employee response.");
            }

            if (!employee.IsActive ||
                !string.Equals(employee.Role, "RelationshipManager", StringComparison.Ordinal))
            {
                throw new System.ComponentModel.DataAnnotations.ValidationException(
                    "The selected employee must be an active RelationshipManager.");
            }
        }
    }

    private static async Task<IdentityEmployeeResponse?> ReadEmployeeResponseAsync(
        HttpContent content,
        CancellationToken cancellationToken)
    {
        await using var responseStream = await content.ReadAsStreamAsync(cancellationToken);
        await using var boundedStream = new MemoryStream();
        var buffer = new byte[8192];

        while (true)
        {
            var bytesRead = await responseStream.ReadAsync(buffer.AsMemory(), cancellationToken);
            if (bytesRead == 0)
            {
                break;
            }

            if (boundedStream.Length + bytesRead > MaximumResponseBytes)
            {
                throw new IdentityDependencyUnavailableException(
                    "Identity.API returned an oversized employee response.");
            }

            await boundedStream.WriteAsync(buffer.AsMemory(0, bytesRead), cancellationToken);
        }

        boundedStream.Position = 0;
        return await JsonSerializer.DeserializeAsync<IdentityEmployeeResponse>(
            boundedStream,
            JsonOptions,
            cancellationToken);
    }

    private sealed record IdentityEmployeeResponse(Guid Id, string? Role, bool IsActive);
}
