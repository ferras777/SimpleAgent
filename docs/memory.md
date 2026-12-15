# Local research memory

[README](../Readme.md) · [Storage](../src/SimpleAgent.Hosting/Memory/MemoryStore.cs) · [Tests](../tests/SimpleAgent.Tests/Integration/MemoryTests.cs)

Use a profile for facts or past experiences you want to carry across independent research tasks.
Only explicit commands write memory. A model cannot add, edit or delete notes. Management works offline.

```powershell
dotnet run --project src/SimpleAgent -- memory travel add fact "Berlin trips should start at Hauptbahnhof."
dotnet run --project src/SimpleAgent -- memory travel add episode "Berlin museum visits worked best before noon."
dotnet run --project src/SimpleAgent -- memory travel list
dotnet run --project src/SimpleAgent -- memory travel search museum
dotnet run --project src/SimpleAgent -- ask --memory travel --no-web "Suggest a Berlin itinerary."
# Replace 1 with the ID returned by add or list.
dotnet run --project src/SimpleAgent -- memory travel forget 1
```

Set `SimpleAgent__MemoryProfile=travel` before starting SealBot to recall the same notes. Without a profile
there is no database access. The CLI ignores this environment setting and requires an explicit `--memory`.
Demo, planning, replay and GAIA do not use research memory. Working state stays in the current run.
[Named conversations](running-tasks.md#named-sessions) and planning sessions have separate storage.

## Selection and privacy

Profile names are case-sensitive and use 1–64 ASCII letters, digits, underscores or hyphens. Each profile
holds up to 1,000 notes of at most 512 characters. Search matches literal substrings without regard to case.
Recall ranks notes by distinct shared words of at least three letters or digits, with newer entries first
on ties. Up to four matching notes accompany the first user question as untrusted JSON data.
This is lexical retrieval with no embedding service or additional inference.

The SQLite database is unencrypted under the current user's local application data directory at
`SimpleAgent/memory/notes-v1.sqlite`. Profiles organize notes within one OS account. They are not access
controls. Avoid secrets in command arguments or notes. A selected note is sent to the configured provider
and may remain in conversation history, recordings or backups after local deletion. Start a fresh conversation
to stop carrying earlier notes forward.
