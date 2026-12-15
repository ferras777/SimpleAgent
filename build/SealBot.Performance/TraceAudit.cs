using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace SealBot.Performance;

/// <summary>Exercises a bound log in the real transcript before and after the reader enables Trace.</summary>
internal static class TraceAudit
{
    internal static async Task<List<TraceSample>> RunAsync(TranscriptView list, TranscriptViewModel transcript)
    {
        List<TraceSample> rows = [];
        foreach (int count in _sizes)
        {
            transcript.Clear();
            transcript.ActivityMode = true;
            transcript.Begin();
            transcript.Detail("Tool", "Reading", "start");
            await TranscriptAudit.TimeAsync(() => { });
            var log = (RunLogViewModel)transcript.Entries.Single();
            int changes = 0;
            log.PropertyChanged += (_, _) => changes++;
            double hidden = await TranscriptAudit.TimeAsync(() =>
            {
                for (int i = 0; i < count; i++)
                {
                    transcript.Detail("Tool", null, $"Row {i}");
                }
            });
            int notifications = changes;
            double show = await TranscriptAudit.TimeAsync(() => transcript.TraceMode = true);
            var view = FindTrace(list) ?? throw new InvalidOperationException("Missing trace text box.");
            if (!view.IsVisible || view.Text != log.Trace)
            {
                throw new InvalidOperationException("The trace does not show the full log.");
            }

            long before = GC.GetAllocatedBytesForCurrentThread();
            double burst = await TranscriptAudit.TimeAsync(() =>
            {
                for (int i = 0; i < BURST; i++)
                {
                    transcript.Detail("Tool", null, $"Result {i}");
                }
            });
            long bytes = GC.GetAllocatedBytesForCurrentThread() - before;
            if (view.Text != log.Trace)
            {
                throw new InvalidOperationException("The trace lost updates.");
            }
            double hide = await TranscriptAudit.TimeAsync(() => transcript.AnswerMode = true);
            rows.Add(new TraceSample(count, hidden, notifications, show, burst, bytes, hide));
        }
        return rows;
    }

    private static TextBox? FindTrace(DependencyObject root)
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if ((child as TextBox ?? FindTrace(child)) is { } view)
            {
                return view;
            }
        }
        return null;
    }

    private static readonly int[] _sizes = [100, 1000, 10000];
    private const int BURST = 20;
}
