using System.Windows.Input;

namespace SealBot;

/// <summary>Exposes a conversation action with a guard shared by keyboard and button activation.</summary>
internal sealed class ChatCommand : ICommand
{
    internal ChatCommand(Func<object?, Task> execute, Func<bool> enabled)
    {
        _execute = execute;
        _enabled = enabled;
    }

    internal ChatCommand(Action<object?> execute, Func<bool> enabled)
        : this(value =>
        {
            execute(value);
            return Task.CompletedTask;
        }, enabled)
    {
    }

    /// <inheritdoc/>
    public bool CanExecute(object? parameter) => _enabled();

    /// <inheritdoc/>
    public async void Execute(object? parameter) => await ExecuteAsync(parameter);

    internal Task ExecuteAsync(object? parameter = null) =>
        CanExecute(parameter) ? _execute(parameter) : Task.CompletedTask;

    internal void Refresh() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);

    public event EventHandler? CanExecuteChanged;
    private readonly Func<object?, Task> _execute;
    private readonly Func<bool> _enabled;
}
