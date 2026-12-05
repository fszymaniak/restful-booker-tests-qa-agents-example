using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace RestfulBooker.Api.Client;

/// <summary>Thin client for https://restful-booker.herokuapp.com/apidoc/index.html.</summary>
public sealed class RestfulBookerClient : IDisposable
{
    private readonly HttpClient _http;

    /// <param name="baseAddress">Root of the API.</param>
    /// <param name="interceptor">Optional handler placed in front of the network, e.g. to inject faults.</param>
    public RestfulBookerClient(Uri baseAddress, DelegatingHandler? interceptor = null)
    {
        // Cookies are set per request (token auth), so the handler must not manage them.
        HttpMessageHandler handler = new SocketsHttpHandler { UseCookies = false, PooledConnectionLifetime = TimeSpan.FromMinutes(2) };
        if (interceptor is not null)
        {
            interceptor.InnerHandler = handler;
            handler = interceptor;
        }

        _http = new HttpClient(handler) { BaseAddress = baseAddress, Timeout = TimeSpan.FromSeconds(60) };
    }

    public Task<ApiResponse> PingAsync(CancellationToken ct = default) =>
        SendAsync(HttpMethod.Get, "ping", content: null, accept: null, RequestAuth.None, ct);

    public Task<ApiResponse> CreateTokenAsync(Credentials credentials, CancellationToken ct = default) =>
        SendAsync(HttpMethod.Post, "auth", JsonContent(credentials), MediaTypes.Json, RequestAuth.None, ct);

    public async Task<string> GetTokenAsync(Credentials credentials, CancellationToken ct = default)
    {
        var response = await CreateTokenAsync(credentials, ct).ConfigureAwait(false);
        return response.As<AuthResponse>().Token
            ?? throw new InvalidOperationException($"No token returned: {response}");
    }

    public Task<ApiResponse> GetBookingIdsAsync(BookingFilter? filter = null, CancellationToken ct = default) =>
        SendAsync(HttpMethod.Get, "booking" + QueryString(filter), content: null, MediaTypes.Json, RequestAuth.None, ct);

    public Task<ApiResponse> GetBookingAsync(int id, string accept = MediaTypes.Json, CancellationToken ct = default) =>
        GetBookingAsync(id.ToString(System.Globalization.CultureInfo.InvariantCulture), accept, ct);

    public Task<ApiResponse> GetBookingAsync(string id, string accept = MediaTypes.Json, CancellationToken ct = default) =>
        SendAsync(HttpMethod.Get, $"booking/{Uri.EscapeDataString(id)}", content: null, accept, RequestAuth.None, ct);

    public Task<ApiResponse> CreateBookingAsync(Booking booking, CancellationToken ct = default) =>
        SendAsync(HttpMethod.Post, "booking", JsonContent(booking), MediaTypes.Json, RequestAuth.None, ct);

    public async Task<CreatedBooking> CreateBookingOrThrowAsync(Booking booking, CancellationToken ct = default)
    {
        var response = await CreateBookingAsync(booking, ct).ConfigureAwait(false);
        if (!response.IsOk())
        {
            throw new InvalidOperationException($"Could not create a booking: {response}");
        }

        return response.As<CreatedBooking>();
    }

    public Task<ApiResponse> UpdateBookingAsync(int id, Booking booking, RequestAuth auth, CancellationToken ct = default) =>
        SendAsync(HttpMethod.Put, $"booking/{id}", JsonContent(booking), MediaTypes.Json, auth, ct);

    /// <summary>PATCH with any object: only the properties it holds are sent.</summary>
    public Task<ApiResponse> PartialUpdateBookingAsync(int id, object changes, RequestAuth auth, CancellationToken ct = default) =>
        SendAsync(HttpMethod.Patch, $"booking/{id}", JsonContent(changes), MediaTypes.Json, auth, ct);

    public Task<ApiResponse> DeleteBookingAsync(int id, RequestAuth auth, CancellationToken ct = default) =>
        SendAsync(HttpMethod.Delete, $"booking/{id}", content: null, accept: null, auth, ct);

    /// <summary>
    /// Escape hatch for content types and payloads the typed methods do not cover.
    /// <paramref name="contentType"/> is sent exactly as given (no charset is added).
    /// </summary>
    public Task<ApiResponse> SendRawAsync(
        HttpMethod method, string path, string? body, string? contentType, string? accept,
        RequestAuth? auth = null, CancellationToken ct = default)
    {
        HttpContent? content = null;
        if (body is not null)
        {
            content = new StringContent(body, Encoding.UTF8);
            content.Headers.ContentType = MediaTypeHeaderValue.Parse(contentType ?? MediaTypes.Json);
        }

        return SendAsync(method, path, content, accept, auth ?? RequestAuth.None, ct);
    }

    public void Dispose() => _http.Dispose();

    private async Task<ApiResponse> SendAsync(
        HttpMethod method, string path, HttpContent? content, string? accept, RequestAuth auth, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(method, path) { Content = content };
        if (accept is not null)
        {
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue(accept));
        }

        auth.Apply(request);
        using var response = await _http.SendAsync(request, ct).ConfigureAwait(false);
        return await ApiResponse.ReadAsync(response, ct).ConfigureAwait(false);
    }

    private static StringContent JsonContent(object value) =>
        new(JsonSerializer.Serialize(value, value.GetType(), Json.Strict), Encoding.UTF8, MediaTypes.Json);

    private static string QueryString(BookingFilter? filter)
    {
        if (filter is null)
        {
            return string.Empty;
        }

        var pairs = new (string Name, string? Value)[]
            {
                ("firstname", filter.Firstname), ("lastname", filter.Lastname),
                ("checkin", filter.Checkin), ("checkout", filter.Checkout),
            }
            .Where(p => p.Value is not null)
            .Select(p => $"{p.Name}={Uri.EscapeDataString(p.Value!)}");

        var query = string.Join('&', pairs);
        return query.Length == 0 ? string.Empty : "?" + query;
    }
}

public static class ApiResponseExtensions
{
    public static bool IsOk(this ApiResponse response) => response.StatusCode == System.Net.HttpStatusCode.OK;
}
