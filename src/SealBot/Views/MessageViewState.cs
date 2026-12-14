using System.Runtime.CompilerServices;
using System.Windows.Controls;
using System.Windows.Documents;
using SealBot.Answers;

namespace SealBot;

/// <summary>Keeps selections and checklist progress across recycling without retaining the visual tree.</summary>
internal sealed class MessageViewState
{
    internal static MessageViewState For(ChatMessage message) =>
        _states.GetValue(message, static _ => new MessageViewState());

    internal void Restore(TextBox text)
    {
        text.Select(_start, _length);
        text.SelectionChanged += (_, _) => (_start, _length) = (text.SelectionStart, text.SelectionLength);
    }

    internal void Restore(RichTextBox text)
    {
        int index = 0;
        foreach (var block in text.Document.Blocks.OfType<BlockUIContainer>())
        {
            if (block.Child is ChecklistCard card)
            {
                if (index == _checklists.Count)
                {
                    _checklists.Add((ChecklistViewModel)card.DataContext);
                }
                else
                {
                    card.DataContext = _checklists[index];
                }
                index++;
            }
        }

        // FlowDocument positions include formatting boundaries and embedded widgets.
        var origin = text.Document.ContentStart;
        if (_length > 0 && origin.GetPositionAtOffset(_start) is { } start &&
            start.GetPositionAtOffset(_length) is { } end)
        {
            text.Selection.Select(start, end);
        }
        text.SelectionChanged += (_, _) =>
        {
            _start = origin.GetOffsetToPosition(text.Selection.Start);
            _length = text.Selection.Start.GetOffsetToPosition(text.Selection.End);
        };
    }

    internal bool Presented { get; set; }

    // Identity matters even when two turns have exactly the same question and answer.
    private static readonly ConditionalWeakTable<ChatMessage, MessageViewState> _states = new();
    private readonly List<ChecklistViewModel> _checklists = [];
    private int _start;
    private int _length;
}
