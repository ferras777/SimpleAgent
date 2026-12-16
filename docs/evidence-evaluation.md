# Two-document evaluation for v2.105.0

[Release criteria](evaluation.md#proposed-v300-release-criteria) · [Case keys](../build/AutonomousPilot/EvidenceSuite.cs) · [Scoring code](../build/release_evaluation.py)

## Frozen protocol

Use the same v2.105.0 build and `gpt-5.4-mini` for two rounds. Each round visits 12 new file pairs.
For each pair run Single, Checked sequential and Checked parallel once, rotating the starting
mode by case. A transport cap of 10 requests per attempt and 360 per round limits the two rounds
to 720 requests. Include every attempt. Keep the case keys out of model requests.

The pairs cover two name intersections, two equality checks, two conflicts, two missing values
and four calculations, including two chains. Each input is a text file, workbook or two-page PDF.
Earlier release pairs are regression data. New pairs follow the same record format and cannot
measure general performance on unstructured documents.

| Route chosen before any reads | Cases |
| --- | --- |
| Single | auction, census, shipping, timetable |
| Checked sequential | meal, pavilion, seminar, bulbs |
| Checked parallel | relayteam, fleece, cable, canopy |

The projection reuses these preselected attempts. It adds zero requests and cannot qualify a
failed mode for release. Each mode must pass at least 11 of 12 cases in each round with complete
token usage. A completed answer that fails any check blocks release. Scoring checks the result,
both exact records in order, successful reads and any required calculator operations.
Reviews and exceptions count as incomplete. The default has separate quality and latency criteria.

## Reproduce

The rehearsal uses an offline transport. Choose a new output directory.

```powershell
dotnet run --project build/AutonomousPilot -c Release -- --check obj/evidence-check --evidence
python -m unittest discover -s build -p 'test_*.py'
```

Live runs require a separate budget. Replace `--check` with `--live` and use separate directories
on the same compiled build. Keep raw records local. Score both rounds together.

```powershell
python build/release_evaluation.py --evidence obj/evidence-one obj/evidence-two
```
