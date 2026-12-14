using System.Windows.Controls;
using System.Windows.Threading;

namespace SealBot;

/// <summary>Appends only the unread part of a visible run log, once per dispatcher burst.</summary>
internal sealed class TraceBox : TextBox
{
    /// <summary>Tracks visibility and rebinding as WPF recycles transcript rows.</summary>
    public TraceBox()
    {
        Loaded += (_, _) => BindLog();
        Unloaded += (_, _) => BindLog(null);
        IsVisibleChanged += (_, _) => BindLog();
        DataContextChanged += (_, _) => BindLog();
    }

    private void BindLog() => BindLog(IsLoaded && IsVisible ? DataContext as RunLogViewModel : null);

    private void BindLog(RunLogViewModel? log)
    {
        if (ReferenceEquals(_log, log))
        {
            return;
        }
        if (_log is not null)
        {
            _log.TraceAppended -= ScheduleAppend;
        }
        _log = log;
        _written = log?.TraceLength ?? 0;
        Text = log?.ReadFrom(0) ?? string.Empty;
        if (log is not null)
        {
            log.TraceAppended += ScheduleAppend;
            ScrollToEnd();
        }
    }

    private void ScheduleAppend()
    {
        if (!_pending)
        {
            _pending = true;
            Dispatcher.InvokeAsync(Flush, DispatcherPriority.Render);
        }
    }

    private void Flush()
    {
        _pending = false;
        // A queued callback can outlive a row. Always read the current binding.
        if (_log is not { } log || _written == log.TraceLength)
        {
            return;
        }
        bool follow = VerticalOffset + ViewportHeight >= ExtentHeight;
        string delta = log.ReadFrom(_written);
        _written += delta.Length;
        AppendText(delta);
        if (follow)
        {
            ScrollToEnd();
        }
    }

    private RunLogViewModel? _log;
    private int _written;
    private bool _pending;
}
