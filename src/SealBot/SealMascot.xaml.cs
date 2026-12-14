using System.Windows;
using System.Windows.Controls;

namespace SealBot;

/// <summary>Displays the seal illustration and animates the binary streams inside its visor.</summary>
internal partial class SealMascot : UserControl
{
    /// <summary>Loads the seal artwork and its visor display.</summary>
    public SealMascot() => InitializeComponent();

    public bool IsThinking
    {
        get => (bool)GetValue(IsThinkingProperty);
        set => SetValue(IsThinkingProperty, value);
    }

    private void SetThinking(bool thinking)
    {
        string state = thinking ? (SystemParameters.ClientAreaAnimation ? nameof(Thinking) : nameof(ThinkingStill))
            : nameof(Resting);
        VisualStateManager.GoToElementState(Artwork, state, false);
    }

    public static readonly DependencyProperty IsThinkingProperty = DependencyProperty.Register(
        nameof(IsThinking), typeof(bool), typeof(SealMascot),
        new PropertyMetadata(false, (sender, args) => ((SealMascot)sender).SetThinking((bool)args.NewValue)));
}
