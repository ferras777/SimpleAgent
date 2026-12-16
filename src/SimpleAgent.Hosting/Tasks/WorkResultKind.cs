using System.Text.Json.Serialization;

namespace SimpleAgent.Hosting;

/// <summary>Recognized answer shapes for checked document tasks.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<WorkResultKind>))]
internal enum WorkResultKind
{
    General,
    Name,
    Equality,
    Integer
}
