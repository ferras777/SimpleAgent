using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace SealBot;

/// <summary>Follows new messages and reuses recently displayed rows on short scrolls through history.</summary>
internal sealed class TranscriptPanel : VirtualizingStackPanel
{
    protected override void OnViewportOffsetChanged(Vector oldViewportOffset, Vector newViewportOffset)
    {
        base.OnViewportOffsetChanged(oldViewportOffset, newViewportOffset);
        _longJump |= Math.Abs(newViewportOffset.Y - oldViewportOffset.Y) > ViewportHeight * HISTORY_PAGES;
    }

    protected override Size MeasureOverride(Size constraint)
    {
        // Keep only previously displayed rows. WPF can recycle them normally on a jump or while following new turns.
        _remainingRows = !_longJump && ItemsControl.GetItemsOwner(this) is TranscriptView { FollowsEnd: false }
            ? MAX_RETAINED_ROWS : 0;
        _longJump = false;
        return base.MeasureOverride(constraint);
    }

    protected override void OnCleanUpVirtualizedItem(CleanUpVirtualizedItemEventArgs e)
    {
        base.OnCleanUpVirtualizedItem(e);
        if (e.Cancel || _remainingRows == 0 || e.UIElement.RenderSize.Height <= 0)
        {
            return;
        }

        // Offsets are relative to the viewport at the last arrange, including partially visible tall answers.
        double top = VisualTreeHelper.GetOffset(e.UIElement).Y;
        double margin = ViewportHeight * HISTORY_PAGES;
        if (top + e.UIElement.RenderSize.Height > -margin && top < ViewportHeight + margin)
        {
            _remainingRows--;
            e.Cancel = true;
        }
    }

    protected override void OnItemsChanged(object sender, ItemsChangedEventArgs args)
    {
        base.OnItemsChanged(sender, args);
        // The first overflowing item needs a real viewport before it can be anchored.
        if (args.Action == NotifyCollectionChangedAction.Add && ExtentHeight > ViewportHeight &&
            ItemsControl.GetItemsOwner(this) is TranscriptView { FollowsEnd: true })
        {
            SetVerticalOffset(double.PositiveInfinity);
        }
    }

    private const int HISTORY_PAGES = 8;
    private const int MAX_RETAINED_ROWS = 12;
    private int _remainingRows;
    private bool _longJump;
}
