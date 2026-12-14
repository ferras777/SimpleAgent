using SimpleAgent.Models.Runs;

namespace SealBot.Answers;

/// <summary>One suggestion below a holiday message.</summary>
/// <param name="Text">A short idea in the user's language.</param>
internal sealed record HolidayIdea(string Text) : ICardRow
{
    public string CopyText => "✦ " + Text;
}
