using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Marqee.Services;
using System;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.IO;
using System.Threading.Tasks;

namespace Marqee.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    private readonly DocumentPreviewService previewService;

    public MainViewModel()
    {
        previewService = new DocumentPreviewService();
        AssessmentMaterial = new DocumentPreviewViewModel(previewService);
        MarkingGuide = new DocumentPreviewViewModel(previewService);
        StudentSubmissions.CollectionChanged += OnStudentSubmissionsChanged;
    }

    public DocumentPreviewViewModel AssessmentMaterial { get; }
    public DocumentPreviewViewModel MarkingGuide { get; }
    public ObservableCollection<DocumentPreviewViewModel> StudentSubmissions { get; } = [];
    public bool HasStudentSubmissions => StudentSubmissions.Count > 0;
    public bool HasNoStudentSubmissions => !HasStudentSubmissions;
    public string StudentSubmissionCount =>
        StudentSubmissions.Count == 1 ? "1 file added" : $"{StudentSubmissions.Count} files added";

    public async Task AddStudentSubmissionAsync(string fileName, Stream stream)
    {
        var submission = new DocumentPreviewViewModel(previewService, allowArchive: true);
        StudentSubmissions.Add(submission);
        await submission.LoadAsync(fileName, stream);
    }

    public void ReportStudentSubmissionReadError(string fileName)
    {
        var submission = new DocumentPreviewViewModel(previewService, allowArchive: true);
        submission.ReportReadError(fileName);
        StudentSubmissions.Add(submission);
    }

    public void RemoveStudentSubmission(DocumentPreviewViewModel submission) =>
        StudentSubmissions.Remove(submission);

    private void OnStudentSubmissionsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        OnPropertyChanged(nameof(HasStudentSubmissions));
        OnPropertyChanged(nameof(HasNoStudentSubmissions));
        OnPropertyChanged(nameof(StudentSubmissionCount));
    }

    [ObservableProperty]
    public partial PrototypeScreen CurrentScreen { get; set; } = PrototypeScreen.Landing;

    public ObservableCollection<CriterionResultViewModel> Results { get; } =
    [
        new CriterionResultViewModel(
            "1.1",
            "The application builds successfully",
            "Build check · dotnet build",
            CriterionVerdict.Pass,
            """
            Restore complete (0.4s)
            Marqee.Core -> bin/Debug/net11.0/Marqee.Core.dll
            Marqee -> bin/Debug/net11.0/Marqee.dll

            Build succeeded.
                0 Warning(s)
                0 Error(s)
            Time Elapsed 00:00:02.14
            """),
        new CriterionResultViewModel(
            "1.2",
            "The application handles valid and invalid input",
            "Automated tests · 9 test cases",
            CriterionVerdict.Fail,
            """
            Test run for Marqee.Tests.dll (.NETCoreApp,Version=v11.0)
            VSTest version 17.14.1 (x64)

            Passed  Validate_WhenInputIsValid_ReturnsResult
            Passed  Parse_WhenInputIsEmpty_ReturnsError
            Passed  Parse_WhenInputHasWhitespace_TrimsValue
            Failed  Parse_WhenValueExceedsLimit_ReturnsError
              Expected: InputTooLong
              Actual:   Success
              at InputParserTests.cs:line 84
            Passed  Build_WhenOptionsAreMissing_UsesDefaults
            Passed  Output_WhenNoResults_ShowsEmptyMessage
            Passed  Validate_WhenFileIsMissing_ReturnsError
            Failed  Parse_WhenInputContainsUnicode_PreservesValue
              Expected: "café"
              Actual:   "caf?"
              at InputParserTests.cs:line 126

            Test summary: total: 9, passed: 7, failed: 2, skipped: 0
            """),
        new CriterionResultViewModel(
            "2.1",
            "Explains why input validation is important",
            "Written response · teacher judgement required",
            CriterionVerdict.NeedsReview,
            evidence: null,
            studentResponse: "Validation stops incorrect values from reaching the rest of the program.",
            referenceResponse: "Input validation checks data before processing so invalid or unsafe values can be rejected with a clear message.")
    ];

    [ObservableProperty]
    public partial string OverallDecision { get; set; } = "Awaiting decision";

    public int PassCount => System.Linq.Enumerable.Count(Results, result => result.IsPass);
    public int FailCount => System.Linq.Enumerable.Count(Results, result => result.IsFail);
    public int NeedsReviewCount => System.Linq.Enumerable.Count(Results, result => result.IsNeedsReview);

    public bool IsLandingScreen => CurrentScreen == PrototypeScreen.Landing;
    public bool IsAssessmentSetupScreen => CurrentScreen == PrototypeScreen.AssessmentSetup;
    public bool IsRubricReviewScreen => CurrentScreen == PrototypeScreen.RubricReview;
    public bool IsSubmissionScreen => CurrentScreen == PrototypeScreen.Submission;
    public bool IsResultsScreen => CurrentScreen == PrototypeScreen.Results;

    partial void OnCurrentScreenChanged(PrototypeScreen value)
    {
        OnPropertyChanged(nameof(IsLandingScreen));
        OnPropertyChanged(nameof(IsAssessmentSetupScreen));
        OnPropertyChanged(nameof(IsRubricReviewScreen));
        OnPropertyChanged(nameof(IsSubmissionScreen));
        OnPropertyChanged(nameof(IsResultsScreen));
    }

    [RelayCommand]
    private void ShowLanding() => CurrentScreen = PrototypeScreen.Landing;

    [RelayCommand]
    private void ShowAssessmentSetup() => CurrentScreen = PrototypeScreen.AssessmentSetup;

    [RelayCommand]
    private void ShowRubricReview() => CurrentScreen = PrototypeScreen.RubricReview;

    [RelayCommand]
    private void ShowSubmission() => CurrentScreen = PrototypeScreen.Submission;

    [RelayCommand]
    private void ShowResults() => CurrentScreen = PrototypeScreen.Results;

    [RelayCommand]
    private void MarkOverallCompetent() => OverallDecision = "Competent";

    [RelayCommand]
    private void MarkOverallNotYetCompetent() => OverallDecision = "Not yet competent";
}

