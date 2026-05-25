using System.Windows;
using System.Windows.Controls;
using MarkdownNotes.Models;
using MarkdownNotes.ViewModels;

namespace MarkdownNotes.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        Loaded += async (_, _) => await Preview.EnsureCoreWebView2Async();
        if (DataContext is MainViewModel vm)
            vm.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(vm.PreviewHtml))
                    Preview.NavigateToString(vm.PreviewHtml);
                if (e.PropertyName == nameof(vm.MarkdownContent))
                    Editor.Document.Text = vm.MarkdownContent;
            };
        Editor.TextChanged += (_, _) =>
        {
            if (DataContext is MainViewModel vm2)
                vm2.MarkdownContent = Editor.Document.Text;
        };
    }

    private void Note_DoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (sender is ListBoxItem { DataContext: Note note } && DataContext is MainViewModel vm)
            vm.SelectNoteCommand.Execute(note);
    }
}
