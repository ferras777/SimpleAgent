using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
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

    internal void RestoreChecklists(IEnumerable<ChecklistCard> cards)
    {
        int index = 0;
        foreach (var card in cards)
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

    // WPF attaches the selection when the viewer template is ready.
    internal void TrackSelection(FlowDocumentScrollViewer text) => text.Loaded += RestoreSelection;

    private void RestoreSelection(object sender, RoutedEventArgs args)
    {
        var text = (FlowDocumentScrollViewer)sender;
        text.Loaded -= RestoreSelection;
        var selection = text.Selection;
        // FlowDocument positions include formatting boundaries and embedded widgets.
        var origin = text.Document.ContentStart;
        if (_length > 0 && origin.GetPositionAtOffset(_start) is { } start &&
            start.GetPositionAtOffset(_length) is { } end)
        {
            selection.Select(start, end);
        }
        selection.Changed += (_, _) =>
        {
            _start = origin.GetOffsetToPosition(selection.Start);
            _length = selection.Start.GetOffsetToPosition(selection.End);
        };
    }

    internal bool Presented { get; set; }

    // Identity matters even when two turns have exactly the same question and answer.
    private static readonly ConditionalWeakTable<ChatMessage, MessageViewState> _states = new();
    private readonly List<ChecklistViewModel> _checklists = [];
    private int _start;
    private int _length;
}
