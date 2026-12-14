# От ручного цикла к Microsoft Agent Framework в SimpleAgent

[К README](../Readme.md) · [Ручная реализация перед переходом](https://github.com/ntulenev/SimpleAgent/blob/0aef3709a96963b9d8e771da6b57deba0724a9d6/src/SimpleAgent.Logic/AgentRunner.cs) · [Текущий AgentRunner](../src/SimpleAgent.Logic/AgentRunner.cs)

**Агент** получает задачу, выбирает следующий шаг с помощью модели и возвращает ответ.
**Харнес** — код вокруг модели, который решает, какие инструменты доступны, выполняет вызовы,
передаёт результаты обратно, следит за бюджетом и определяет, можно ли завершить задачу.

В SimpleAgent до версии 1.0 цикл целиком исполнял `AgentRunner`. Теперь `ChatClientAgent` из
Microsoft Agent Framework запускает задачу, а `FunctionInvokingChatClient` из Microsoft.Extensions.AI
ведёт диалог с вызовами функций. Правила работы с файлами, разрешения MCP, проверка доказательств
и формат ответа GAIA остались в проекте. Это разделение одинаково для CLI, SealBot и оценки GAIA.

## Один пример для обоих вариантов

У Марса два спутника. Сколько отпечатков нужно, если напечатать по 12 снимков каждого?
Чтобы увидеть весь путь без ключа API, запустите из корня репозитория на .NET 10.

```powershell
dotnet run --project src/SimpleAgent -c Release -- demo --plain
```

[Демонстрационный транспорт](../src/SimpleAgent/Demo/ReplayHandler.cs) воспроизводит два записанных
ответа модели. Калькулятор работает локально. Если передать ему другие данные или потерять идентификатор
вызова, транспорт отклонит второй запрос.

| Шаг | Что происходит | Что проверить в трассе |
| --- | --- | --- |
| 1 | Модель сообщает результат поиска и запрашивает умножение | Ответ `demo_search`, функция `calculator`, идентификатор `prints` |
| 2 | Код выполняет `multiply` с аргументами `2` и `12` | `Result  24` |
| 3 | Харнес отправляет результат с `call_id = prints` и `previous_response_id = demo_search` | `Model turn 2` |
| 4 | Модель формулирует ответ со ссылкой | `demo_answer`, `2 model turns`, `1 local call` |

Два идентификатора нужны по разным причинам. Ответ модели может содержать несколько вызовов.
`previous_response_id` выбирает ответ, а `call_id` связывает каждое значение с конкретным вызовом
внутри него. Если две функции вернули одинаковое число, сопоставлять их по тексту нельзя.

## Как написать цикл самостоятельно

Ниже сокращённый вариант на контрактах проекта. Он работает с задачей без вложений, внешних
функций и веб-доступа. Для простоты разрешим только вычисление, даже если модель предложит
другую операцию. `IModelClient` выполняет один обмен с провайдером. `ILocalTools` разбирает
аргументы, проверяет их и возвращает `ToolExecution`.

```csharp
using SimpleAgent.Abstractions;
using SimpleAgent.Logic;
using SimpleAgent.Models.Runs;
using SimpleAgent.Models.Tools;
using SimpleAgent.Models.Turns;

static async Task<RunResult> RunManuallyAsync(
    IModelClient model, ILocalTools tools, CancellationToken token)
{
    const int maxTurns = 3;
    var task = new AgentTask("Сколько будет 2 × 12?", web: false, attachment: null);
    var history = new List<ToolContinuation>();
    var allowance = new AttachmentAllowance();

    for (int remaining = maxTurns; remaining > 0; remaining--)
    {
        token.ThrowIfCancellationRequested();
        var turn = task.WithTurnBudget(remaining, history.Count, pendingChecks: 0);
        var response = await model.SendAsync(turn, history.LastOrDefault(), token);
        if (response.Calls.IsEmpty)
        {
            return new RunResult(response, history);
        }

        if (turn.IsFinalTurn)
        {
            break;
        }

        var outputs = new List<ToolExecution>();
        foreach (var call in response.Calls)
        {
            token.ThrowIfCancellationRequested();
            var result = call.Name == ToolNames.CALCULATOR && turn.OffersBuiltInTool(call.Name)
                ? await tools.ExecuteAsync(call, null, allowance, token)
                : ToolExecution.Failed(call, "Only the calculator is enabled.");
            outputs.Add(result);
        }

        history.Add(new ToolContinuation(response, outputs));
    }

    throw new TurnLimitExceededException(maxTurns);
}
```

Самый важный момент здесь — проверка `IsFinalTurn` **до** выполнения функций. Если модель
попросила записать отчёт на последнем ходу, операция изменила бы файл, а сообщить модели
об успехе было бы уже невозможно. `ToolContinuation` также проверяет, что на каждый запрос
пришёл ровно один результат. Ошибка аргументов считается результатом и даёт модели шанс исправиться.

Для полноценного агента потребуется добавить снимок доступных файлов, ограничение чтения,
восстановление после неудачного поиска, отмену ожидания пользователя и освобождение браузера.
Эти шаги можно проследить в [исходном цикле](https://github.com/ntulenev/SimpleAgent/blob/0aef3709a96963b9d8e771da6b57deba0724a9d6/src/SimpleAgent.Logic/AgentRunner.cs#L56-L125).

## Как сделать то же с готовым агентом

Для обычной функции удобно начать с `AIFunctionFactory.Create`. В примере `client` — настроенный
`IChatClient` провайдера с поддержкой вызова функций. Его жизненным циклом управляет вызывающий код.
Пакеты для этого примера — [Microsoft.Agents.AI 1.28.0](https://www.nuget.org/packages/Microsoft.Agents.AI/1.28.0)
и [Microsoft.Extensions.AI 10.11.0](https://www.nuget.org/packages/Microsoft.Extensions.AI/10.11.0).

```csharp
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

static async Task<string> RunWithFrameworkAsync(IChatClient client, CancellationToken token)
{
    var multiply = AIFunctionFactory.Create(
        (decimal left, decimal right) => left * right,
        name: "multiply",
        description: "Умножает два десятичных числа.");

    var agent = new ChatClientAgent(client,
        instructions: "Выполняй умножение через инструмент multiply.",
        name: "Calculator",
        tools: [multiply]);

    var session = await agent.CreateSessionAsync(cancellationToken: token);
    var response = await agent.RunAsync("Сколько будет 2 × 12?", session, cancellationToken: token);
    return response.Text;
}
```

Фабрика строит описание параметров из сигнатуры C#. Когда модель запрашивает `multiply`,
стандартный обработчик вызывает функцию, собирает результаты и продолжает диалог.
Для следующего вопроса в том же диалоге можно передать ту же `session`. Для независимого задания
создайте новую. Модель всё ещё выбирает, вызвать ли функцию. Если расчёт обязателен, проверяйте
факт вызова и его результат перед выдачей ответа.

Этот пример показывает стандартные настройки Microsoft. В нём нет нашего резерва последнего
хода, обработчика MCP и проверок GAIA. Подробнее о механизме — в документации Microsoft по
[вызову инструментов](https://learn.microsoft.com/dotnet/ai/conceptual/calling-tools)
и [слоям агента](https://learn.microsoft.com/en-us/agent-framework/agents/agent-pipeline).

## Как устроен SimpleAgent 1.0

В рабочем приложении один инструмент может иметь разную схему на разных ходах. Например,
после открытия архива появляется новый идентификатор документа. Схема должна разрешить его
со следующего запроса. Для этого мы сохранили [построитель схем](../src/SimpleAgent.OpenAI/Schemas/ToolSchemaMapper.cs)
и подключили свой адаптер к стандартному циклу.

```mermaid
sequenceDiagram
    participant H as AgentRunner
    participant A as ChatClientAgent
    participant F as FunctionInvokingChatClient
    participant C as RunChatClient
    participant R as RunContext
    participant T as RunFunction
    H->>A: RunAsync через OpenTelemetryAgent
    A->>F: Сообщение пользователя
    F->>C: GetResponseAsync
    C->>R: Подготовить ход и запросить модель
    R-->>C: demo_search, calculator, prints
    C-->>F: ChatResponse с FunctionCallContent
    F->>T: InvokeAsync
    T->>R: Проверить разрешение и вычислить 2 × 12
    R-->>T: ToolExecution
    T-->>F: FunctionResultContent с результатом 24
    F->>C: Результат и ConversationId
    C->>R: Записать продолжение и запросить модель
    R-->>C: demo_answer
    C-->>F: Ответ без функций
    F-->>A: Сообщения запуска
    A-->>H: AgentResponse
```

| Ответственность | В ручном цикле | В версии 1.0 |
| --- | --- | --- |
| Следующий запрос после функции | `for` и `foreach` в `AgentRunner` | `FunctionInvokingChatClient` с последовательным исполнением |
| Сеанс | История и переменные цикла | Отдельный запуск `ChatClientAgent` и [RunContext](../src/SimpleAgent.Logic/RunContext.cs) на задачу |
| Формат вызова | `FunctionCall` и список `ToolExecution` | [RunFunction](../src/SimpleAgent.Logic/RunFunction.cs) связывает `AIFunction` с исходным вызовом и возвращает `FunctionResultContent` |
| Продолжение | `ToolContinuation` передаётся вручную | [RunChatClient](../src/SimpleAgent.Logic/RunChatClient.cs) сверяет `ConversationId` и `call_id`, затем строит `ToolContinuation` |
| Права на инструменты | Проверки в диспетчере | Тот же [диспетчер](../src/SimpleAgent.Logic/RunToolDispatcher.cs) проверяет снимок хода и подключённый MCP-сервер |
| Протокол провайдера | HTTP, SSE, схема функций и цитаты | [ResponsesClient](../src/SimpleAgent.OpenAI/ResponsesClient.cs) сохраняет эти обязанности и передаёт поток событий интерфейсу |
| Наблюдаемость | События `IRunObserver` и запись JSONL | Те же события плюс `OpenTelemetryAgent` с источником `SimpleAgent` и отключённым сбором содержимого сообщений |

### Почему у цикла именно такие настройки

- **Единственный цикл функций.** В [AgentRunner](../src/SimpleAgent.Logic/AgentRunner.cs) стоит
  `UseProvidedChatClientAsIs = true`. Мы уже создали `FunctionInvokingChatClient` с нужными
  ограничениями. Повторно оборачивать его в стандартный обработчик не требуется.
- **Состояние на один запуск.** `AgentRunner` можно разделять через DI. У каждого вызова свой
  каталог, браузер, список `AdditionalTools` и история. Для продолжения разговора SealBot
  передаёт идентификатор последнего успешного ответа. Содержимое предыдущих файлов не копируется
  в общую память фреймворка. Адаптер передаёт только результаты текущей группы вызовов.
- **Порядок действий.** При `AllowConcurrentInvocation = false` выбор вложения и чтение файла
  выполняются по очереди. Оба используют один снимок прав. Выбранный файл станет активным
  на следующем ходу. Неизвестные имена идут в обработчик отказа. Модель не может
  зарегистрировать новый инструмент, назвав его в ответе.
- **Сохранение данных.** Аргументы попадают в адаптер в исходном виде, даже если JSON повреждён.
  В `RawRepresentation` результата функции хранится типизированный `ToolExecution` с проверками,
  изображениями и источниками. Финальное сообщение получает `RunResult` только после проверки
  доказательств, поэтому отказ этой проверки отражается в телеметрии как ошибка запуска.
  Для переноса сеанса между процессами понадобится отдельный формат хранения.
- **Лимиты и ошибки.** `MaximumIterationsPerRequest` ограничивает цикл библиотеки.
  `RunContext` дополнительно считает реальные запросы, включая повтор поиска и исправление
  ответа с непроверенными данными. `SimpleAgent__MaxTurns` по умолчанию равен 6.
  `MaximumConsecutiveErrorsPerRequest = 0` сразу передаёт неожиданное исключение вызывающему
  коду. Ожидаемые ошибки инструментов передаются модели как `ToolExecution.Failed`.
- **Телеметрия.** Чтобы получать трассировки в хосте с настроенным OpenTelemetry, подпишитесь
  на источник через `AddSource("SimpleAgent")`. Экспортёр в проекте не настроен.
  Трасса CLI и файлы JSONL независимы от этой настройки и могут содержать данные задачи.

### Как выбрать подход для следующего проекта

Для небольшой функции со стабильной сигнатурой начните с `AIFunctionFactory.Create` и
`ChatClientAgent`. Для общей диагностики или фильтрации вызовов подходят
[промежуточные обработчики Microsoft](https://learn.microsoft.com/en-us/agent-framework/agents/middleware/defining-middleware).
Если нужен особый протокол провайдера, динамические права или строгая проверка доказательств,
сохраните эти правила за явным интерфейсом и протестируйте его с фиксированными ответами.
Ручной цикл удобен для изучения протокола и для сценариев, где порядок каждого перехода задаёт приложение.

Цена адаптации в SimpleAgent — дополнительное преобразование сообщений и зависимость от пакетов
Microsoft. Для подключения другого протокола потребуется реализовать `IModelClient` и проверить поддержку
нужных возможностей, в том числе поиска, вложений и продолжения по идентификатору.
Сам переход на фреймворк ничего не говорит о точности ответов или расходе токенов.

## Как проверить изменения без API-ключа

```powershell
dotnet test tests/SimpleAgent.Tests -c Release --filter "Category=Logic|FullyQualifiedName~LongWorkflowTests"
```

- [AgentFrameworkTests](../tests/SimpleAgent.Tests/Logic/AgentFrameworkTests.cs) проверяет изоляцию двух
  запусков с одинаковыми ID, отказ при чужом результате, учёт повторного запроса, исключения и метки OpenTelemetry.
- [ToolDispatchTests](../tests/SimpleAgent.Tests/Logic/ToolDispatchTests.cs) проверяет запрет записи
  без разрешения, подмену имени внешней функции и выбор файла посреди группы вызовов.
- [LongWorkflowTests](../tests/SimpleAgent.Tests/Integration/LongWorkflowTests.cs) воспроизводит задачи
  на 11–14 ходов с реальными архивами, SQL, расчётами и проверкой финального ответа.
