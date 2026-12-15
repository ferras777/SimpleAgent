# Wikidata lookups and relationships

[README](../../Readme.md) · [All examples](../agent-tools.md#tool-calls-in-action) · [GAIA setup](../gaia.md)

- [Resolve a film title before following its director](#resolve-a-film-title-before-following-its-director)
- [Follow two Wikidata relations in one call](#follow-two-wikidata-relations-in-one-call)
- [Follow an entity through Wikidata](#follow-an-entity-through-wikidata)

Run commands from the repository root after [setting your API key](../getting-started.md#ask-a-live-question).

## Resolve a film title before following its director

```powershell
dotnet run --project src/SimpleAgent -- ask "In which city was the director of the 1984 film Dune born? Return only the city name."
```

The first tool call received `Dune (1984 film)`. It used the title and year to select the film and read its director in the same call. The final lookup followed David Lynch’s *place of birth* to **Missoula**. The inspector shows the selected items, both relations and the source of each fact. [Director of Dune](https://www.wikidata.org/wiki/Q114819#P57) · [Birthplace of David Lynch](https://www.wikidata.org/wiki/Q2071#P19)

![Excerpt from the live console showing the 1984 Dune film resolved to Q114819, its director David Lynch, his birthplace Missoula and both Wikidata citations.](../entity-resolution.png)

| Same question, same model (`gpt-5.4-mini`) | Answer | Model turns | Reported Responses tokens | Observed tools |
| --- | --- | ---: | ---: | --- |
| Saved v0.30.0 run | Missoula | 2 | 17,859 | entity_lookup ×1 (invalid ID), hosted web_search ×2 |
| Single live run during v0.31.0 development | Missoula | 6 | 34,036 | entity_lookup ×4, entity_path ×1 |

Both runs passed the scorer on this locally authored question. The new run obtained both facts directly from Wikidata and used more tokens. After finding Lynch, the model searched his name and then submitted the display text `David Lynch (Q2071)` twice before using the bare ID. The release accepts that display format when the label and ID match the same candidate. That correction was verified offline. [Question and expected answer](../../examples/entity-lookup/metadata.jsonl)

**What happens without the year?** An offline console test supplies three Wikidata candidates for *Dune* in a fixed order, with the soundtrack first. For `Dune film`, both tools return the question “Which item did you mean — Dune (2021 film) or Dune (1984 film)?” and make zero property reads. The test uses fixed Wikidata responses and a scripted model reply. It runs without a key.

```powershell
dotnet test SimpleAgent.slnx -c Release --filter FullyQualifiedName~AsksWhichFilmTheUserMeansBeforeReadingAnyClaimsAsync
```

## Follow two Wikidata relations in one call

How many years apart were the chemistry prizes awarded to Marie Curie and her daughter? The question identifies the daughter by her relationship and the prize she received. In this live run the agent searched for Marie, selected `Q7186` and made one `entity_path` call. Wikidata returned both daughters. The inspector groups each person's awards under her own Q-ID and cites the property read.

```powershell
dotnet run --project src/SimpleAgent -- ask "How many years apart were the Nobel Prizes in Chemistry awarded to Marie Curie and her daughter? Return only the number of years."
```

![Live entity_path call showing both daughters, Marie’s chemistry prize in 1911, Irène’s in 1935, Ève’s separate award branch and the calculator result of 24.](../entity-path.png)

The arguments in the screenshot select Marie as the root, `child` as the first relation and `award_received` as the property to read on each child. With `include_root=true`, the tool also reads Marie’s own awards. The matching prize ID is `Q44585` on both Marie’s and Irène’s dated statements. The calculator subtracts **1935 − 1911 = 24 years**. Ellipses mark omitted rows. [Marie’s children](https://www.wikidata.org/wiki/Q7186#P40) · [Marie’s awards](https://www.wikidata.org/wiki/Q7186#P166) · [Irène’s awards](https://www.wikidata.org/wiki/Q7504#P166) · [Ève’s awards](https://www.wikidata.org/wiki/Q230068#P166)

**Limits.** Supply a starting Q-ID or a qualified name, two properties from the [existing catalog](#follow-an-entity-through-wikidata), and a boolean `include_root`. The two tools share eight Wikidata search or property-read attempts per task. Resolving a name uses one search attempt. The first hop, the optional separate root comparison and each intermediate item read consume one attempt each. Each property read uses up to two HTTP requests. A whole path shares one 15-second deadline. Up to twelve statements per property are shown, and at most three distinct intermediate items are expanded in their returned order. Repeated destinations are expanded once. A successful empty property is labeled `showing 0 of 0`. `Unread` gives the reason a visible branch could not be checked. The model receives the same evidence and URLs as the console. `--no-web` disables the tool.

### Comparison with v0.29.0

The final v0.30.0 batch used the same two locally authored questions, web access, `gpt-5.4-mini`, eight-turn limit per task and sixteen-request limit per batch as the saved live v0.29.0 baseline. Neither question names a tool. The official scorer accepted **2/2 on both versions**. [Questions and expected answers](../../examples/entity-lookup/metadata.jsonl)

| Task | Answer on both versions | Model turns, v0.29.0 → v0.30.0 | Responses tokens, v0.29.0 → v0.30.0 | Observed final v0.30.0 tools |
| --- | --- | ---: | ---: | --- |
| Birthplace of the director of *Dune* (1984) | Missoula | 5 → 2 | 28,835 → 17,859 | entity_lookup ×1 (invalid ID), hosted web_search ×2 |
| Years between the Curie chemistry prizes | 24 | 5 → 4 | 30,942 → 25,183 | entity_lookup ×1, entity_path ×1, calculator ×1 |

The final film run passed a title to a property lookup and recovered through hosted search. Its token count therefore measures that fallback. In an earlier live development run the path tool did traverse **Dune (Q114819) → director (P57) → David Lynch (Q2071) → place of birth (P19) → Missoula (Q189602)** in three turns. An offline console regression exercises that route with the shipped argument schema. During development an earlier Curie run returned 24 without verifying kinship, and a retry returned 8 after selecting Ève. The final interface gives the connecting relation and the requested property separate arguments and supports comparing the root in the same call.

To run the paired evaluation again, activate the [scoring environment](../gaia.md#evaluate-a-gaia-split) and choose unused output paths.

```powershell
$env:SimpleAgent__Model = "gpt-5.4-mini"
$env:SimpleAgent__MaxTurns = "8"
dotnet run --project src/SimpleAgent -- eval gaia --dataset examples/entity-lookup/metadata.jsonl --limit 2 --max-requests 16 --output path-answers.jsonl --report path-report.jsonl
```

## Follow an entity through Wikidata

Which city was the director of the 1984 film *Dune* born in? A search for the title and year finds both the film and its soundtrack. The inspector labels search results `Candidate`. A `Selected` row identifies the item the agent actually queried, and each `Relation` row shows the Wikidata property and the target it returned.

```powershell
dotnet run --project src/SimpleAgent -- ask "In which city was the director of the 1984 film Dune born? Return only the city name."
```

![Excerpts from two live runs showing the Dune film and soundtrack candidates, David Lynch’s place of birth, both Curie chemistry award years and the calculator result.](../entity-lookup.png)

In the first run, Wikidata's film description named David Lynch. The agent selected his filmmaker item (`Q2071`) and followed *place of birth* (`P19`) to **Missoula**. It did not issue a separate *director* (`P57`) lookup. In the second run it selected Marie Curie and Irène Joliot-Curie independently and read *award received* (`P166`) on each. The same chemistry prize (`Q44585`) carried different years on their statements. The calculator returned **1935 − 1911 = 24**. The family relationship was not independently checked in that run. Ellipses mark omitted console rows. [Film and filmmaker reference](https://www.oscars.org/governors-awards/2019/david-lynch) · [Curie family prize dates](https://www.nobelprize.org/uploads/sites/2/2025/05/Curie-Curie-1903-Radioaktiv-stralning.pdf#page=1)

Separate direct Wikidata checks confirmed that *director* on the film points to Lynch and *child* on Marie Curie includes Irène. Those checks are outside the model runs and the screenshot. [Film director statement](https://www.wikidata.org/wiki/Q114819#P57) · [Marie Curie’s children](https://www.wikidata.org/wiki/Q7186#P40)

**Tool contract.** Use `entity_lookup(entity="Dune 1984 film", property="search")` for up to six candidates. To follow a relation, supply the property and either a qualified name or the chosen Q-ID, for example `entity_lookup(entity="Q114819", property="director")`. With a name, the reader checks the English label or article title and the supplied type or year against up to six candidates. It follows the relation only for a unique confirmed match. Otherwise the inspector shows a `Clarify` row with the available candidates above it. The available properties are `director`, `place_of_birth`, `child`, `mother`, `father`, `spouse`, `award_received`, `author`, `country`, `occupation` and `instance_of`. Each property read cites the item and property and returns up to twelve non-deprecated item-valued statements. For a dated statement it includes point-in-time years (`P585`) when recorded at year precision or better.

The tool uses the public Wikidata Action API with a separate credential-free client. Each task allows eight lookup attempts, each with a 15-second deadline. A name search accepts up to 100 characters. An unknown item, an invalid property or a service error produces a recoverable tool error. `--no-web` disables the tool. [Wikidata data access](https://www.wikidata.org/wiki/Wikidata:Data_access)

### Comparison with v0.28.0

Both versions ran the same two locally authored GAIA-style questions with web access enabled, `gpt-5.4-mini`, up to eight model turns per task and sixteen OpenAI requests per batch. The questions name no tools. The official scorer accepted **2/2 answers on each version**. [Two-task dataset](../../examples/entity-lookup/metadata.jsonl)

| Task | Answer on both versions | v0.28.0 calls | v0.29.0 calls | Model turns, old → new | Responses tokens, old → new |
| --- | --- | --- | --- | ---: | ---: |
| Birthplace of the director of *Dune* (1984) | Missoula | web_search ×1 | entity_lookup ×5 | 1 → 5 | 10,419 → 28,835 |
| Years between the Curie chemistry prizes | 24 | web_search ×2 | entity_lookup ×6, calculator ×1 | 1 → 5 | 10,557 → 30,942 |

In each v0.29.0 run the model tried one property lookup with a name, received a request for a Q-ID and recovered. The new runs expose the selected IDs, properties and dates at the cost of more model turns and reported tokens. To reproduce the comparison, activate the [scoring environment](../gaia.md#evaluate-a-gaia-split) and choose unused output paths. The two-task file from v0.29.0 can also be passed by absolute path to the v0.28.0 checkout.

```powershell
$env:SimpleAgent__Model = "gpt-5.4-mini"
$env:SimpleAgent__MaxTurns = "8"
dotnet run --project src/SimpleAgent -- eval gaia --dataset examples/entity-lookup/metadata.jsonl --limit 2 --max-requests 16 --output entity-answers.jsonl --report entity-report.jsonl
```
