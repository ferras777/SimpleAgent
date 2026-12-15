# Calculations, units and time zones

[README](../../Readme.md) · [All examples](../agent-tools.md#tool-calls-in-action) · [GAIA setup](../gaia.md)

- [Compare routes in miles and kilometres](#compare-routes-in-miles-and-kilometres)
- [Measure a night shift across a clock change](#measure-a-night-shift-across-a-clock-change)
- [Read a CSV and calculate a difference](#read-a-csv-and-calculate-a-difference)

Run commands from the repository root after [setting your API key](../getting-started.md#ask-a-live-question).

## Compare routes in miles and kilometres

```powershell
dotnet run --project src/SimpleAgent -- ask "The Ridge route is 3.2 miles and the Canal route is 5 km. Which route is shorter?" --no-web
```

The agent can call `unit_convert(value=3.2, from="mi", to="km")`. The two reference factors and the result appear in the inspector. Ridge is 5.1499008 km, so the 5 km Canal route is shorter. This example was verified through the console session with scripted model responses and the production tool. Run the same check offline with `dotnet test --filter FullyQualifiedName~ComparesRoutesUsingTheDeclaredUnitTool`. [NIST length conversion factors](https://www.nist.gov/pml/us-surveyfoot/revised-unit-conversion-factors)

```text
Unit rule  1 mi = 1609.344 m
Unit rule  1 km = 1000 m
Converted  3.2 mi → 5.1499008 km
```

| Quantity | Accepted symbols |
| --- | --- |
| Length | `mm`, `cm`, `m`, `km`, `in`, `ft`, `yd`, `mi` |
| Mass | `mg`, `g`, `kg`, `oz`, `lb` |
| Volume | `mL`, `L`, `US gal`, `imp gal` |
| Fixed duration | `s`, `min`, `h`, `d` |
| Area | `ft2`, `m2`, `ha`, `km2` |
| Speed | `m/s`, `km/h`, `mph` |
| Absolute temperature | `K`, `degC`, `degF` |

Symbols are case-sensitive. `US gal` denotes a US liquid gallon, `oz` an avoirdupois ounce of mass, and `d` a fixed 24-hour duration. Calendar intervals with time-zone changes use `date_math`. Temperature conversion applies both the scale and the zero point. For example, 32 °F is 0 °C. Incompatible dimensions, temperatures below absolute zero, unknown units and results outside the .NET decimal range return recoverable tool errors. The converter keeps exact intermediate factors and rounds once to a representable decimal, with midpoint ties going to even. [NIST temperature units](https://www.nist.gov/pml/owm/si-units-temperature)

## Measure a night shift across a clock change

```powershell
dotnet run --project src/SimpleAgent -- ask "According to the duty log, how many hours actually elapsed during the night shift?" --file examples/date-time/shift.txt --no-web
```

The log records 22:30 on March 30 and 04:30 on March 31 in Berlin. The clock advanced during the shift. The start was 21:30 UTC and the end was 02:30 UTC the next day, so the worker completed **5 hours**. The inspector shows the local times, both offsets, the UTC interval and the two durations from the same local `date_math` call.

![Live date_math call for the Berlin night shift showing UTC+01:00 at the start, UTC+02:00 at the end, six wall-clock hours and five elapsed hours.](../date-time-night-shift.png)

`date_math` also converts an instant between named zones. It uses the host's .NET time-zone rules for the given dates. Supply ISO local times to the minute or second and an IANA zone for each endpoint. A repeated local time needs an explicit matching offset. A skipped local time, unknown zone or end before the start returns a recoverable tool error. [Time arithmetic with named zones](https://learn.microsoft.com/en-us/dotnet/standard/datetime/use-time-zones-in-arithmetic)

### Comparison with v0.25.0

Each version ran both [locally authored tasks](../../examples/date-time/metadata.jsonl) once with the same attachments, `gpt-5.4-mini`, web access disabled, five model turns per task and ten requests per batch. The official GAIA scorer accepted **1/2 on v0.25.0** and **2/2 on v0.26.0** for these examples.

| Task | v0.25.0 answer | v0.26.0 answer | Turns, old → new | Responses tokens, old → new |
| --- | --- | --- | ---: | ---: |
| 09:00 New York meeting on March 18, 2024, in Berlin time | 14:00 | 14:00 | 2 → 3 | 1,932 → 3,502 |
| Berlin night shift across the spring clock change | 6 hours | 5 hours | 3 → 3 | 2,991 → 3,559 |

Both v0.26.0 runs read the attachment and executed `date_math` once. The baseline night-shift run called the arithmetic calculator. To repeat the evaluation with the [scoring environment](../gaia.md#evaluate-a-gaia-split) active, choose fresh output paths.

```powershell
$env:SimpleAgent__Model = "gpt-5.4-mini"
$env:SimpleAgent__MaxTurns = "5"
dotnet run --project src/SimpleAgent -- eval gaia --dataset examples/date-time/metadata.jsonl --limit 2 --max-requests 10 --no-web --output obj/time-answers.jsonl --report obj/time-report.jsonl
```

## Read a CSV and calculate a difference

```sh
dotnet run --project src/SimpleAgent -- ask --file examples/observations.csv --no-web "Read the CSV. Using the calculator, subtract North's accepted count from East's. Return the number only."
```

The `read_file` result shows 24 accepted observations for East and 18 for North. On the next turn, `calculator` receives the `subtract` operation with those two operands and returns **6**. [Sample CSV](../../examples/observations.csv)

![The file reader returns the station counts. The local calculator then receives subtract, 24 and 18, and returns 6.](../csv-calculator.png)

You can also ask a standalone arithmetic question.

```sh
dotnet run --project src/SimpleAgent -- ask --no-web "What is 17.5 percent of 240?"
```

The expected answer is **42**. The `Calculator` row below the answer shows whether the local tool ran. These are original, GAIA Level 1–style exercises in finding evidence and applying a small calculation. An official GAIA benchmark score has not been measured. [GAIA benchmark paper](https://arxiv.org/abs/2311.12983)
