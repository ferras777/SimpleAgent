using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Text;
using SimpleAgent.Hosting;

namespace SealBot;

/// <summary>Accumulates consecutive steps between messages and exposes the selected level of detail.</summary>
internal sealed class RunLogViewModel : INotifyPropertyChanged
{
    internal void Append(TimeSpan elapsed, string label, string? summary, string description)
    {
        bool hadActivity = ShowActivity;
        if (summary is not null)
        {
            Activity.Add(new ActivityLine(InteractionText.Clean(label), InteractionText.Clean(summary)));
        }

        _trace.Append($"+{elapsed.TotalSeconds:0.000}s  {label}\n{InteractionText.Clean(description)}\n\n");
        if (ShowTrace)
        {
            TraceAppended?.Invoke();
        }
        if (!hadActivity && ShowActivity)
        {
            PropertyChanged?.Invoke(this, _showActivityChanged);
            PropertyChanged?.Invoke(this, _visibleChanged);
        }
    }

    internal string ReadFrom(int offset) => _trace.ToString(offset, _trace.Length - offset);

    internal int TraceLength => _trace.Length;
    internal event Action? TraceAppended;

    internal void Display(bool activity, bool trace)
    {
        _activity = activity;
        ShowTrace = trace;
        PropertyChanged?.Invoke(this, _modeChanged);
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    public ObservableCollection<ActivityLine> Activity { get; } = [];
    public string Trace => ShowTrace ? _trace.ToString() : string.Empty;
    public bool ShowActivity => _activity && Activity.Count != 0;
    public bool ShowTrace { get; private set; }
    public bool Visible => ShowActivity || ShowTrace;

    private static readonly PropertyChangedEventArgs _modeChanged = new(null);
    private static readonly PropertyChangedEventArgs _visibleChanged = new(nameof(Visible));
    private static readonly PropertyChangedEventArgs _showActivityChanged = new(nameof(ShowActivity));
    private readonly StringBuilder _trace = new();
    private bool _activity;
}
