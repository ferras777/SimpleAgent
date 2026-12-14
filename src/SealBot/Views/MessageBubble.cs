using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using SealBot.Answers;

namespace SealBot;

/// <summary>Renders a transcript entry with its accessible copy action.</summary>
internal sealed class MessageBubble : ContentControl
{
    /// <summary>Renders the bound message when its template receives a new transcript entry.</summary>
    public MessageBubble()
    {
        HorizontalContentAlignment = HorizontalAlignment.Stretch;
        Focusable = false;
        DataContextChanged += (_, args) =>
        {
            if (args.NewValue is ChatMessage item)
            {
                Content = Create(item.Author, item.Text, item.Kind, item.Question, item.Connecting);
            }
        };
        Loaded += (_, _) =>
        {
            if (SystemParameters.ClientAreaAnimation)
            {
                BeginAnimation(OpacityProperty, new System.Windows.Media.Animation.DoubleAnimation(0, 1, _fadeTime));
            }
        };
    }

    internal static Border Create(string author, string message, MessageKind kind, string question, bool connecting)
    {
        bool user = kind == MessageKind.User;
        var block = new StackPanel();
        if (kind is MessageKind.Answer or MessageKind.Error)
        {
            Func<string> copyText = () => message;
            FrameworkElement view = kind == MessageKind.Error
                ? new UnsolvedCard(new Unsolved(connecting ? "Couldn't connect to MCP" : "Couldn't complete the task",
                    message, null))
                : AnswerView.CreateForChat(message, question, out copyText);
            var header = new DockPanel();
            var copy = CopyButton(copyText);
            DockPanel.SetDock(copy, Dock.Right);
            header.Children.Add(copy);
            header.Children.Add(Label(author, "Accent", true));
            block.Children.Add(header);
            block.Children.Add(view);
        }
        else
        {
            if (!user)
            {
                block.Children.Add(Label(author, "Accent", true));
            }
            block.Children.Add(new TextBox
            {
                Text = message, IsReadOnly = true, IsUndoEnabled = false, TextWrapping = TextWrapping.Wrap,
                BorderThickness = default, Background = Brushes.Transparent, Padding = default, FontSize = 16
            });
        }
        var bubble = new Border
        {
            Child = block, HorizontalAlignment = user ? HorizontalAlignment.Right : HorizontalAlignment.Stretch,
            CornerRadius = _messageRadius,
            MaxWidth = user ? MAX_BUBBLE_WIDTH : double.PositiveInfinity, Padding = user ? _messagePadding : default,
            Margin = _messageMargin
        };
        if (user)
        {
            bubble.SetResourceReference(Border.BackgroundProperty, "Tint");
        }
        return bubble;
    }

    private static Button CopyButton(Func<string> getText)
    {
        var button = new Button
        {
            Content = COPY_GLYPH, FontFamily = new FontFamily("Segoe MDL2 Assets"),
            Padding = _copyPadding, ToolTip = "Copy answer"
        };
        AutomationProperties.SetName(button, "Copy answer");
        button.SetResourceReference(Control.ForegroundProperty, "Muted");
        button.Click += async (_, _) =>
        {
            try
            {
                Clipboard.SetText(getText());
                button.Content = COPIED_GLYPH;
                await Task.Delay(_copyFeedback);
                button.Content = COPY_GLYPH;
            }
            catch (ExternalException ex)
            {
                MessageBox.Show(ex.Message, "Copy answer", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        };
        return button;
    }

    internal static TextBlock Label(string text, string color, bool bold = false)
    {
        var label = new TextBlock
        {
            Text = text, FontSize = 13, TextWrapping = TextWrapping.Wrap,
            Margin = _labelMargin, FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal
        };
        label.SetResourceReference(TextBlock.ForegroundProperty, color);
        return label;
    }

    private static readonly Duration _fadeTime = TimeSpan.FromMilliseconds(160);
    private const double MAX_BUBBLE_WIDTH = 570;
    private const string COPY_GLYPH = "\uE8C8";
    private const string COPIED_GLYPH = "\uE73E";
    private static readonly Thickness _copyPadding = new(7, 5, 7, 5);
    private static readonly TimeSpan _copyFeedback = TimeSpan.FromSeconds(1.5);
    private static readonly CornerRadius _messageRadius = new(17, 17, 5, 17);
    private static readonly Thickness _messagePadding = new(16, 11, 16, 12);
    private static readonly Thickness _messageMargin = new(0, 4, 0, 20);
    private static readonly Thickness _labelMargin = new(0, 3, 0, 4);
}
