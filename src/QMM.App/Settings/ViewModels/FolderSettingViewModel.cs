using System.Globalization;
using System.Windows.Input;

using CommunityToolkit.Mvvm.Input;

using QMM.App.Dialogs.Abstractions;
using QMM.App.Settings.Models;
using QMM.App.Shell.Abstractions;
using QMM.Core.GameDetection.Models;
using QMM.Core.Settings.Models;

namespace QMM.App.Settings.ViewModels;

/// <summary>
/// A folder setting: a path box with a folder picker, "Detect again" for settings with a detector, a candidate list
/// when detection found several folders, and "Create folder" when the validator offers to create it.
/// </summary>
public sealed class FolderSettingViewModel : TextSettingViewModel
{
    private readonly AsyncRelayCommand _openCommand;
    private readonly IFilePickerService _picker;
    private readonly Func<CancellationToken, Task<IReadOnlyList<DetectedFolder>>>? _detector;
    private bool _settingFromCandidate;

    /// <summary>
    /// Creates the editor.
    /// </summary>
    /// <param name="key">The setting.</param>
    /// <param name="displayName">The setting's name as shown.</param>
    /// <param name="accessor">How the setting is read and written.</param>
    /// <param name="picker">The folder picker.</param>
    /// <param name="folders">Opens the folder in the file manager.</param>
    /// <param name="detector">Finds candidate folders, or <see langword="null" /> for a setting without detection.</param>
    public FolderSettingViewModel(
        SettingKey key,
        string displayName,
        TextSettingAccessor accessor,
        IFilePickerService picker,
        IFolderOpener folders,
        Func<CancellationToken, Task<IReadOnlyList<DetectedFolder>>>? detector)
        : base(key, displayName, accessor)
    {
        ArgumentNullException.ThrowIfNull(picker);
        ArgumentNullException.ThrowIfNull(folders);
        _picker = picker;
        _openCommand = new AsyncRelayCommand(
            () => OpenAsync(folders),
            () => IsValid && Text.Trim().Length > 0);
        _detector = detector;
        BrowseCommand = new AsyncRelayCommand(BrowseAsync);
        DetectCommand = new AsyncRelayCommand(() => DetectAsync(DetectMode.Overwrite), () => _detector is not null);
        CreateFolderCommand = new RelayCommand(() => CreateFolderRequested?.Invoke(this, EventArgs.Empty));
    }

    /// <summary>
    /// Raised when the user clicks "Create folder"; the form creates <see cref="CreatableFolder" />.
    /// </summary>
    public event EventHandler? CreateFolderRequested;

    /// <summary>
    /// Opens the folder picker.
    /// </summary>
    public ICommand BrowseCommand { get; }

    /// <summary>
    /// Opens the folder in the box in the file manager; available while it is valid and not empty.
    /// </summary>
    public IAsyncRelayCommand OpenCommand => _openCommand;

    /// <inheritdoc />
    public override bool IsWarning => IsValid && NeedsPick;

    /// <summary>
    /// "Detect again": runs the detector and takes what it finds.
    /// </summary>
    public IAsyncRelayCommand DetectCommand { get; }

    /// <summary>
    /// "Create folder".
    /// </summary>
    public ICommand CreateFolderCommand { get; }

    /// <summary>
    /// Whether the setting has a detector, so "Detect again" is shown.
    /// </summary>
    public bool CanDetect => _detector is not null;

    /// <summary>
    /// The folders found by the last detection.
    /// </summary>
    public IReadOnlyList<DetectedFolder> Candidates
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
            {
                OnPropertyChanged(nameof(HasSeveralCandidates));
            }
        }
    } = [];

    /// <summary>
    /// Whether the candidate list is shown.
    /// </summary>
    public bool HasSeveralCandidates => Candidates.Count > 1;

    /// <summary>
    /// The candidate picked from the list; picking one puts its path in the box.
    /// </summary>
    public DetectedFolder? SelectedCandidate
    {
        get;
        set
        {
            if (SetProperty(ref field, value) && value is not null)
            {
                _settingFromCandidate = true;
                try
                {
                    Text = value.Path;
                }
                finally
                {
                    _settingFromCandidate = false;
                }

                NeedsPick = false;
                CommitEdit();
            }
        }
    }

    /// <summary>
    /// Whether detection found several folders and the user hasn't picked one yet (⚠).
    /// </summary>
    public bool NeedsPick
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
            {
                OnStatusChanged();
                UpdatePickReason();
            }
        }
    }

    /// <summary>
    /// The folder the validator offers to create, or <see langword="null" />.
    /// </summary>
    public string? CreatableFolder
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
            {
                OnPropertyChanged(nameof(CanCreateFolder));
            }
        }
    }

    /// <summary>
    /// Whether "Create folder" is shown.
    /// </summary>
    public bool CanCreateFolder => CreatableFolder is not null;

    /// <inheritdoc />
    public override string StatusSymbol => !IsValid ? "✗" : NeedsPick ? "⚠" : "✓";

    /// <summary>
    /// Runs the detector. With <see cref="DetectMode.Overwrite" />, or when the box is empty, the first candidate goes
    /// in the box; with several candidates the status is ⚠ until the user picks one.
    /// </summary>
    public async Task DetectAsync(DetectMode mode, CancellationToken cancellationToken = default)
    {
        if (_detector is null)
        {
            return;
        }

        var candidates = await _detector(cancellationToken);
        Candidates = candidates;
        if (candidates.Count == 0 || (mode == DetectMode.FillEmpty && Text.Length > 0))
        {
            NeedsPick = false;
            return;
        }

        _settingFromCandidate = true;
        try
        {
            Text = candidates[0].Path;
        }
        finally
        {
            _settingFromCandidate = false;
        }

        NeedsPick = candidates.Count > 1;
        CommitEdit();
    }

    /// <inheritdoc />
    public override void ShowValidation(SettingValidationResult result)
    {
        base.ShowValidation(result);
        CreatableFolder = result.IsValid ? null : result.CreatableFolder;
        UpdatePickReason();
        _openCommand.NotifyCanExecuteChanged();
    }

    /// <inheritdoc />
    protected override void OnTextChanged()
    {
        if (!_settingFromCandidate)
        {
            NeedsPick = false;
        }
    }

    private void UpdatePickReason()
    {
        if (IsValid)
        {
            Reason = NeedsPick
                ? string.Create(CultureInfo.InvariantCulture, $"{Candidates.Count} folders found; pick one.")
                : null;
        }
    }

    private async Task BrowseAsync()
    {
        var picked = await _picker.PickFolderAsync($"Choose the {DisplayName}", Text.Length > 0 ? Text : null);
        if (picked is not null)
        {
            Text = picked;
            CommitEdit();
        }
    }

    // The status may still be waiting for typing to pause: commit first, so a folder that just became invalid isn't
    // opened.
    private async Task OpenAsync(IFolderOpener folders)
    {
        CommitEdit();
        if (IsValid && Text.Trim().Length > 0)
        {
            await folders.OpenAsync(Text.Trim(), DisplayName.ToLowerInvariant());
        }
    }
}