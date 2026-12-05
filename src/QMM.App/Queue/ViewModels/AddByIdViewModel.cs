using System.Globalization;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using QMM.App.Dialogs.ViewModels;
using QMM.App.Queue.Models;
using QMM.Core.Queue.Abstractions;
using QMM.Core.Queue.Models;

namespace QMM.App.Queue.ViewModels;

/// <summary>
/// The Add by link or ID dialog: one box for Workshop IDs and links (items or collections) and GitHub repository
/// links, one per line (commas also separate), with a live preview of how each line was read. Its result is every
/// classified line; closing it or "Cancel" gives none. "Add and download all" also sets <see cref="DownloadNow" />.
/// </summary>
public sealed partial class AddByIdViewModel : DialogViewModel<IReadOnlyList<ClassifiedInput>>
{
    /// <summary>
    /// The preview note of a Workshop line.
    /// </summary>
    public const string WorkshopNote = "Workshop item or collection";

    /// <summary>
    /// The preview note of a GitHub line.
    /// </summary>
    public const string GitHubNote = "GitHub repository";

    private readonly IModInputClassifier _classifier;
    private IReadOnlyList<ClassifiedInput> _inputs = [];

    public AddByIdViewModel(IModInputClassifier classifier)
    {
        ArgumentNullException.ThrowIfNull(classifier);
        _classifier = classifier;
        AddCommand = new RelayCommand(() => Close(_inputs), () => UsableCount > 0);
        AddAndDownloadCommand = new RelayCommand(
            () =>
            {
                DownloadNow = true;
                Close(_inputs);
            },
            () => UsableCount > 0);
        CancelCommand = new RelayCommand(() => Close(null));
    }

    /// <inheritdoc />
    public override string Title => "Add by link or ID";

    /// <summary>
    /// What the dialog asks.
    /// </summary>
    public string Message { get; } =
        "Paste one link or ID per line: Workshop items, Workshop collections, GitHub repositories.";

    /// <summary>
    /// What the user typed.
    /// </summary>
    [ObservableProperty]
    public partial string Text { get; set; } = string.Empty;

    /// <summary>
    /// How many lines can be added.
    /// </summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AddCommand), nameof(AddAndDownloadCommand))]
    public partial int UsableCount { get; private set; }

    /// <summary>
    /// How each line was read, in order.
    /// </summary>
    [ObservableProperty]
    public partial IReadOnlyList<AddByIdPreviewLine> Lines { get; private set; } = [];

    /// <summary>
    /// One line above the preview: how many lines can be added and how many are skipped.
    /// </summary>
    [ObservableProperty]
    public partial string Summary { get; private set; } = string.Empty;

    /// <summary>
    /// Whether the user chose "Add and download all".
    /// </summary>
    public bool DownloadNow { get; private set; }

    /// <summary>
    /// "Add to queue": closes the dialog with the classified lines; available while at least one line can be added.
    /// </summary>
    public IRelayCommand AddCommand { get; }

    /// <summary>
    /// "Add and download all": as <see cref="AddCommand" />, then the queue downloads.
    /// </summary>
    public IRelayCommand AddAndDownloadCommand { get; }

    /// <summary>
    /// Adds nothing.
    /// </summary>
    public IRelayCommand CancelCommand { get; }

    partial void OnTextChanged(string value)
    {
        _inputs = _classifier.Classify(value ?? string.Empty);
        UsableCount = _inputs.Count(input => input.Kind != ModInputKind.Rejected);
        Lines = [.. _inputs.Select(Preview)];
        var skipped = _inputs.Count - UsableCount;
        Summary = _inputs.Count == 0
            ? string.Empty
            : string.Create(
                CultureInfo.CurrentCulture,
                $"{UsableCount} of {_inputs.Count} {(_inputs.Count == 1 ? "line" : "lines")} can be added{(skipped > 0 ? $", {skipped} skipped" : string.Empty)}.");
    }

    private static AddByIdPreviewLine Preview(ClassifiedInput input) => input.Kind switch
    {
        ModInputKind.Workshop => new AddByIdPreviewLine(
            string.Create(CultureInfo.InvariantCulture, $"Workshop {input.WorkshopId}"), WorkshopNote, input.Kind),
        ModInputKind.GitHub => new AddByIdPreviewLine(
            input.GitHub is { } repo ? $"{repo.Owner}/{repo.Repository}" : input.Text, GitHubNote, input.Kind),
        _ => new AddByIdPreviewLine(input.Text, $"Skipped: {input.Reason}", input.Kind),
    };
}