using System.Text.Json;
using System.Text.Json.Serialization;

namespace RestfulBooker.Api.Client;

public static class Json
{
    /// <summary>
    /// Strict options: an unknown property in a response fails deserialization,
    /// so every typed read doubles as a contract check.
    /// </summary>
    public static readonly JsonSerializerOptions Strict = new(JsonSerializerDefaults.Web)
    {
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };
}
