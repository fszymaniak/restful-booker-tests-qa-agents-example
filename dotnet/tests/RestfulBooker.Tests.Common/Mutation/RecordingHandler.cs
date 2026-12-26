using System.Text.Json;

namespace RestfulBooker.Tests.Common.Mutation;

/// <summary>Appends every response an <see cref="HttpClient"/> receives to a JSONL file, as input for <see cref="GeneratedMutants"/>.</summary>
public sealed class RecordingHandler(string file) : DelegatingHandler
{
    private static readonly Lock Gate = new();

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var response = await base.SendAsync(request, cancellationToken).ConfigureAwait(false);

        // ReadAsStringAsync buffers the content, so the test can still read it afterwards.
        var body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        Append(file, new RecordedResponse(
            request.Method.Method, request.RequestUri!.AbsolutePath, (int)response.StatusCode, response.Content.Headers.ContentType?.MediaType, body));
        return response;
    }

    /// <summary>Appends one response to the recording; also used by the UI suite, which records in the browser.</summary>
    public static void Append(string file, RecordedResponse response)
    {
        var line = JsonSerializer.Serialize(response);
        lock (Gate)
        {
            File.AppendAllText(file, line + "\n");
        }
    }
}
