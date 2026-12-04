using Avalonia.Controls;
using Avalonia.Platform.Storage;
using Marqee.ViewModels;
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

namespace Marqee.Views;

internal static class LocalFilePicker
{
    private static readonly FilePickerFileType AssessmentDocuments = new("Assessment documents")
    {
        Patterns = ["*.pdf", "*.docx", "*.txt"]
    };

    private static readonly FilePickerFileType StudentFiles = new("Student files")
    {
        Patterns =
        [
            "*.pdf", "*.docx", "*.txt", "*.md", "*.html", "*.htm", "*.css", "*.js",
            "*.ts", "*.cs", "*.py", "*.json", "*.xml", "*.sql", "*.csv", "*.yml",
            "*.yaml", "*.sh", "*.java", "*.zip"
        ]
    };

    public static async Task PickAsync(
        UserControl owner,
        string title,
        DocumentPreviewViewModel target)
    {
        var files = await OpenFilesAsync(
            owner,
            title,
            AssessmentDocuments,
            allowMultiple: false,
            target.ReportReadError);

        if (files.Count == 0)
        {
            return;
        }

        var file = files[0];
        try
        {
            await using var stream = await file.OpenReadAsync();
            await target.LoadAsync(file.Name, stream);
        }
        catch (IOException)
        {
            target.ReportReadError(file.Name);
        }
        catch (UnauthorizedAccessException)
        {
            target.ReportReadError(file.Name);
        }
    }

    public static async Task PickStudentFilesAsync(
        UserControl owner,
        string title,
        MainViewModel viewModel)
    {
        var files = await OpenFilesAsync(
            owner,
            title,
            StudentFiles,
            allowMultiple: true,
            viewModel.ReportStudentSubmissionReadError);

        foreach (var file in files)
        {
            try
            {
                await using var stream = await file.OpenReadAsync();
                await viewModel.AddStudentSubmissionAsync(file.Name, stream);
            }
            catch (IOException)
            {
                viewModel.ReportStudentSubmissionReadError(file.Name);
            }
            catch (UnauthorizedAccessException)
            {
                viewModel.ReportStudentSubmissionReadError(file.Name);
            }
        }
    }

    private static async Task<IReadOnlyList<IStorageFile>> OpenFilesAsync(
        UserControl owner,
        string title,
        FilePickerFileType fileType,
        bool allowMultiple,
        Action<string> reportError)
    {
        var topLevel = TopLevel.GetTopLevel(owner);
        if (topLevel is null)
        {
            reportError("Selected files");
            return [];
        }

        try
        {
            return await topLevel.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = title,
                AllowMultiple = allowMultiple,
                FileTypeFilter = [fileType]
            });
        }
        catch (OperationCanceledException)
        {
            return [];
        }
        catch (IOException)
        {
            reportError("Selected files");
            return [];
        }
        catch (UnauthorizedAccessException)
        {
            reportError("Selected files");
            return [];
        }
    }
}
