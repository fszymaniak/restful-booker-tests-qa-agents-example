using System.Net;
using System.Net.Http.Headers;

namespace RestfulBooker.Tests.Common.Mutation;

/// <summary>Applies a mutant to the HTTP responses an <see cref="HttpClient"/> receives.</summary>
public sealed class MutationHandler(Mutant mutant) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var response = await base.SendAsync(request, cancellationToken).ConfigureAwait(false);
        if (!mutant.Matches(request.Method.Method, request.RequestUri!.AbsolutePath))
        {
            return response;
        }

        var original = new MutantResponse(
            (int)response.StatusCode,
            await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false),
            response.Content.Headers.ContentType?.MediaType);
        var mutated = mutant.Mutate(original) ?? original;

        var content = new StringContent(mutated.Body);
        content.Headers.ContentType = mutated.MediaType is null ? null : new MediaTypeHeaderValue(mutated.MediaType);
        var result = new HttpResponseMessage((HttpStatusCode)mutated.Status) { Content = content, RequestMessage = request };
        response.Dispose();
        return result;
    }
}