public enum PrototypeScreen
{
    Landing,
    AssessmentSetup,
    RubricReview,
    Submission,
    Results
}

public enum CriterionVerdict
{
    Pass,
    Fail,
    NeedsReview
}

public partial class CriterionResultViewModel : ObservableObject
{
    public CriterionResultViewModel(
        string criterionCode,
        string title,
        string checkType,
        CriterionVerdict verdict,
        string? evidence,
        string? studentResponse = null,
        string? referenceResponse = null)
    {
        CriterionCode = criterionCode;
        Title = title;
        CheckType = checkType;
        Verdict = verdict;
        Evidence = evidence;
        StudentResponse = studentResponse;
        ReferenceResponse = referenceResponse;
    }

    public string CriterionCode { get; }
    public string Title { get; }
    public string CheckType { get; }
    public CriterionVerdict Verdict { get; }
    public string? Evidence { get; }
    public string? StudentResponse { get; }
    public string? ReferenceResponse { get; }
    public bool IsPass => Verdict == CriterionVerdict.Pass;
    public bool IsFail => Verdict == CriterionVerdict.Fail;
    public bool IsNeedsReview => Verdict == CriterionVerdict.NeedsReview;
    public bool HasEvidence => !string.IsNullOrWhiteSpace(Evidence);
    public bool HasNoEvidence => !HasEvidence;
    public bool HasWrittenResponse => StudentResponse is not null && ReferenceResponse is not null;

    [ObservableProperty]
    public partial string TeacherDecision { get; set; } = "Awaiting review";

    [RelayCommand]
    private void MarkCompetent() => TeacherDecision = "Competent";

    [RelayCommand]
    private void MarkNotYetCompetent() => TeacherDecision = "Not yet competent";
}
