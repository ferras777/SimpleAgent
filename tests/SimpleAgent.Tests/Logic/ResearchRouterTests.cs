using SimpleAgent.Hosting;
using SimpleAgent.Logic;
using SimpleAgent.Models.Documents;
using SimpleAgent.Models.Runs;
using Xunit;

namespace SimpleAgent.Tests;

[Trait("Category", "Logic")]
public sealed class ResearchRouterTests
{
    [Theory]
    [InlineData("Check this", 6, ResearchMode.Single)]
    [InlineData("Сверь расчёт", 4, ResearchMode.Workflow)]
    [InlineData("Verify totals", 3, ResearchMode.Single)]
    [InlineData("Independent review requested", 4, ResearchMode.Team)]
    [InlineData("Дай второе мнение", 2, ResearchMode.Single)]
    public void DecisionUsesOnlyTheQuestionAndAvailableCapacity(string prompt, int turns, ResearchMode expected)
    {
        var file = Attachment.FromUtf8("second opinion.txt", "independent review"u8);
        var task = new AgentTask(prompt, false, file);
        Assert.Equal(expected, ResearchRouter.Choose(task, ResearchMode.Auto, turns, true).Mode);
        Assert.Equal(ResearchMode.Single, ResearchRouter.Choose(task, ResearchMode.Single, turns, true).Mode);
    }

    [Fact]
    public void MultipleDocumentsRequestVerificationUnlessTheUserOverridesIt()
    {
        var first = Attachment.FromUtf8("first.txt", "A"u8);
        var second = Attachment.FromUtf8("second.txt", "B"u8);
        var task = AgentTask.ForChat("Combine", [first, second], null).WithMode(ResearchMode.Auto);
        Assert.Equal(ResearchMode.Workflow, ResearchRouter.Choose(task, ResearchMode.Auto, 6, true).Mode);
        Assert.Equal(ResearchMode.Auto, task.SelectFile(2).Mode);
    }

    [Fact]
    public void AutoIsExplicitAndExclusive()
    {
        Assert.True(Command.Parse(["ask", "--auto", "example"]).Auto);
        Assert.True(Command.Parse(["eval", "gaia", "--auto", "--dataset", "test.jsonl"]).Auto);
        Assert.Throws<ArgumentException>(() => Command.Parse(["ask", "--auto", "--team", "test"]));
        Assert.Throws<ArgumentException>(() => Command.Parse(["ask", "--auto", "--out", "a.md", "test"]));
        Assert.Throws<ArgumentException>(() =>
            Command.Parse(["eval", "gaia", "--auto", "--workflow", "--dataset", "a.jsonl"]));
    }
}
