using System.Text;
using System.Text.Json;
using SimpleAgent.Hosting;
using SimpleAgent.Logic;
using SimpleAgent.Terminal;

namespace SimpleAgent.Evaluation;

/// <summary>Supplies one prediction and label exclusively to the scorer.</summary>
/// <param name="Answer">The model prediction.</param>
/// <param name="Expected">The validation answer.</param>
internal sealed record ScoredAnswer(string Answer, string Expected);
