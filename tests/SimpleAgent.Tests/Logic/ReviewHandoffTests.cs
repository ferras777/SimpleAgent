using System.Xml.Linq;
using SimpleAgent.Logic;
using SimpleAgent.Models.Runs;
using SimpleAgent.Models.Tools;
using SimpleAgent.Models.Turns;
using Xunit;

namespace SimpleAgent.Tests;

[Trait("Category", "Logic")]
public sealed class ReviewHandoffTests
{
    [Fact]
    public void RanksDistinctEvidenceByQuestionEvenWhenTheDraftIsWrong()
    {
        string padding = string.Concat(Enumerable.Repeat("🐟&<>", 8000));
        string original = padding + " Elm Quay 17 " + padding;
        var result = Draft(original, "41", original, "later", null);
        var visible = new Dictionary<int, string>();
        string payload = ReviewHandoff.Create("Elm Quay?", result, visible);
        Assert.Equal([3, 4, 2], visible.Keys);
        Assert.Contains("Elm Quay 17", visible[3]);
        Assert.DoesNotContain("excerpt", visible[3]);
        Assert.True(visible[3].Length < original.Length);
        Assert.True(payload.Length <= ReviewHandoff.LIMIT);
        var root = XElement.Parse($"<root>{payload}</root>");
        Assert.Equal("41", root.Element("draft")!.Value);
        var outputs = root.Descendants("output").Select(x => x.Value).ToArray();
        Assert.Equal(3, outputs.Length);
        Assert.Contains("Elm Quay 17", outputs[0]);
        Assert.Contains("excerpt", outputs[0]);
        Assert.Equal("later", outputs[1]);
        Assert.Equal("41", outputs[2]);
        Assert.DoesNotContain("failed", payload);
        Assert.Equal(original, result.Executions[0].Output);
    }

    [Fact]
    public void RetainsCompleteResultsThatFitTogether()
    {
        string large = new('x', 24000);
        string payload = ReviewHandoff.Create("Elm Quay?", Draft("short", large));
        Assert.Contains(large, payload);
        Assert.Contains("short", payload);
    }

    private static RunResult Draft(params string?[] values)
    {
        var calls = values.Select((_, index) =>
            new FunctionCall(new($"call{index}"), ToolNames.READ_FILE, "{}")).ToArray();
        var outputs = calls.Select((call, index) => values[index] is { } value
            ? ToolExecution.FromText(call, value) : ToolExecution.Failed(call, "failed"));
        return new RunResult(new ModelTurn(new("draft"), [], "41", [], 1),
            [new ToolContinuation(new ModelTurn(new("read"), calls, "", [], 1), outputs)]);
    }
}
