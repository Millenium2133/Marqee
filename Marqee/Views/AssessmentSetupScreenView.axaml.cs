using Avalonia.Controls;
using Avalonia.Interactivity;
using Marqee.ViewModels;

namespace Marqee.Views;

public partial class AssessmentSetupScreenView : UserControl
{
    public AssessmentSetupScreenView()
    {
        InitializeComponent();
    }

    private async void SelectAssessment_Click(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel viewModel)
        {
            await LocalFilePicker.PickAsync(
                this,
                "Choose a blank assessment",
                viewModel.AssessmentMaterial);
        }
    }

    private async void SelectMarkingGuide_Click(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel viewModel)
        {
            await LocalFilePicker.PickAsync(
                this,
                "Choose a marking guide",
                viewModel.MarkingGuide);
        }
    }
}
