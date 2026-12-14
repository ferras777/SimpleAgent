using System.Collections.Specialized;
using System.Windows.Controls;

namespace SealBot;

/// <summary>Virtualizes variable-height messages and follows new content while the reader is at the end.</summary>
internal partial class TranscriptView : ItemsControl
{
    /// <summary>Loads the scroll host and transcript templates.</summary>
    public TranscriptView() => InitializeComponent();

    protected override void OnItemsChanged(NotifyCollectionChangedEventArgs e)
    {
        base.OnItemsChanged(e);
        if (e.Action == NotifyCollectionChangedAction.Reset)
        {
            _followTranscript = true;
        }
    }

    private void FollowTranscript(object sender, ScrollChangedEventArgs e)
    {
        // Trace and selectable text host their own scroll viewers.
        if (sender is not ScrollViewer scroll || e.OriginalSource != scroll)
        {
            return;
        }

        bool atEnd = scroll.ScrollableHeight - scroll.VerticalOffset <= END_TOLERANCE;
        // Moving up can also change the estimated extent as older messages are measured.
        if (atEnd || e.VerticalChange < 0 || (e.ExtentHeightChange == 0 && e.ViewportHeightChange == 0))
        {
            _followTranscript = atEnd;
        }
        else if (_followTranscript)
        {
            scroll.ScrollToEnd();
        }
    }

    private void FollowTrace(object sender, TextChangedEventArgs e)
    {
        if (sender is TextBox trace && trace.VerticalOffset + trace.ViewportHeight >= trace.ExtentHeight)
        {
            trace.ScrollToEnd();
        }
    }

    private const double END_TOLERANCE = 1;
    private bool _followTranscript = true;
}
