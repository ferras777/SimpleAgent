using System.ComponentModel;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Input;

namespace SealBot;

/// <summary>Hosts the bound chat and manages native window, keyboard, focus and scrolling behavior.</summary>
internal partial class MainWindow : Window
{
    internal MainWindow(ConversationViewModel conversation)
    {
        InitializeComponent();
        _conversation = conversation;
        DataContext = conversation;
        conversation.FocusRequested += selectAll => Dispatcher.InvokeAsync(() => FocusComposer(selectAll));
        conversation.DraftReset += ResetEditor;
        conversation.MemoryRequested += model => new MemoryWindow(model) { Owner = this }.ShowDialog();
        conversation.LibraryRequested += model => new LibraryWindow(model) { Owner = this }.ShowDialog();
        conversation.TasksRequested += OpenTasks;
        StateChanged += (_, _) => UpdateWindowButtons();
        Loaded += (_, _) => Composer.Focus();
    }

    private async void OpenTasks()
    {
        try
        {
            await using var desk = new TaskDesk();
            var dialog = new TasksWindow(desk.Model) { Owner = this };
            dialog.ShowDialog();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Research tasks", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void FocusComposer(bool selectAll)
    {
        Composer.Focus();
        if (selectAll)
        {
            Composer.SelectAll();
        }
    }

    private void ResetEditor()
    {
        Composer.IsUndoEnabled = false;
        Composer.IsUndoEnabled = true;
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

    private void ComposerKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && Keyboard.Modifiers == ModifierKeys.None)
        {
            e.Handled = true;
            _conversation.Send.Execute(null);
        }
    }

    private async void WindowClosing(object? sender, CancelEventArgs e)
    {
        if (_disposed)
        {
            return;
        }

        e.Cancel = true;
        if (_disposing)
        {
            return;
        }

        _disposing = true;
        IsEnabled = false;
        try
        {
            await _conversation.DisposeAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Closing MCP connections", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        finally
        {
            _disposed = true;
            _ = Dispatcher.BeginInvoke(new Action(Close));
        }
    }

    private const string MAXIMIZE_GLYPH = "\uE922";
    private const string RESTORE_GLYPH = "\uE923";
    private readonly ConversationViewModel _conversation;
    private bool _disposing;
    private bool _disposed;
}
