using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Win32;
using SealBot.Answers;

namespace SealBot;

/// <summary>Hosts the live conversation, its attachments, progress and clarification input.</summary>
internal partial class MainWindow : Window
{
    /// <summary>Creates the chat window and connects its input to the agent.</summary>
    public MainWindow()
    {
        InitializeComponent();
        DataContext = _conversation;
        _chat = new ChatSession((label, summary, trace) => Dispatcher.Invoke(() => AddDetail(label, summary, trace)),
            AskAsync);
        ShowServers();
        UpdateThemeButton();
        StateChanged += (_, _) => UpdateWindowButtons();
        RefreshInput();
        Loaded += (_, _) => Composer.Focus();
    }

    private void UseExample(object sender, RoutedEventArgs e)
    {
        if (Composer.Text.Length == 0 && sender is Button { Tag: string question })
        {
            Composer.Text = question;
            Composer.SelectAll();
            Composer.Focus();
        }
    }

    private async void SendClick(object sender, RoutedEventArgs e) => await SubmitAsync();

    private void StartNewChat(object sender, RoutedEventArgs e)
    {
        if (_conversation.Busy || _closing)
        {
            return;
        }

        _chat.ResetConversation();
        _log = null;
        _logGroups.Clear();
        Transcript.Children.Clear();
        TranscriptScroll.ScrollToTop();
        _hasMessages = false;
        _conversation.ClearFiles();
        ShowFiles();
        Composer.IsUndoEnabled = false;
        Composer.Clear();
        Composer.IsUndoEnabled = true;
        Connections.Visibility = Visibility.Collapsed;
        RefreshInput();
        Composer.Focus();
    }

    private void SwitchTheme(object sender, RoutedEventArgs e)
    {
        ((App)Application.Current).ToggleTheme();
        UpdateThemeButton();
    }

    private void UpdateThemeButton()
    {
        bool dark = ((App)Application.Current).IsDark;
        ThemeButton.Content = dark ? SUN_GLYPH : MOON_GLYPH;
        string action = dark ? "Switch to light theme" : "Switch to dark theme";
        ThemeButton.ToolTip = action;
        AutomationProperties.SetName(ThemeButton, action);
    }

    private void UpdateWindowButtons()
    {
        bool maximized = WindowState == WindowState.Maximized;
        MaximizeButton.Content = maximized ? RESTORE_GLYPH : MAXIMIZE_GLYPH;
        string action = maximized ? "Restore" : "Maximize";
        MaximizeButton.ToolTip = action;
        AutomationProperties.SetName(MaximizeButton, action);
    }

    private void MinimizeWindow(object sender, RoutedEventArgs e) => SystemCommands.MinimizeWindow(this);

    private void ToggleMaximized(object sender, RoutedEventArgs e)
    {
        if (WindowState == WindowState.Maximized)
        {
            SystemCommands.RestoreWindow(this);
        }
        else
        {
            SystemCommands.MaximizeWindow(this);
        }
    }

    private void CloseWindow(object sender, RoutedEventArgs e) => Close();

