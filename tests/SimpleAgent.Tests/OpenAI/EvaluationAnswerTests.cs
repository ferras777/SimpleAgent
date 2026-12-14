using Microsoft.Extensions.Options;
using SimpleAgent.Models.Runs;
using SimpleAgent.Models.Tools;
using SimpleAgent.OpenAI;
using Xunit;
using static SimpleAgent.Tests.ResponseFrames;

namespace SimpleAgent.Tests;

[Trait("Category", "OpenAI")]
public sealed class EvaluationAnswerTests
{
    [Fact]
    public async Task OnlyTheReservedEvaluationTurnUsesASingleFormattedAnswerAsync()
    {
        var transport = new ScriptedHandler(
            Complete("a", Call("calc", ToolNames.CALCULATOR, """{"operation":"divide","left":1,"right":2}""")),
            Complete("b", EvaluationAnswer("A, 0.50")),
            Complete("c", Message("Plain answer")));
        using var session = new Session(transport, maxTurns: 2);
        var task = new AgentTask("Return id and ratio.", false, null, answerOnly: true);
        var result = await session.Runner.RunAsync(task, default);
        Assert.False(transport.Requests[0].TryGetProperty("text", out _));
        var last = transport.Requests[1];
        var format = last.GetProperty("text").GetProperty("format");
        Assert.Equal("json_schema", format.GetProperty("type").GetString());
        Assert.True(format.GetProperty("strict").GetBoolean());
        var schema = format.GetProperty("schema");
        Assert.False(schema.GetProperty("additionalProperties").GetBoolean());
        Assert.Equal("answer", Assert.Single(schema.GetProperty("required").EnumerateArray()).GetString());
        Assert.Equal("none", last.GetProperty("tool_choice").GetString());
        Assert.Equal("A, 0.50", result.Answer);
        Assert.Equal(14L, result.Tokens);
        Assert.Equal(0.5m, Assert.Single(result.Executions).Calculation!.Value);
        var fresh = await session.Runner.RunAsync(task, default);
        Assert.Equal("Plain answer", fresh.Answer);
    }

    [Theory]
    [InlineData("call calculator")]
    [InlineData("""{"answer":42}""")]
    [InlineData("""{"answer":"  "}""")]
    [InlineData("""{"answer":"42","work":"extra"}""")]
    [InlineData("""{"answer":"1","answer":"2"}""")]
    public async Task RejectsMalformedPredictionsWithoutInterpretingThemAsToolCallsAsync(string text)
    {
        var transport = new ScriptedHandler(Complete("a", Message(text)));
        using var session = new Session(transport, maxTurns: 1);
        var task = new AgentTask("Answer", false, null, answerOnly: true);
        await Assert.ThrowsAsync<InvalidDataException>(() => session.Runner.RunAsync(task, default));
        Assert.Single(transport.Requests);
    }

    [Theory]
    [InlineData("gpt-5.4-mini", false)]
    [InlineData("other-model", true)]
    public async Task OrdinaryAnswersAndOtherModelsRetainTheirOwnFormatsAsync(string model, bool evaluation)
    {
        const string text = """{"answer":"raw"}""";
        var transport = new ScriptedHandler(Complete("a", Message(text)));
        using var http = new HttpClient(transport);
        var options = Options.Create(new OpenAiOptions { ApiKey = "fixture", Model = model });
        var client = new ResponsesClient(http, options, new DiagnosticEvents());
        var task = new AgentTask("Answer", false, null, answerOnly: evaluation).WithRemainingTurns(1);
        var response = await client.SendAsync(task, null, default);
        Assert.Equal(text, response.Answer);
        Assert.False(Assert.Single(transport.Requests).TryGetProperty("text", out _));
    }

    [Fact]
    public async Task RejectsMultipleAnswersAndPreservesProviderRefusalsAsync()
    {
        var refusal = new { type = "message", content = new[] { new { type = "refusal", refusal = "Declined" } } };
        var transport = new ScriptedHandler(Complete("a", EvaluationAnswer("A"), EvaluationAnswer("B")),
            Complete("b", refusal));
        using var session = new Session(transport, maxTurns: 1);
        var task = new AgentTask("Answer", false, null, answerOnly: true);
        await Assert.ThrowsAsync<InvalidDataException>(() => session.Runner.RunAsync(task, default));
        Assert.Equal("Declined", (await session.Runner.RunAsync(task, default)).Answer);
    }
}
