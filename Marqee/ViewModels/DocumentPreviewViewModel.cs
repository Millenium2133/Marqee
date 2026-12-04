using CommunityToolkit.Mvvm.ComponentModel;
using Marqee.Services;
using System;
using System.IO;
using System.Threading.Tasks;

namespace Marqee.ViewModels;

public partial class DocumentPreviewViewModel(
    DocumentPreviewService previewService,
    bool allowArchive = false) : ObservableObject
{
    [ObservableProperty]
    public partial string? FileName { get; set; }

    [ObservableProperty]
    public partial string? Format { get; set; }

    [ObservableProperty]
    public partial string? PreviewText { get; set; }

    [ObservableProperty]
    public partial string? Error { get; set; }

    [ObservableProperty]
    public partial bool IsLoading { get; set; }

    public bool HasFile => !string.IsNullOrWhiteSpace(FileName);
    public bool HasNoFile => !HasFile;
    public bool HasPreview => !string.IsNullOrWhiteSpace(PreviewText);
    public bool HasError => !string.IsNullOrWhiteSpace(Error);
    public bool CanBrowse => !IsLoading;

    partial void OnFileNameChanged(string? value)
    {
        OnPropertyChanged(nameof(HasFile));
        OnPropertyChanged(nameof(HasNoFile));
    }
    partial void OnPreviewTextChanged(string? value) => OnPropertyChanged(nameof(HasPreview));
    partial void OnErrorChanged(string? value) => OnPropertyChanged(nameof(HasError));
    partial void OnIsLoadingChanged(bool value) => OnPropertyChanged(nameof(CanBrowse));

    public async Task LoadAsync(string fileName, Stream stream)
    {
        FileName = fileName;
        Format = null;
        PreviewText = null;
        Error = null;
        IsLoading = true;

        try
        {
            var preview = await previewService.PreviewAsync(fileName, stream, allowArchive);
            Format = preview.Format;
            PreviewText = preview.Text;
        }
        catch (DocumentPreviewException exception)
        {
            Error = exception.Message;
        }
        catch (IOException)
        {
            Error = "Marqee could not read this file. Check its permissions and try again.";
        }
        catch (UnauthorizedAccessException)
        {
            Error = "Marqee does not have permission to read this file.";
        }
        finally
        {
            IsLoading = false;
        }
    }

    public void ReportReadError(string fileName)
    {
        FileName = fileName;
        Format = null;
        PreviewText = null;
        Error = "Marqee could not open this file. Check its permissions and try again.";
    }
}
