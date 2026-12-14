using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace SealBot.Performance;

/// <summary>Checks deferred template creation after collecting startup timings.</summary>
internal static class StartupAudit
{
    internal static async Task VerifyConnectionsAsync(MainWindow window, ConversationViewModel model)
    {
        if (FindConnect(window, model) is { } existing)
        {
            throw new InvalidOperationException($"Unexpected startup control {existing.Name}.");
        }
        await model.ToggleConnections.ExecuteAsync();
        await TranscriptAudit.TimeAsync(window.UpdateLayout);
        if (FindConnect(window, model) is not { IsVisible: true, IsEnabled: true })
        {
            throw new InvalidOperationException("The connections panel did not bind the Connect command.");
        }
        await model.ToggleConnections.ExecuteAsync();
    }

    private static Button? FindConnect(DependencyObject root, ConversationViewModel model)
    {
        if (root is Button button && ReferenceEquals(button.Command, model.Connect))
        {
            return button;
        }
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            if (FindConnect(VisualTreeHelper.GetChild(root, i), model) is { } match)
            {
                return match;
            }
        }
        return null;
    }
}
