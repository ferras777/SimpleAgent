using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using SimpleAgent.Hosting;
using SimpleAgent.OpenAI;

namespace SealBot;

/// <summary>Keeps task provider state and diagnostics separate from the open conversation.</summary>
internal sealed class TaskDesk : IAsyncDisposable, IResponseProgress
{
    internal TaskDesk()
    {
        _host = AgentHost.DesktopTasks(this);
        Model = new TasksViewModel(_host.Services.GetRequiredService<IWorkStore>(), GetEngineAsync);
    }

    private async Task<IWorkEngine> GetEngineAsync(CancellationToken token)
    {
        if (!_started)
        {
            await _host.StartAsync(token);
            _started = true;
        }
        return _host.Services.GetRequiredService<IWorkEngine>();
    }

    /// <inheritdoc/>
    public void Detail(string name, string detail)
    {
        // Only committed task updates belong in the task panel.
    }

    /// <inheritdoc/>
    public async ValueTask DisposeAsync()
    {
        using (_host)
        {
            await Model.StopAsync();
            if (_started)
            {
                await _host.StopAsync();
            }
        }
    }

    internal TasksViewModel Model { get; }
    private readonly IHost _host;
    private bool _started;
}
