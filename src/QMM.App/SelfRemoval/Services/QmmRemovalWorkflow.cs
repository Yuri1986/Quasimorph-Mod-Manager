using Microsoft.Extensions.Logging;

using QMM.App.Dialogs.Abstractions;
using QMM.App.Lifetime.Abstractions;
using QMM.App.SelfRemoval.Abstractions;
using QMM.App.SelfRemoval.ViewModels;
using QMM.Core.SelfRemoval.Abstractions;
using QMM.Core.SelfRemoval.Exceptions;
using QMM.Core.SelfRemoval.Models;

namespace QMM.App.SelfRemoval.Services;

/// <summary>
/// <see cref="IQmmRemovalWorkflow" />: the installer's uninstaller on Windows (after a confirmation), the removal
/// dialog on Linux, and an explanation for a portable copy, which has nothing to uninstall. A Linux removal that got
/// past the desktop entries but couldn't delete everything says what remains and still closes QMM.
/// </summary>
public sealed class QmmRemovalWorkflow : IQmmRemovalWorkflow
{
    private const string ModsStay = "Installed mods stay in the game folder.";

    private readonly IQmmRemoval _removal;
    private readonly IDialogService _dialogs;
    private readonly IApplicationLifetimeService _lifetime;
    private readonly ILogger<QmmRemovalWorkflow> _logger;

    public QmmRemovalWorkflow(
        IQmmRemoval removal,
        IDialogService dialogs,
        IApplicationLifetimeService lifetime,
        ILogger<QmmRemovalWorkflow> logger)
    {
        ArgumentNullException.ThrowIfNull(removal);
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(lifetime);
        ArgumentNullException.ThrowIfNull(logger);
        _removal = removal;
        _dialogs = dialogs;
        _lifetime = lifetime;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task RunAsync()
    {
        var options = _removal.GetOptions();
        switch (options.Kind)
        {
            case QmmRemovalKind.Uninstaller:
                await UninstallAsync();
                break;
            case QmmRemovalKind.InApp:
                await RemoveInAppAsync(options);
                break;
            default:
                await _dialogs.ShowMessageAsync("Remove QMM from this computer", PortableMessage(options));
                break;
        }
    }

    private static string PortableMessage(QmmRemovalOptions options)
    {
        var message = "This copy of QMM wasn't installed, so there is nothing to uninstall. To remove it, close QMM "
            + $"and delete its folder:\n{options.ApplicationLocation}";
        if (options.DataFolder is { } dataFolder)
        {
            message += "\n\nQMM's data (settings, logs, mod lists, SteamCMD, browser profile) is in:\n"
                + $"{dataFolder}\nDelete it too if you don't want to keep it.";
        }

        return message + $" {ModsStay}";
    }

    private async Task UninstallAsync()
    {
        var confirmed = await _dialogs.ConfirmAsync(
            "Remove QMM from this computer?",
            "QMM closes and its uninstaller opens. The uninstaller removes QMM and its shortcuts, and asks whether to "
            + $"delete QMM's data too. {ModsStay}",
            "Uninstall",
            "Cancel");
        if (!confirmed)
        {
            return;
        }

        if (await TryRemoveAsync(QmmRemovalRequest.KeepData, "Can't start the uninstaller"))
        {
            _lifetime.Shutdown();
        }
    }

    private async Task RemoveInAppAsync(QmmRemovalOptions options)
    {
        if (await _dialogs.ShowDialogAsync(new RemoveQmmDialogViewModel(options)) is not { } request)
        {
            return;
        }

        try
        {
            if (!await TryRemoveAsync(request, "Can't remove QMM"))
            {
                return;
            }
        }
        catch (QmmRemovalIncompleteException exception)
        {
            // The entries are gone and the data may be half deleted, so QMM doesn't go on running on it.
            _logger.LogError(exception, "QMM was only partly removed");
            await _dialogs.ShowErrorAsync("QMM was only partly removed", $"{exception.Message}\n\nQMM closes now.");
            _lifetime.Shutdown();
            return;
        }

        var closing = "QMM's desktop entries are gone";
        closing += request.DeleteData ? ", and so is its data" : string.Empty;
        closing += ". QMM closes now.";
        if (options.AppImageFile is null)
        {
            closing += $" Delete its folder to finish: {options.ApplicationLocation}";
        }

        await _dialogs.ShowMessageAsync("QMM has been removed", closing);
        _lifetime.Shutdown();
    }

    private async Task<bool> TryRemoveAsync(QmmRemovalRequest request, string failureTitle)
    {
        try
        {
            await _removal.RemoveAsync(request);
            return true;
        }
        catch (Exception exception) when (exception is (IOException and not QmmRemovalIncompleteException) or UnauthorizedAccessException)
        {
            _logger.LogError(exception, "Couldn't remove QMM");
            await _dialogs.ShowErrorAsync(failureTitle, exception.Message);
            return false;
        }
    }
}