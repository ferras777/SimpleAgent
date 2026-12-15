# Choosing a model provider

[README](../Readme.md) · [Evaluation](evaluation.md) · [Transport tests](../tests/SimpleAgent.Tests/OpenAI/ChatEndpointTests.cs)

The default uses OpenAI Responses with `OPENAI_API_KEY`. Set `SimpleAgent__ChatEndpoint` to select
Chat Completions for research, planning, SealBot and evaluation. Use a model with function calling.
The adapter passes tool declarations to the SDK and leaves execution, consent and budgets to HarnessAgent.

## Run locally

Start a compatible server with a tool-capable model already installed. In a fresh PowerShell session,
replace the model name with one available on your server. See [Ollama compatibility](https://docs.ollama.com/api/openai-compatibility).

```powershell
$env:SimpleAgent__ChatEndpoint = 'http://localhost:11434/v1/'
$env:SimpleAgent__Model = 'qwen3:8b'
dotnet run --project src/SimpleAgent -- ask --no-web "Use the calculator to multiply 18 by 37."
dotnet run --project src/SimpleAgent -- plan "Plan a weekend move."
```

## Use a hosted deployment

Choose a trusted HTTPS base URI ending in a slash. Omit the final `chat/completions` segment.
Use the deployment ID as the model for [Azure OpenAI v1](https://learn.microsoft.com/en-us/azure/ai-foundry/openai/api-version-lifecycle?tabs=key).
Supply the dedicated key through the environment or your secret manager. The chat adapter never
falls back to `OPENAI_API_KEY`. HTTP and absent credentials are accepted only on loopback.

```powershell
$env:SimpleAgent__ChatEndpoint = 'https://YOUR-RESOURCE.openai.azure.com/openai/v1/'
$env:SimpleAgent__Model = 'YOUR-DEPLOYMENT'
$env:SimpleAgent__ChatApiKey = $env:AZURE_OPENAI_API_KEY
dotnet run --project src/SimpleAgent -- ask --no-web "Calculate 14 times 23."
```

Unset all three variables or open a fresh shell to return to the default configuration.
Requests send questions, relevant attachment data and previous messages to the chosen server.
Use a fresh plan session name when changing providers to avoid sending stored history to a different server.

| Capability | Responses | Chat Completions |
| --- | --- | --- |
| Research history | Provider continuation | In-memory messages per conversation |
| Named research across processes | Response ID on disk | Unsupported, rejected before execution |
| Named plan | Local session file | Local session file |
| Hosted search, native citation events, audio transcription | Available | Disabled |
| Local tools, MCP and document readers | Available | Available with compatible tool calling |
| Image tool output | Responses input image | User image after correlated tool results, requires vision |
| Evaluation | Supports structured final answers on the default model | Text answer |

Transport tests exercise both endpoint shapes with scripted HTTP responses. They do not certify every
model's schema, role or vision support. Test your own deployment on the labeled examples before switching.
