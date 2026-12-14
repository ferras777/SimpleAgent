using System.Windows;
using System.Windows.Controls;

namespace SealBot;

/// <summary>Displays the seal illustration and animates the binary streams inside its visor.</summary>
internal partial class SealMascot : UserControl
{
    /// <summary>Loads the resting illustration without constructing animation resources.</summary>
    public SealMascot() => InitializeComponent();

    public bool IsThinking
    {
        get => (bool)GetValue(IsThinkingProperty);
        set => SetValue(IsThinkingProperty, value);
    }

    private void SetThinking(bool thinking)
    {
        if (thinking && _visor is null)
        {
            _visor = new SealVisor();
            Portrait.Children.Add(_visor);
        }
        _visor?.SetThinking(thinking);
    }

    public static readonly DependencyProperty IsThinkingProperty = DependencyProperty.Register(
        nameof(IsThinking), typeof(bool), typeof(SealMascot),
        new PropertyMetadata(false, (sender, args) => ((SealMascot)sender).SetThinking((bool)args.NewValue)));

    private SealVisor? _visor;
}
