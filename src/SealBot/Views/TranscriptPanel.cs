using System.Collections.Specialized;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace SealBot;

/// <summary>Targets the last message before WPF measures a growing, variable-height transcript.</summary>
internal sealed class TranscriptPanel : VirtualizingStackPanel
{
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
}
