using System.Windows;
using Microsoft.Win32;

namespace SealBot;

/// <summary>Supplies native input selection, export and confirmation dialogs for task management.</summary>
internal partial class TasksWindow : Window
{
    internal TasksWindow(TasksViewModel model)
    {
        InitializeComponent();
        model.PickLibrary = (active, apply) =>
        {
            var editor = new LibraryViewModel(LibraryCatalog.Local(), active, apply);
            new LibraryWindow(editor) { Owner = this }.ShowDialog();
        };
        model.PickFiles = () =>
        {
            var picker = new OpenFileDialog
            {
                Title = "Research files", Multiselect = true,
                Filter = "Documents and tables|*.txt;*.md;*.csv;*.json;*.pdf;*.xlsx;*.docx"
            };
            return picker.ShowDialog(this) == true ? picker.FileNames : [];
        };
        model.PickOutput = () =>
        {
            var picker = new SaveFileDialog { Filter = "Markdown|*.md", DefaultExt = ".md", Title = "Export answer" };
            return picker.ShowDialog(this) == true ? picker.FileName : null;
        };
        model.Confirm = message => MessageBox.Show(this, message, Title, MessageBoxButton.YesNo,
            MessageBoxImage.Question, MessageBoxResult.No) == MessageBoxResult.Yes;
        DataContext = model;
        Closed += (_, _) =>
        {
            model.PickLibrary = null;
            model.PickFiles = null;
            model.PickOutput = null;
            model.Confirm = null;
            DataContext = null;
        };
    }
}
