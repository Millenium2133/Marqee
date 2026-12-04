using Avalonia.Controls;
using Avalonia.Interactivity;
using Marqee.ViewModels;

namespace Marqee.Views;

public partial class SubmissionScreenView : UserControl
{
    public SubmissionScreenView()
    {
        InitializeComponent();
    }

    private async void SelectSubmission_Click(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel viewModel)
        {
            await LocalFilePicker.PickStudentFilesAsync(
                this,
                "Choose a student submission",
                viewModel);
        }
    }

    private void RemoveSubmission_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { DataContext: DocumentPreviewViewModel submission } &&
            DataContext is MainViewModel viewModel)
        {
            viewModel.RemoveStudentSubmission(submission);
        }
    }
}
