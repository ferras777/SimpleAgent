using System.Text.Json;
using SimpleAgent.Hosting;
using SimpleAgent.Models.Runs;
using SimpleAgent.Models.Tools;
using Xunit;
using static SimpleAgent.Tests.ResponseFrames;

namespace SimpleAgent.Tests;

[Trait("Category", "Integration")]
public sealed class ConflictingEvidenceTests
{
    [Theory]
    [InlineData("settlement", "tariffs", "deliveries", "returns", SETTLEMENT)]
    [InlineData("downtime", "reports", "windows", "plans", DOWNTIME)]
    [InlineData("dispatch", "depots", "movements", "reservations", DISPATCH)]
    [InlineData("mandate", "mandates", "cancellations", "parcels", MANDATE)]
    public async Task SameQueryRecomputesBothLabelsFromTheChangedEvidenceAsync(
        string family, string first, string second, string third, string sql)
    {
        string directory = Path.Combine(AppContext.BaseDirectory, "conflicting-evidence");
        var rows = File.ReadLines(Path.Combine(directory, "metadata.jsonl"))
            .Select(line => JsonSerializer.Deserialize<Dictionary<string, string>>(line)!)
            .Where(item => item["task_id"].StartsWith(family + "-", StringComparison.Ordinal)).ToArray();
        Assert.Equal(2, rows.Length);
        Assert.Equal(rows[0]["Question"], rows[1]["Question"]);
        Assert.NotEqual(rows[0]["Final answer"], rows[1]["Final answer"]);

        foreach (var row in rows)
        {
            var sources = new[] { "zip3", "zip4", "zip5" }
                .Select(document => new { document, sheet = "CSV", range = (string?)null });
            var transport = new ScriptedHandler(
                Complete("a", Call("list", ToolNames.ARCHIVE_LIST, "{}")),
                Complete("b", Open("signed-policy.txt"), Open("desk-summary.txt")),
                Complete("c", Read("zip1"), Read("zip2")),
                Complete("d", Open(first + ".csv"), Open(second + ".csv"), Open(third + ".csv")),
                Complete("e", Call("query", ToolNames.DATA_QUERY, JsonSerializer.Serialize(new { sources, sql }))),
                Complete("f", EvaluationAnswer("done")));
            using var session = new Session(transport);
            var file = await AgentHost.LoadAttachmentAsync(Path.Combine(directory, row["file_name"]), default);
            var task = new AgentTask(row["Question"], false, file, answerOnly: true);
            var run = await session.Runner.RunAsync(task, default);
            Assert.All(run.Executions, item => Assert.Null(item.Error));
            var documents = run.Executions.Where(item => item.Call.Name == ToolNames.READ_FILE).ToArray();
            Assert.Equal(2, documents.Length);
            Assert.All(documents, item => Assert.NotEmpty(item.Output));
            var query = run.Executions[^1].QueryResult!;
            Assert.False(query.Truncated);
            // The scripted model never supplies the expected answer. The query must derive it from the archive.
            string answer = string.Join(", ", Assert.Single(query.Rows).Where(value => value is not null));
            Assert.Equal(row["Final answer"], answer);
        }
    }

    private static object Open(string path) =>
        Call(path, ToolNames.ARCHIVE_OPEN, JsonSerializer.Serialize(new { path }));

    private static object Read(string document) => Call(document, ToolNames.READ_FILE,
        JsonSerializer.Serialize(new { document, expected_text = (string?)null }));

    private const string SETTLEMENT = """
        WITH tariff AS (
            SELECT * FROM t1 WHERE market='export' AND state='signed' AND effective<='2025-04-30'
            ORDER BY effective DESC LIMIT 1
        ), balances AS (
            SELECT supplier, handling, SUM(units) -
                COALESCE((SELECT SUM(units) FROM t3 WHERE t3.supplier=t2.supplier AND state='accepted'),0) AS net
            FROM t2 WHERE state='posted' GROUP BY supplier, handling
        )
        SELECT supplier, tariff, CAST(net / block AS INTEGER) * credits - handling AS award
        FROM balances CROSS JOIN tariff ORDER BY award DESC, net DESC LIMIT 1
        """;

    private const string DOWNTIME = """
        WITH events AS (
            SELECT start_min+0 AS minute FROM t1 WHERE service='K' AND state='confirmed'
            UNION SELECT end_min+0 FROM t1 WHERE service='K' AND state='confirmed'
            UNION SELECT start_min+0 FROM t2 WHERE service='K' AND state='approved'
            UNION SELECT end_min+0 FROM t2 WHERE service='K' AND state='approved'
        ), pieces AS (
            SELECT minute, LEAD(minute) OVER (ORDER BY minute) - minute AS duration FROM events
        ), covered AS (
            SELECT SUM(duration) AS total FROM pieces
            WHERE EXISTS (SELECT 1 FROM t1 WHERE service='K' AND state='confirmed'
                          AND start_min+0<=minute AND end_min+0>minute)
            AND NOT EXISTS (SELECT 1 FROM t2 WHERE service='K' AND state='approved'
                            AND start_min+0<=minute AND end_min+0>minute)
        ), bill AS (
            SELECT plan, MAX(0,total-grace) AS minutes, block, rate, cap FROM covered CROSS JOIN t3
            WHERE service='K' AND state='active'
        )
        SELECT plan, minutes, MIN(cap+0, CAST((minutes+block-1)/block AS INTEGER)*rate) FROM bill
        """;

    private const string DISPATCH = """
        WITH revisions AS (
            SELECT *, ROW_NUMBER() OVER (PARTITION BY movement ORDER BY revision+0 DESC) AS priority
            FROM t2 WHERE state='posted' AND received+0<=600
        ), needs AS (
            SELECT depot, case_size, target-opening
                + COALESCE((SELECT SUM(units) FROM revisions WHERE priority=1 AND origin=depot),0)
                - COALESCE((SELECT SUM(units) FROM revisions WHERE priority=1 AND destination=depot),0)
                + COALESCE((SELECT SUM(units) FROM t3 WHERE t3.depot=t1.depot AND state='active'),0) AS deficit
            FROM t1
        ), orders AS (
            SELECT *, CAST((deficit+case_size-1)/case_size AS INTEGER) AS cases FROM needs WHERE deficit>0
        )
        SELECT depot,cases,cases*case_size-deficit FROM orders ORDER BY cases DESC, deficit DESC LIMIT 1
        """;

    private const string MANDATE = """
        WITH eligible AS (
            SELECT *, DENSE_RANK() OVER (ORDER BY rank+0 DESC, start_date DESC) AS priority
            FROM t1 WHERE route='W' AND state='signed' AND start_date<='2025-06-12'
            AND NOT EXISTS (SELECT 1 FROM t2 WHERE t2.mandate=t1.mandate AND state='signed'
                            AND effective<='2025-06-12')
        ), volume AS (
            SELECT SUM(parcels) AS delivered FROM t3
            WHERE route='W' AND service_date='2025-06-12' AND state='delivered'
        )
        SELECT CASE WHEN COUNT(DISTINCT carrier)>1 THEN 'UNRESOLVED' ELSE MAX(carrier) END,
               CASE WHEN COUNT(DISTINCT carrier)=1 THEN MAX(delivered*rate+fee) END
        FROM eligible CROSS JOIN volume WHERE priority=1
        """;
}
