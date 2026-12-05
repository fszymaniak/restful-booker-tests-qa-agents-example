using System.Net;
using System.Text.Json;

namespace RestfulBooker.Api.Client;

/// <summary>
/// A response read in full. Tests assert on status and raw body as often as on the
/// typed model, because several endpoints answer with plain text or broken payloads.
/// </summary>
public sealed class ApiResponse
{
    public required HttpStatusCode StatusCode { get; init; }

    public required string Body { get; init; }

    public string? MediaType { get; init; }

    public T As<T>() =>
        JsonSerializer.Deserialize<T>(Body, Json.Strict)
        ?? throw new InvalidOperationException($"Response body is not a {typeof(T).Name}: {Body}");

    public override string ToString() => $"{(int)StatusCode} {StatusCode}: {Body}";

    internal static async Task<ApiResponse> ReadAsync(HttpResponseMessage response, CancellationToken ct) => new()
    {
        StatusCode = response.StatusCode,
        Body = await response.Content.ReadAsStringAsync(ct).ConfigureAwait(false),
        MediaType = response.Content.Headers.ContentType?.MediaType,
    };
}
