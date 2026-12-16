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

    [Theory]
    [InlineData("Count accepted monitors after deducting monitors with confirmed returns. Give an integer.",
        "C3 | keyboard | confirmed | 14", "C4 | monitor | confirmed | 27")]
    [InlineData("Read the available copper and the standard spool. Give an integer.",
        "S7 | copper | compact | 20", "S8 | copper | standard | 25")]
    [InlineData("How many grade A pears were packed? Give an integer.",
        "A2 | pears B | packed | 15", "A3 | pears A | packed | 20")]
    public void ChecksTheActualOperandAgainstOtherObservedRecords(string question, string wrong, string correct)
    {
        var source = new WorkSource("S1.1", "read_file", "a.txt", $"{wrong}\n{correct}", "", true);
        var item = TaskFor(question) with
        {
            Evidence = [new WorkEvidence
            {
                Step = 1, Sources = [source], Facts = [new("F1.1", source.Id, wrong), new("F1.2", source.Id, correct)]
            }]
        };
        var calculation = new WorkFormula(SimpleAgent.Models.Tools.ArithmeticOperation.Add, "F1.1", "F2.1");
        Assert.False(calculation.MatchesMeasures(item));
        Assert.True((calculation with { Left = "F1.2" }).MatchesMeasures(item));
    }

    private static WorkItem TaskFor(string goal) => new()
    {
        Name = "typed", Goal = goal, Model = "m", Provider = "local", Limits = new WorkOptions(),
        Files = [new("a.txt", "a"), new("b.txt", "b")], Validate = true
    };
}
