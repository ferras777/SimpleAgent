using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.AI;
using SimpleAgent.Logic;
using SimpleAgent.Models.Runs;

namespace SimpleAgent.Hosting;

/// <summary>Validates strict JSON and checks literal evidence before publishing a replacement answer.</summary>
/// <param name="validateWidgets">Optional validation of desktop widget blocks against the rendering contracts.</param>
internal sealed class ReviewFormat(Func<string, string, bool>? validateWidgets = null) : IReviewFormat
{
    /// <inheritdoc/>
    public ChatResponseFormat Format => _format;

    /// <inheritdoc/>
    public ReviewDecision Read(string text, IReadOnlyDictionary<int, string> visible, AgentTask task)
    {
        ReviewPayload? payload;
        try
        {
            payload = JsonSerializer.Deserialize<ReviewPayload>(text, _json);
        }
        catch (JsonException)
        {
            return Invalid("Malformed decision.");
        }
        if (payload is null || string.IsNullOrWhiteSpace(payload.Reason)
            || payload.Evidence is null || payload.Evidence.Length > MAX_QUOTES)
        {
            return Invalid("Missing reason or invalid evidence list.");
        }
        foreach (var reference in payload.Evidence)
        {
            if (reference is null || string.IsNullOrWhiteSpace(reference.Quote)
                || !visible.TryGetValue(reference.Id, out string? output)
                || !output.Contains(reference.Quote, StringComparison.Ordinal))
            {
                return Invalid("Unverified evidence reference.");
            }
        }
        string? correction = payload.Correction?.Trim();
        var verdict = payload.Verdict switch
        {
            APPROVE when correction is null => ReviewVerdict.Approve,
            UNCERTAIN when correction is null => ReviewVerdict.Uncertain,
            CORRECT when !string.IsNullOrWhiteSpace(correction) && payload.Evidence.Length > 0
                => ReviewVerdict.Correct,
            _ => ReviewVerdict.Invalid
        };
        if (verdict == ReviewVerdict.Invalid)
        {
            return Invalid("Inconsistent decision.");
        }
        if (correction is not null && task.IsChat && validateWidgets?.Invoke(task.Question, correction) == false)
        {
            return Invalid("Invalid desktop widget.");
        }
        return new ReviewDecision(verdict, correction, payload.Reason, [.. payload.Evidence]);
    }

    private static ReviewDecision Invalid(string reason) => new(ReviewVerdict.Invalid, null, reason, []);

    private const int MAX_QUOTES = 8;
    private const string APPROVE = "approve";
    private const string CORRECT = "correct";
    private const string UNCERTAIN = "uncertain";
    private static readonly JsonSerializerOptions _json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        AllowDuplicateProperties = false,
        RespectRequiredConstructorParameters = true,
        RespectNullableAnnotations = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
    };
    private static readonly ChatResponseFormat _format = ChatResponseFormat.ForJsonSchema(
        JsonSerializer.SerializeToElement(new
        {
            type = "object",
            additionalProperties = false,
            required = new[] { "verdict", "correction", "reason", "evidence" },
            properties = new
            {
                verdict = new { type = "string", @enum = new[] { APPROVE, CORRECT, UNCERTAIN } },
                correction = new { type = new[] { "string", "null" } },
                reason = new { type = "string" },
                evidence = new
                {
                    type = "array",
                    maxItems = MAX_QUOTES,
                    items = new
                    {
                        type = "object",
                        additionalProperties = false,
                        required = new[] { "id", "quote" },
                        properties = new { id = new { type = "integer" }, quote = new { type = "string" } }
                    }
                }
            }
        }), "review_decision");
}
