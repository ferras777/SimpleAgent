using System.Text.Json;
using SimpleAgent.Hosting;
using Xunit;

namespace SimpleAgent.Tests;

public sealed class WorkConstraintTests
{
    [Theory]
    [InlineData("Which candidate has valid training and a current permit? Give the name.", "Name", false)]
    [InlineData("Does the booked city match the final city? Give yes or no.", "Equality", false)]
    [InlineData("Does Pat qualify? Give yes or no.", "General", false)]
    [InlineData("What is the total? Give an integer or unknown.", "Integer", true)]
    public void ReadsOnlyExplicitAnswerConstraints(string question, string expected, bool unknown)
    {
        var item = TaskFor(question);
        var constraints = WorkConstraints.Read(item)!;
        Assert.Equal(expected, constraints.Result.ToString());
        Assert.Equal(unknown, constraints.AllowUnknown);
        Assert.Null(WorkConstraints.Read(item with { Validate = false }));
        Assert.Null(WorkConstraints.Read(item with { Web = true }));
        Assert.Null(WorkConstraints.Read(item with { ConnectorId = "remote" }));
    }

    [Fact]
    public void KeepsUnrelatedTermsOutOfBoundRequests()
    {
        var item = TaskFor("Which student has a valid licence and a private-award? Give the name.\nprivate-notes");
        string request = WorkFact.Question(item, "[file:a.txt] Read valid licence rows", "a.txt");
        Assert.Contains("\"Terms\":[\"valid\",\"licence\"]", request);
        Assert.DoesNotContain("private", request);
    }

    [Theory]
    [InlineData("Read confirmed returns", false)]
    [InlineData("Read confirmed monitor returns", true)]
    [InlineData("Read confirmed monitors", true)]
    public void PreservesRepeatedProductsAcrossReads(string instruction, bool valid)
    {
        var item = TaskFor("Count accepted monitors after deducting monitors with confirmed returns.");
        string plan = JsonSerializer.Serialize(new
        {
            steps = new[] { "[file:a.txt] Read accepted monitors", "[file:b.txt] " + instruction,
                "[calc:subtract F1.1 F2.1]", "Report" }
        });
        if (valid)
        {
            Assert.Equal(4, WorkPlanner.Parse(item, plan).Length);
            return;
        }
        var error = Assert.Throws<InvalidDataException>(() => WorkPlanner.Parse(item, plan));
        Assert.Equal(new WorkPlanIssue("read_subject", 2), WorkPlanIssue.From(error));
    }

    [Fact]
    public void RequiresTheIntermediateDividendWhenExplicit()
    {
        var item = TaskFor("Subtract one unit, then divide the remainder by the unit size.");
        const string plan = """
            {"steps":["[file:a.txt] Read","[file:b.txt] Read","[calc:subtract F1.1 F2.1]",
            "[calc:divide F1.1 F2.1]","Report"]}
            """;
        var error = Assert.Throws<InvalidDataException>(() => WorkPlanner.Parse(item, plan));
        Assert.Equal(new WorkPlanIssue("formula_dividend", 4), WorkPlanIssue.From(error));
        Assert.Equal(5, WorkPlanner.Parse(item, plan.Replace("divide F1", "divide F3")).Length);
    }

    private static WorkItem TaskFor(string goal) => new()
    {
        Name = "typed", Goal = goal, Model = "m", Provider = "local", Limits = new WorkOptions(),
        Files = [new("a.txt", "a"), new("b.txt", "b")], Validate = true
    };
}
