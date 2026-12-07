using Microsoft.Extensions.Logging;

using QMM.App.Dialogs.Abstractions;
using QMM.App.Library.Abstractions;
using QMM.App.Library.ViewModels;
using QMM.App.Operations.Abstractions;
using QMM.App.Operations.Models;
using QMM.App.Shell.Abstractions;
using QMM.Core.AppData.Abstractions;
using QMM.Core.LoadFailures.Abstractions;
using QMM.Core.LoadFailures.Models;
using QMM.Core.Operations.Abstractions;
using QMM.Core.Operations.Models;

namespace QMM.App.Library.Services;

/// <summary>
/// <see cref="IPlayerLogCheckWorkflow" /> on <see cref="IPlayerLogReader" />, the operation guard and preflight, and
/// <see cref="IDialogService" />.
/// </summary>
public sealed class PlayerLogCheckWorkflow : IPlayerLogCheckWorkflow
{
    private readonly IOperationGuard _guard;
    private readonly IOperationPreflight _preflight;
    private readonly IPlayerLogReader _playerLog;
    private readonly IDialogService _dialogs;
    private readonly ILogFileOpener _logFiles;
    private readonly IModDisplayFormatter _formatter;
    private readonly IAppDataLocation _location;
    private readonly ILogger<PlayerLogCheckWorkflow> _logger;

    public PlayerLogCheckWorkflow(
        IOperationGuard guard,
        IOperationPreflight preflight,
        IPlayerLogReader playerLog,
        IDialogService dialogs,
        ILogFileOpener logFiles,
        IModDisplayFormatter formatter,
        IAppDataLocation location,
        ILogger<PlayerLogCheckWorkflow> logger)
    {
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentNullException.ThrowIfNull(preflight);
        ArgumentNullException.ThrowIfNull(playerLog);
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(logFiles);
        ArgumentNullException.ThrowIfNull(formatter);
        ArgumentNullException.ThrowIfNull(location);
        ArgumentNullException.ThrowIfNull(logger);
        _guard = guard;
        _preflight = preflight;
        _playerLog = playerLog;
        _dialogs = dialogs;
        _logFiles = logFiles;
        _formatter = formatter;
        _location = location;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<PlayerLogReport?> ReadQuietlyAsync(CancellationToken cancellationToken = default)
    {
        if (!(await _preflight.CheckAsync(Operation.LoadFailurePanel, cancellationToken)).CanStart)
        {
            return null;
        }

        try
        {
            return await _playerLog.ReadAsync(cancellationToken);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(exception, "Couldn't read Player.log; load failures aren't shown");
            return null;
        }
    }

    /// <inheritdoc />
    public async Task<string?> CheckAsync(IReadOnlyList<ModRowViewModel> rows, Action<PlayerLogReport?> show)
    {
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentNullException.ThrowIfNull(show);
        if (await _guard.EnsureAsync(Operation.LoadFailurePanel) != GuardDecision.Proceed)
        {
            return null;
        }

        PlayerLogReport? report;
        try
        {
            report = await _playerLog.ReadAsync();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _logger.LogError(exception, "Couldn't read Player.log");
            await _dialogs.ShowErrorAsync("Can't read Player.log", exception.Message);
            return null;
        }

        show(report);
        if (report is null)
        {
            await _dialogs.ShowMessageAsync(
                "Load failures",
                "The game data folder has no Player.log yet. Start the game once, then check again.");
            return null;
        }

        return await _dialogs.ShowDialogAsync(new PlayerLogCheckViewModel(report, rows, _logFiles, _formatter, _location.PathComparison));
    }
}