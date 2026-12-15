using System.Windows.Controls;

namespace SealBot.Answers;

/// <summary>Displays the selectable tasks of one checklist answer.</summary>
internal partial class ChecklistCard : UserControl
{
    internal ChecklistCard(Checklist checklist)
    {
        InitializeComponent();
        DataContext = new ChecklistViewModel(checklist);
    }
}
