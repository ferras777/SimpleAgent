using System.Windows;
using System.Windows.Controls;

namespace SealBot;

/// <summary>Owns the animated visor overlay and its reduced-motion state.</summary>
internal partial class SealVisor : UserControl
{
    internal SealVisor() => InitializeComponent();

    internal void SetThinking(bool thinking)
    {
        string state = thinking ? (SystemParameters.ClientAreaAnimation ? nameof(Thinking) : nameof(ThinkingStill))
            : nameof(Resting);
        VisualStateManager.GoToElementState(Artwork, state, false);
    }
}
