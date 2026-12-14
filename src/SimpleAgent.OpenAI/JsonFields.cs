using System.Text.Json;
using SimpleAgent.Models.Turns;

namespace SimpleAgent.OpenAI;

/// <summary>Checks required string fields at the Responses protocol boundary.</summary>
internal static class JsonFields
{
    internal static string Required(this JsonElement element, string property) =>
        element.GetProperty(property).GetString() ?? throw new InvalidDataException($"Missing {property}.");
}
