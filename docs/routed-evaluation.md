# Real Adaptive execution on v2.117.0

**23 of 24 attempts passed** on 16 December 2026. All 23 completed answers were correct,
cited both exact records in order and passed every required calculator check. One answer
was rejected before publication. The two rounds met the [regression criteria](evaluation.md#measure-actual-adaptive-execution).

Single remains the default. These documents were already used in the
[v2.113.0 qualification run](qualification-evaluation.md). A v3.0.0 decision still needs
a fresh comparison on a frozen candidate under the [release criteria](evaluation.md#proposed-v300-release-criteria).

## Results

The [v2.117.0 build](https://github.com/ntulenev/SimpleAgent/tree/v2.117.0) ran
`gpt-5.4-mini` with the same 12 paired tasks in each round. Each attempt used the real
task engine with Adaptive enabled. Routing occurred before opening files or calling the
model. All 24 initial routes matched the frozen choices. No fallback occurred, so this
run gives no live estimate of how often fallback succeeds.

| Round | Strict passes | Calculator checks | HTTP requests | Tokens | Median elapsed |
| --- | ---: | ---: | ---: | ---: | ---: |
| 1 | 11/12 | 4/4 | 63 | 105,680 | 9.30 s |
| 2 | 12/12 | 4/4 | 66 | 111,924 | 8.16 s |

The transport counted **129 of 240 allowed requests** and reported complete usage of
**217,604 tokens**. No attempt needed more than eight requests. Medians include the failed
attempt. Both rounds replayed offline on the same build with identical scores, routes,
observations, request counts and token usage.

| Initial strategy | Cases in each round | Strict passes | Requests |
| --- | --- | ---: | ---: |
| Single | granary, auditorium, station, patron | 7/8 | 23 |
| Checked sequential | guides, ribbon, printing, soundcheck | 8/8 | 53 |
| Checked parallel | mural, aquarium, fellowship, vials | 8/8 | 53 |

Requests overlapped on five of eight parallel attempts. The strategies handled different
cases, so the table cannot rank their quality or efficiency. The previous projection used
131 requests for 24 strict passes by selecting from three independently executed modes.
The current runs exercised the chosen routes on a newer build.

## Rejected report and offline correction

In round one, `patron` asked for the sponsor named by two equally authoritative notices.
One listed Juniper and the other Willow. The model correctly recognized the conflict but
put the entire report in the scalar field and repeated both citations.

```json
{
  "result": "Result: ambiguous\nP4 | prize V | confirmed | Juniper\nC3 | prize V | confirmed | Willow",
  "first": "P4 | prize V | confirmed | Juniper",
  "second": "C3 | prize V | confirmed | Willow"
}
```

The structured decoder rejected the multiline value before evidence review. This happened
before the engine could trigger its evidence-based fallback. In round two the task passed.

The v2.117.1 decoder accepts this form only when the label matches the request, the value
is nonempty and the next two lines match both fields in order. The ordinary source checks
still apply. Tests reject a changed citation, reversed records, extra lines and a wrong
label. The offline correction does not change the live score.

An offline replay on v2.117.1 produced the expected conflict answer from the same three
recorded responses. Both exact lines appeared in the saved sources, including the signed
PDF page. The strict replay checker flagged the changed final state for `patron` as expected.
The other 23 observations were unchanged. No further live requests were made.

[Case definitions](../build/AutonomousPilot/QualificationSuite.cs) · [Scorer](../build/routed_evaluation.py) · [Regression tests](../tests/SimpleAgent.Tests/Evaluation/PilotRegressionTests.cs)
