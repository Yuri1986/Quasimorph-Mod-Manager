using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using QMM.App.Dialogs.ViewModels;
using QMM.Core.Queue.Abstractions;
using QMM.Core.Queue.Models;

namespace QMM.App.Queue.ViewModels;

/// <summary>
/// The Add by ID/URL dialog: one box for Workshop IDs and URLs (items or collections) and GitHub repository URLs
/// (newline or comma separated), with a live list of the lines that can't be added and why. Its result is every
/// classified line; closing it or "Cancel" gives none.
/// </summary>
public sealed partial class AddByIdViewModel : DialogViewModel<IReadOnlyList<ClassifiedInput>>
{
    private readonly IModInputClassifier _classifier;
    private IReadOnlyList<ClassifiedInput> _inputs = [];

    public AddByIdViewModel(IModInputClassifier classifier)
    {
        ArgumentNullException.ThrowIfNull(classifier);
        _classifier = classifier;
        AddCommand = new RelayCommand(() => Close(_inputs), () => UsableCount > 0);
        CancelCommand = new RelayCommand(() => Close(null));
    }

    /// <inheritdoc />
    public override string Title => "Add by ID or URL";

    /// <summary>
    /// What the dialog asks.
    /// </summary>
    public string Message { get; } =
        "Paste Steam Workshop IDs or URLs of items or collections, or GitHub repository URLs, one per line or separated by commas. They join the download queue; nothing downloads until you click \"Download queue\".";

    /// <summary>
    /// What the user typed.
    /// </summary>
    [ObservableProperty]
    public partial string Text { get; set; } = string.Empty;

    /// <summary>
    /// How many lines can be added.
    /// </summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AddCommand))]
    public partial int UsableCount { get; private set; }

    /// <summary>
    /// The lines that can't be added, each with its reason.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasRejections))]
    public partial IReadOnlyList<string> Rejections { get; private set; } = [];

    /// <summary>
    /// Whether <see cref="Rejections" /> is shown.
    /// </summary>
    public bool HasRejections => Rejections.Count > 0;

    /// <summary>
    /// Closes the dialog with the classified lines; available while at least one line can be added.
    /// </summary>
    public IRelayCommand AddCommand { get; }

    /// <summary>
    /// Adds nothing.
    /// </summary>
    public IRelayCommand CancelCommand { get; }

    partial void OnTextChanged(string value)
    {
        _inputs = _classifier.Classify(value ?? string.Empty);
        UsableCount = _inputs.Count(input => input.Kind != ModInputKind.Rejected);
        Rejections = [.. _inputs.Where(input => input.Kind == ModInputKind.Rejected).Select(input => $"{input.Text}: {input.Reason}")];
    }
}