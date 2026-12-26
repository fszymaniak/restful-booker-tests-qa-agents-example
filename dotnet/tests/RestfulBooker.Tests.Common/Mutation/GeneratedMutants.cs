using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace RestfulBooker.Tests.Common.Mutation;

/// <summary>One API or /ui-api response captured during the baseline run (see <see cref="RecordingHandler"/>).</summary>
public sealed record RecordedResponse(string Method, string Path, int Status, string? MediaType, string Body);

/// <summary>
/// Mutants derived mechanically from recorded traffic, so nobody who knows the tests picks them.
/// For every (method, path template, status) seen in the baseline run, every JSON field gets every
/// operator that fits its type. The id is the whole recipe, e.g.
/// <c>gen GET /booking/{id} 200 $.bookingdates.checkin date+1</c>, so the test process can rebuild
/// the mutant from RB_MUTANT alone.
/// </summary>
public static class GeneratedMutants
{
    public const string Prefix = "gen";

    /// <summary>When set, the API suite records every response to this JSONL file (the UI suite: every /ui-api response the browser receives).</summary>
    public const string RecordVariable = "RB_RECORD";

    public static string? RecordingFile => Environment.GetEnvironmentVariable(RecordVariable) is { Length: > 0 } f ? f : null;

    /// <summary>Plausible wrong status for each status the API really returns.</summary>
    private static readonly Dictionary<int, int> StatusNeighbour = new()
    {
        [200] = 201, [201] = 200, [400] = 422, [401] = 403, [403] = 401,
        [404] = 400, [405] = 404, [409] = 400, [418] = 406, [500] = 503,
    };