    private async void ComposerKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && Keyboard.Modifiers == ModifierKeys.None)
        {
            e.Handled = true;
            await SubmitAsync();
        }
    }

    private async Task SubmitAsync()
    {
        string text = Composer.Text.Trim();
        if (_conversation.TryReply(text))
        {
            AddMessage("You", text, MessageKind.User);
            Composer.Clear();
            RefreshInput();
            return;
        }

        if (_conversation.Busy || text.Length == 0 || _closing)
        {
            return;
        }

        string[] paths = [.. _conversation.Paths];
        string names = string.Join(" · ", paths.Select(Path.GetFileName));
        AddMessage("You", names.Length == 0 ? text : text + "\n\n📎 " + names, MessageKind.User);
        Composer.Clear();
        _conversation.ClearFiles();
        ShowFiles();
        await RunOperationAsync(async token =>
        {
            var answer = await Task.Run(() => _chat.SendAsync(text, paths, token), token);
            AddMessage("SealBot", answer, MessageKind.Answer, text);
        });
    }

    private async Task<string> AskAsync(string question, CancellationToken token)
    {
        var pending = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        await Dispatcher.InvokeAsync(() =>
        {
            token.ThrowIfCancellationRequested();
            AddMessage("SealBot · Clarification", question);
            _log = null;
            _conversation.RequestReply(pending);
            RefreshInput();
            Connections.Visibility = Visibility.Collapsed;
            Composer.Focus();
        });
        return await pending.Task.WaitAsync(token);
    }

    private async Task RunOperationAsync(Func<CancellationToken, Task> action)
    {
        var operation = _conversation.Begin();
        _log = null;
        _runClock.Restart();
        RefreshInput();
        try
        {
            await action(operation);
            AddDetail("Execution completed", null, "Operation finished.");
        }
        catch (OperationCanceledException) when (operation.IsCancellationRequested)
        {
            AddDetail("Execution cancelled", null, "Cancellation observed by the active operation.");
            AddMessage("SealBot", "Run stopped.");
        }
        catch (Exception ex)
        {
            AddDetail("Execution failed", null, $"{ex.GetType().Name}: {ex.GetBaseException().Message}");
            AddMessage("SealBot", ex.GetBaseException().Message, MessageKind.Error);
        }
        finally
        {
            _conversation.Complete();
            RefreshInput();
            if (_closing)
            {
                Close();
            }
            else
            {
                Composer.Focus();
            }
        }
    }

    private void CancelRun(object sender, RoutedEventArgs e)
    {
        AddDetail("Cancellation requested", null, "Stop selected.");
        _conversation.Cancel();
        RefreshInput();
    }

    private void RefreshInput()
    {
        bool busy = _conversation.Busy;
        bool stopping = _conversation.Stopping;
        bool waiting = _conversation.Waiting;
        Composer.IsReadOnly = busy && !waiting;
        Attach.IsEnabled = !busy;
        Files.IsEnabled = !busy;
        LoadMcp.IsEnabled = !busy;
        Send.Visibility = Visible(!busy || waiting);
        string action = waiting ? "Reply" : "Send";
        Send.ToolTip = action + " (Enter)";
        AutomationProperties.SetName(Send, action);
        Stop.Visibility = Visible(busy);
        Stop.IsEnabled = !stopping;
        NewChat.IsEnabled = !busy && !_closing;
        UpdateComposer();
        UpdateConversationLayout();
        bool thinking = busy && !_conversation.Connecting && !waiting && !stopping;
        HeaderSeal.SetThinking(thinking);
        ComposerSeal.SetThinking(thinking);
    }

    private void ComposerChanged(object sender, TextChangedEventArgs e)
    {
        if (IsInitialized)
        {
            UpdateComposer();
        }
    }

    private void UpdateComposer()
    {
        bool empty = string.IsNullOrWhiteSpace(Composer.Text);
        Send.IsEnabled = !empty && !Composer.IsReadOnly;
        Placeholder.Visibility = Visible(Composer.Text.Length == 0);
        UpdateHints();
    }

    private void PickFiles(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Attach files", Multiselect = true,
            Filter = "Supported files|*.txt;*.md;*.csv;*.xlsx;*.json;*.pdf;*.docx;*.zip;*.png;*.jpg;*.jpeg;*.mp3;*.wav"
        };
        if (dialog.ShowDialog(this) == true)
        {
            _conversation.Attach(dialog.FileNames);
            ShowFiles();
            Composer.Focus();
        }
    }

    private void ShowFiles()
    {
        UpdateComposer();
        Files.Children.Clear();
        foreach (string path in _conversation.Paths)
        {
            var chip = new Button
            {
                Content = new TextBlock { Text = Path.GetFileName(path) + "   ×", TextTrimming = TextTrimming.CharacterEllipsis },
                MaxWidth = MAX_CHIP_WIDTH, ToolTip = "Remove " + path,
                Margin = new Thickness(0, 0, 5, 6)
            };
            chip.SetResourceReference(BackgroundProperty, "Tint");
            chip.Click += (_, _) => { _conversation.Remove(path); ShowFiles(); };
            Files.Children.Add(chip);
        }
    }

    private void ToggleConnections(object sender, RoutedEventArgs e) =>
        Connections.Visibility = Visible(Connections.Visibility != Visibility.Visible);

    private async void PickMcp(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Title = "Connect to MCP", Filter = "MCP configuration|*.json" };
        if (_conversation.Busy || dialog.ShowDialog(this) != true)
        {
            return;
        }

        Connections.Visibility = Visibility.Collapsed;
        _conversation.PrepareConnection();
        await RunOperationAsync(async token =>
        {
            await Task.Run(() => _chat.ConnectAsync(dialog.FileName, token), token);
            ShowServers();
            Connections.Visibility = Visibility.Visible;
        });
    }

    private void ShowServers()
    {
        Servers.Children.Clear();
        var connected = _chat.Servers;
        McpCount.Text = $"MCP · {connected?.Count ?? 0}";
        if (connected is null || connected.Count == 0)
        {
            Servers.Children.Add(MessageBubble.Label("No servers connected.", "Muted"));
            return;
        }

        foreach (var (name, tools) in connected)
        {
            Servers.Children.Add(MessageBubble.Label(name, "Accent", true));
            Servers.Children.Add(MessageBubble.Label(tools.Length == 0 ? "No tools available" : string.Join("\n", tools), "Ink"));
        }
    }

    private void AddMessage(string author, string message, MessageKind kind = MessageKind.Notice, string question = "")
    {
        _hasMessages = true;
        UpdateConversationLayout();
        var bubble = MessageBubble.Create(author, message, kind, question, _conversation.Connecting);
        Transcript.Children.Add(bubble);
        if (SystemParameters.ClientAreaAnimation && IsLoaded)
        {
            bubble.BeginAnimation(OpacityProperty, new System.Windows.Media.Animation.DoubleAnimation(0, 1, _fadeTime));
        }
        TranscriptScroll.ScrollToEnd();
    }

    private void AddDetail(string label, string? summary, string description)
    {
        if (_log is null)
        {
            _log = new RunLogBlock { Margin = _logMargin };
            _logGroups.Add(_log);
            Transcript.Children.Add(_log);
        }

        _log.Append(_runClock.Elapsed, label, summary, description);
        _log.Show(ActivityMode.IsChecked == true, TraceMode.IsChecked == true);
        if (_log.Visibility == Visibility.Visible)
        {
            UpdateConversationLayout();
            TranscriptScroll.ScrollToEnd();
        }
    }

    private void DisplayChanged(object sender, RoutedEventArgs e)
    {
        if (!IsInitialized)
        {
            return;
        }
        foreach (var group in _logGroups)
        {
            group.Show(ActivityMode.IsChecked == true, TraceMode.IsChecked == true);
        }
        UpdateConversationLayout();
    }

    private void UpdateConversationLayout()
    {
        bool welcome = !_conversation.Busy && !_hasMessages && !_logGroups.Any(group =>
            group.Visibility == Visibility.Visible);
        Welcome.Visibility = Visible(welcome);
        Activity.Visibility = Visible(!welcome);
        WelcomeSpace.Height = welcome ? _welcomeSpace : new GridLength(0);
        UpdateHints();
    }

    private void UpdateHints()
    {
        bool suggest = Welcome.Visibility == Visibility.Visible && Composer.Text.Length == 0 && _conversation.Paths.Count == 0;
        Examples.Visibility = Visible(suggest);
        DraftHint.Visibility = Visible(!suggest && Welcome.Visibility == Visibility.Visible);
        Shortcuts.Visibility = Visible(Welcome.Visibility != Visibility.Visible);
    }

    private static Visibility Visible(bool show) => show ? Visibility.Visible : Visibility.Collapsed;

    private async void WindowClosing(object? sender, CancelEventArgs e)
    {
        if (_disposed)
        {
            return;
        }

        e.Cancel = true;
        _closing = true;
        if (_conversation.Busy)
        {
            _conversation.Cancel();
            return;
        }

        if (_disposing)
        {
            return;
        }

        _disposing = true;
        IsEnabled = false;
        try
        {
            await _chat.DisposeAsync();
        }
        catch (InvalidOperationException ex)
        {
            MessageBox.Show(this, ex.Message, "Closing MCP connections", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        finally
        {
            _disposed = true;
            _ = Dispatcher.BeginInvoke(new Action(Close));
        }
    }

    private const double MAX_CHIP_WIDTH = 260;
    private static readonly Duration _fadeTime = TimeSpan.FromMilliseconds(160);
    private static readonly GridLength _welcomeSpace = new(0.65, GridUnitType.Star);
    private const string SUN_GLYPH = "\uE706";
    private const string MOON_GLYPH = "\uE708";
    private const string MAXIMIZE_GLYPH = "\uE922";
    private const string RESTORE_GLYPH = "\uE923";
    private static readonly Thickness _logMargin = new(0, 0, 0, 12);
    private readonly ConversationViewModel _conversation = new();
    private readonly List<RunLogBlock> _logGroups = [];
    private readonly Stopwatch _runClock = new();
    private readonly IChatSession _chat;
    private RunLogBlock? _log;
    private bool _hasMessages;
    private bool _closing;
    private bool _disposing;
    private bool _disposed;
}
