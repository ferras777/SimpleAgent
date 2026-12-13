using SimpleAgent.Models.Runs;

namespace SealBot.Answers;

/// <summary>A greeting or short holiday guide with optional festive suggestions.</summary>
/// <param name="Title">Occasion or greeting.</param>
/// <param name="Message">Greeting text or answer about the holiday.</param>
/// <param name="Ideas">Optional traditions, gifts or activities.</param>
internal sealed record HolidayGreeting(string Title, string Message, string[]? Ideas)
{
    internal bool IsValid => AnswerWidget.IsLabel(Title) && AnswerWidget.IsSingleLine(Message, MAX_MESSAGE)
        && (Ideas is null || Ideas.Length <= MAX_IDEAS && Ideas.All(AnswerWidget.IsLabel));

    internal IllustratedCard Create(DesktopTopic topic) =>
        new(topic, Title, (Ideas ?? []).Select(idea => new HolidayIdea(idea)), Message);

    private const int MAX_MESSAGE = 720;
    private const int MAX_IDEAS = 8;
}

/// <summary>One suggestion below a holiday message.</summary>
/// <param name="Text">A short idea in the user's language.</param>
internal sealed record HolidayIdea(string Text) : ICardRow
{
    public string CopyText => "✦ " + Text;
}