    private static readonly Regex IsoDate = new(@"^\d{4}-\d{2}-\d{2}$", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));
    private static readonly Regex PathToken = new(@"\.([^.\[]+)|\[\*\]", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));

    public static bool IsGenerated(string id) => id.StartsWith(Prefix + " ", StringComparison.Ordinal);

    /// <summary>"value" keeps the response schema-valid; "shape" breaks the contract; "status" changes the code.</summary>
    public static string Category(string id)
    {
        var op = id[(id.LastIndexOf(' ') + 1)..];
        return op.StartsWith("status:", StringComparison.Ordinal) ? "status"
            : op == "drop" || op.StartsWith("media:", StringComparison.Ordinal) ? "shape"
            : "value";
    }

    /// <summary>Prefix of the paths the browser calls; a template that starts with it belongs to the UI suite.</summary>
    public const string UiPrefix = "/ui-api/";

    /// <summary>"ui" for /ui-api paths, "api" otherwise.</summary>
    public static string Suite(string template) => template.StartsWith(UiPrefix, StringComparison.Ordinal) ? "ui" : "api";

    /// <summary>
    /// API: every segment after the first becomes {id} (/booking/123 becomes /booking/{id}).
    /// UI: only numeric segments do, because /ui-api has named sub-resources (/ui-api/message/count, /ui-api/report/room/1).
    /// </summary>
    public static string Template(string path)
    {
        var segments = path.Split('/');
        return Suite(path) == "ui"
            ? string.Join('/', segments.Select(s => s.Length > 0 && s.All(char.IsAsciiDigit) ? "{id}" : s))
            : string.Join('/', segments.Select((s, i) => i >= 2 && s.Length > 0 ? "{id}" : s));
    }

    public static Mutant Parse(string id)
    {
        var parts = id.Split(' ');
        if (parts.Length != 6 || parts[0] != Prefix || !int.TryParse(parts[3], NumberStyles.None, CultureInfo.InvariantCulture, out var status))
        {
            throw new FormatException($"Not a generated mutant id: '{id}'.");
        }

        var (method, template, jsonPath, op) = (parts[1], parts[2], parts[4], parts[5]);
        var suite = Suite(template);
        var idPattern = suite == "ui" ? @"\d+" : "[^/]+";
        var pattern = "^" + string.Join('/', template.Split('/').Select(s => s == "{id}" ? idPattern : Regex.Escape(s))) + "$";
        var where = jsonPath == "-" ? string.Empty : $" {jsonPath}";
        return new Mutant(id, suite, $"{method} {template} ({status}):{where} {op}", method, pattern, Mutator(status, jsonPath, op));
    }

    public static IReadOnlyList<Mutant> FromRecording(IEnumerable<RecordedResponse> responses)
    {
        var ids = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var group in responses.GroupBy(r => (Method: r.Method.ToUpperInvariant(), Template: Template(r.Path), r.Status)))
        {
            var key = $"{Prefix} {group.Key.Method} {group.Key.Template} {group.Key.Status}";
            if (StatusNeighbour.TryGetValue(group.Key.Status, out var neighbour))
            {
                ids.Add($"{key} - status:{neighbour}");
            }

            foreach (var response in group)
            {
                if (response.Body.TrimStart().StartsWith('<'))
                {
                    continue; // XML and HTML bodies: only the status is mutated.
                }

                if (TryParseDocument(response.Body) is { } document)
                {
                    ids.Add($"{key} - media:text/plain");
                    foreach (var (path, op) in Sites(document, "$"))
                    {
                        ids.Add($"{key} {path} {op}");
                    }
                }
                else if (response.Body.Length > 0)
                {
                    ids.Add($"{key} - text+x");
                }
            }
        }

        return [.. ids.Select(Parse)];
    }

    private static JsonNode? TryParseDocument(string body)
    {
        try
        {
            return JsonNode.Parse(body) is JsonObject or JsonArray ? JsonNode.Parse(body) : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static IEnumerable<(string Path, string Op)> Sites(JsonNode node, string path)
    {
        switch (node)
        {
            case JsonObject obj:
                foreach (var (name, child) in obj)
                {
                    var childPath = $"{path}.{name}";
                    yield return (childPath, "drop");
                    if (child is not null)
                    {
                        foreach (var site in Sites(child, childPath))
                        {
                            yield return site;
                        }
                    }
                }

                break;
            case JsonArray array when array.Count > 0:
                foreach (var op in new[] { "first-dropped", "last-dropped", "emptied", "first-duplicated" })
                {
                    yield return (path, op);
                }

                foreach (var element in array.OfType<JsonNode>())
                {
                    foreach (var site in Sites(element, path + "[*]"))
                    {
                        yield return site;
                    }
                }

                break;
            case JsonValue value:
                var op2 = value.GetValueKind() switch
                {
                    JsonValueKind.String => IsoDate.IsMatch(value.GetValue<string>()) ? "date+1" : "str+x",
                    JsonValueKind.Number => "num+1",
                    JsonValueKind.True or JsonValueKind.False => "flip",
                    _ => null,
                };
                if (op2 is not null)
                {
                    yield return (path, op2);
                }

                break;
        }
    }

    private static Func<MutantResponse, MutantResponse?> Mutator(int status, string jsonPath, string op) => response =>
    {
        if (response.Status != status)
        {
            return null;
        }

        if (op.StartsWith("status:", StringComparison.Ordinal))
        {
            return response with { Status = int.Parse(op["status:".Length..], CultureInfo.InvariantCulture) };
        }

        if (op.StartsWith("media:", StringComparison.Ordinal))
        {
            return TryParseDocument(response.Body) is null ? null : response with { MediaType = op["media:".Length..] };
        }

        if (op == "text+x")
        {
            return TryParseDocument(response.Body) is null && !response.Body.TrimStart().StartsWith('<')
                ? response with { Body = response.Body + "x" }
                : null;
        }

        if (TryParseDocument(response.Body) is not { } root)
        {
            return null;
        }

        var segments = PathToken.Matches(jsonPath).Select(m => m.Groups[1].Success ? m.Groups[1].Value : "[*]").ToList();
        var arrayOp = op.Contains("dropped", StringComparison.Ordinal) || op is "emptied" or "first-duplicated";
        var changed = segments.Count == 0 || arrayOp
            ? EditArray(Resolve(root, segments), op)
            : segments[^1] == "[*]"
                ? EditElements(Resolve(root, segments[..^1]), op) // a value operator on the elements of an array, e.g. $.features[*] str+x
                : EditField(Resolve(root, segments[..^1]), segments[^1], op);
        return changed ? response with { Body = root.ToJsonString() } : null;
    };

    private static List<JsonNode> Resolve(JsonNode root, IEnumerable<string> segments)
    {
        List<JsonNode> nodes = [root];
        foreach (var segment in segments)
        {
            nodes = segment == "[*]"
                ? [.. nodes.OfType<JsonArray>().SelectMany(a => a.OfType<JsonNode>())]
                : [.. nodes.OfType<JsonObject>().Select(o => o[segment]).OfType<JsonNode>()];
        }

        return nodes;
    }

    private static bool EditField(List<JsonNode> parents, string name, string op)
    {
        var changed = false;
        foreach (var parent in parents.OfType<JsonObject>())
        {
            if (!parent.ContainsKey(name))
            {
                continue;
            }

            if (op == "drop")
            {
                changed |= parent.Remove(name);
                continue;
            }

            if (parent[name] is JsonValue value && Replacement(value, op) is { } replacement)
            {
                parent[name] = replacement;
                changed = true;
            }
        }

        return changed;
    }

    private static bool EditElements(List<JsonNode> nodes, string op)
    {
        var changed = false;
        foreach (var array in nodes.OfType<JsonArray>())
        {
            for (var i = 0; i < array.Count; i++)
            {
                if (array[i] is JsonValue value && Replacement(value, op) is { } replacement)
                {
                    array[i] = replacement;
                    changed = true;
                }
            }
        }

        return changed;
    }

    private static JsonNode? Replacement(JsonValue value, string op) =>
        (op, value.GetValueKind()) switch
        {
            ("str+x", JsonValueKind.String) => value.GetValue<string>() + "x",
            ("date+1", JsonValueKind.String) when DateOnly.TryParseExact(value.GetValue<string>(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)
                => d.AddDays(1).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            ("num+1", JsonValueKind.Number) when value.TryGetValue(out long l) => l + 1,
            ("num+1", JsonValueKind.Number) => value.GetValue<decimal>() + 1,
            ("flip", JsonValueKind.True) => false,
            ("flip", JsonValueKind.False) => true,
            _ => null,
        };

    private static bool EditArray(List<JsonNode> nodes, string op)
    {
        var changed = false;
        foreach (var array in nodes.OfType<JsonArray>().Where(a => a.Count > 0))
        {
            switch (op)
            {
                case "first-dropped": array.RemoveAt(0); break;
                case "last-dropped": array.RemoveAt(array.Count - 1); break;
                case "emptied": array.Clear(); break;
                case "first-duplicated": array.Add(array[0]?.DeepClone()); break;
                default: continue;
            }

            changed = true;
        }

        return changed;
    }
}
