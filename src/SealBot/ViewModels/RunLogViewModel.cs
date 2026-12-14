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
        if (summary is not null)
        {
            Activity.Add(new ActivityLine(InteractionText.Clean(label), InteractionText.Clean(summary)));
        }

        _trace.Append($"+{elapsed.TotalSeconds:0.000}s  {label}\n{InteractionText.Clean(description)}\n\n");
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Trace)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ShowActivity)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Visible)));
    }

    internal void Display(bool activity, bool trace)
    {
        _activity = activity;
        ShowTrace = trace;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(null));
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    public ObservableCollection<ActivityLine> Activity { get; } = [];
    public string Trace => ShowTrace ? _trace.ToString() : string.Empty;
    public bool ShowActivity => _activity && Activity.Count != 0;
    public bool ShowTrace { get; private set; }
    public bool Visible => ShowActivity || ShowTrace;

    private readonly StringBuilder _trace = new();
    private bool _activity;
}
