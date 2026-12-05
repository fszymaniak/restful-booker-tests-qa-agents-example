using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace RestfulBooker.Tests.Common.Mutation;

/// <summary>A response as a mutant sees it: status, raw body and media type.</summary>
public sealed record MutantResponse(int Status, string Body, string? MediaType);

/// <summary>
/// One deliberate defect, injected into the responses the tests receive.
/// If the suite still passes while the mutant is active, the mutant "survived":
/// no test would notice that kind of bug.
/// </summary>
/// <param name="Id">Stable id, used in the RB_MUTANT environment variable and in reports.</param>
/// <param name="Suite">"api" or "ui": which test project the mutant targets.</param>
/// <param name="Description">The bug it simulates, in plain words.</param>
/// <param name="Methods">HTTP methods it applies to, e.g. "GET" or "PUT|PATCH|DELETE".</param>
/// <param name="PathPattern">Regex matched against the request path (no query string).</param>
/// <param name="Mutate">Returns the changed response, or null to leave this response alone.</param>
public sealed record Mutant(
    string Id,
    string Suite,
    string Description,
    string Methods,
    string PathPattern,
    Func<MutantResponse, MutantResponse?> Mutate)
{
    public bool Matches(string method, string path) =>
        Methods.Split('|').Contains(method, StringComparer.OrdinalIgnoreCase)
        && Regex.IsMatch(path, PathPattern, RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));

    public override string ToString() => $"{Id}: {Description}";

    /// <summary>Edits a JSON body; leaves non-JSON or failed responses untouched.</summary>
    internal static Func<MutantResponse, MutantResponse?> Json(Action<JsonNode> edit, int onlyStatus = 200) => response =>
    {
        if (response.Status != onlyStatus)
        {
            return null;
        }

        JsonNode? node;
        try
        {
            node = JsonNode.Parse(response.Body);
        }
        catch (System.Text.Json.JsonException)
        {
            return null;
        }

        if (node is null)
        {
            return null;
        }

        edit(node);
        return response with { Body = node.ToJsonString() };
    };

    /// <summary>Changes the status code (and optionally the body) of responses with a given status.</summary>
    internal static Func<MutantResponse, MutantResponse?> Status(int from, int to, string? body = null) => response =>
        response.Status == from ? response with { Status = to, Body = body ?? response.Body } : null;
}
