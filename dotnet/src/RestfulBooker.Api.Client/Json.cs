using System.Text.Json;
using System.Text.Json.Serialization;

namespace RestfulBooker.Api.Client;

public static class Json
{
    /// <summary>
    /// Strict options, so every typed read doubles as a contract check:
    /// unknown properties, wrong letter case, numbers sent as strings and
    /// nulls in non-nullable properties all fail deserialization.
    /// Built from the general defaults on purpose: the web defaults allow
    /// case-insensitive names and numbers in strings.
    /// </summary>
    public static readonly JsonSerializerOptions Strict = new(JsonSerializerDefaults.General)
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = false,
        NumberHandling = JsonNumberHandling.Strict,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };
}
