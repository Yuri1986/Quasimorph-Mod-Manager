using QMM.App.Library.ViewModels;
using QMM.App.Startup.Abstractions;

namespace QMM.App.Startup.Services;

/// <summary>
/// The startup step that scans the mods folder into the library (<see cref="LibraryViewModel.LoadOnStartupAsync" />).
/// It runs again after the first-run wizard was finished, because the scan is skipped while the settings are invalid.
/// </summary>
public sealed class LibraryStartupStep : IStartupStep
{
    private readonly LibraryViewModel _library;

    public LibraryStartupStep(LibraryViewModel library)
    {
        ArgumentNullException.ThrowIfNull(library);
        _library = library;
    }

    /// <inheritdoc />
    public string Name => "library scan";

    /// <inheritdoc />
    public bool RunsAfterFirstRunWizard => true;

    /// <inheritdoc />
    public Task RunAsync(CancellationToken cancellationToken = default) => _library.LoadOnStartupAsync(cancellationToken);
}