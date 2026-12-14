using System.Collections.Specialized;
using System.Windows.Controls;

namespace SealBot;

/// <summary>Virtualizes variable-height messages and follows new content while the reader is at the end.</summary>
internal partial class TranscriptView : ItemsControl
{
    /// <summary>Loads the scroll host and transcript templates.</summary>
    public TranscriptView()
    {
        InitializeComponent();
        VirtualizingPanel.SetCacheLength(this, _followingCache);
    }

    protected override void OnItemsChanged(NotifyCollectionChangedEventArgs e)
    {
        base.OnItemsChanged(e);
        if (e.Action == NotifyCollectionChangedAction.Reset)
        {
            FollowsEnd = true;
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
            FollowsEnd = atEnd;
        }
        else if (FollowsEnd)
        {
            scroll.ScrollToBottom();
        }
    }

    private void FollowTrace(object sender, TextChangedEventArgs e)
    {
        if (sender is TextBox trace && trace.VerticalOffset + trace.ViewportHeight >= trace.ExtentHeight)
        {
            trace.ScrollToEnd();
        }
    }

    internal bool FollowsEnd
    {
        get;
        private set
        {
            if (field == value)
            {
                return;
            }

            field = value;
            // While reading, reuse already displayed rows instead of laying out unseen answers on every scroll.
            VirtualizingPanel.SetCacheLength(this, value ? _followingCache : default);
        }
    } = true;

    private const double END_TOLERANCE = 1;
    private static readonly VirtualizationCacheLength _followingCache = new(0.2);
}
