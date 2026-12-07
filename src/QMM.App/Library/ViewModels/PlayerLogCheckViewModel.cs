using System.Globalization;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using QMM.App.Dialogs.ViewModels;
using QMM.App.Library.Abstractions;
using QMM.App.Shell.Abstractions;
using QMM.Core.LoadFailures.Models;

namespace QMM.App.Library.ViewModels;

/// <summary>
/// The Player.log check dialog: the mods that failed to load at the last game start, each with the log's reason, a
/// hint and Show mod, plus Open Player.log. Its result is the folder of the mod to show, or none.
/// </summary>
public sealed partial class PlayerLogCheckViewModel : DialogViewModel<string>
{
    /// <summary>
    /// The hint for a failed mod that is no longer in the mods folder.
    /// </summary>
    public const string NotInstalledHint = "This folder is no longer in the mods folder.";

    /// <summary>
    /// The hint for a failed mod without other problems.
    /// </summary>
    public const string DefaultHint = "Check that the mods it needs are active and load before it, or look for a newer version.";

    private readonly ILogFileOpener _logFiles;
    private readonly string? _logPath;

    /// <summary>
    /// Creates the dialog for <paramref name="report" />; <paramref name="rows" /> are the library's rows, which give
    /// the titles and the hints (the scan's other problems with the mod). A failure's folder is matched to a row with
    /// <paramref name="folderComparison" />, the OS's path comparison.
    /// </summary>
    public PlayerLogCheckViewModel(
        PlayerLogReport report,
        IReadOnlyList<ModRowViewModel> rows,
        ILogFileOpener logFiles,
        IModDisplayFormatter formatter,
        StringComparison folderComparison)
    {
        ArgumentNullException.ThrowIfNull(report);
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentNullException.ThrowIfNull(logFiles);
        ArgumentNullException.ThrowIfNull(formatter);
        _logFiles = logFiles;
        _logPath = report.Path;
        Failures = [.. report.Failures.Select(failure =>
        {
            var row = rows.FirstOrDefault(item => string.Equals(item.Folder, failure.Folder, folderComparison));
            return new PlayerLogFailureViewModel(
                row?.Folder ?? failure.Folder,
                row?.Title ?? failure.Folder,
                failure.Reason,
                row is null ? NotInstalledHint : row.Problems ?? DefaultHint,
                row is not null,
                folder => Close(folder));
        })];
        Heading = Failures.Count switch
        {
            0 => "Player.log check",
            1 => "1 mod failed to load at the last game start",
            var count => string.Create(CultureInfo.CurrentCulture, $"{count} mods failed to load at the last game start"),
        };
        Subtitle = $"Player.log written at the last game start: {formatter.FormatLocalTime(report.LoggedAt)}. Only load failures are read; QMM never changes this file.";
        OpenPlayerLogCommand = new AsyncRelayCommand(OpenPlayerLogAsync, () => _logPath is not null);
        CloseCommand = new RelayCommand(() => Close(null));
    }

    /// <inheritdoc />
    public override string Title => "Player.log check";

    /// <summary>
    /// How many mods failed, or "Player.log check" when none did.
    /// </summary>
    public string Heading { get; }

    /// <summary>
    /// When the log was written, and that QMM only reads it.
    /// </summary>
    public string Subtitle { get; }

    /// <summary>
    /// The mods that failed to load, in log order.
    /// </summary>
    public IReadOnlyList<PlayerLogFailureViewModel> Failures { get; }

    /// <summary>
    /// Whether no mod failed.
    /// </summary>
    public bool HasNoFailures => Failures.Count == 0;

    /// <summary>
    /// Why Player.log couldn't be opened, or <see langword="null" />.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasOpenError))]
    public partial string? OpenError { get; private set; }

    /// <summary>
    /// Whether <see cref="OpenError" /> is shown.
    /// </summary>
    public bool HasOpenError => OpenError is not null;

    /// <summary>
    /// Opens Player.log in the default text editor.
    /// </summary>
    public IAsyncRelayCommand OpenPlayerLogCommand { get; }

    /// <summary>
    /// Closes the dialog.
    /// </summary>
    public IRelayCommand CloseCommand { get; }

    private async Task OpenPlayerLogAsync()
    {
        OpenError = null;
        OpenError = await _logFiles.TryOpenAsync(_logPath!);
    }
}