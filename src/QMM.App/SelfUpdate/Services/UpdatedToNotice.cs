using Microsoft.Extensions.Logging;

using QMM.App.Dialogs.Abstractions;
using QMM.App.SelfUpdate.Abstractions;
using QMM.App.Startup.Models;

namespace QMM.App.SelfUpdate.Services;

/// <summary>
/// <see cref="IUpdatedToNotice" /> on <see cref="StartupOptions.UpdatedToVersion" />, which <c>Program</c> fills from
/// Velopack's <c>OnRestarted</c> hook. That hook runs only in the run right after an update, so the notice shows once.
/// </summary>
public sealed class UpdatedToNotice(StartupOptions options, IDialogService dialogs, ILogger<UpdatedToNotice> logger) : IUpdatedToNotice
{
    /// <summary>
    /// The notice's title.
    /// </summary>
    public const string Title = "QMM updated";

    /// <inheritdoc />
    public Task ShowAsync()
    {
        if (options.UpdatedToVersion is not { } version)
        {
            return Task.CompletedTask;
        }

        if (logger.IsEnabled(LogLevel.Information))
        {
            logger.LogInformation("QMM restarted after updating to {Version}", version);
        }

        return dialogs.ShowMessageAsync(Title, $"Updated to {version}.");
    }
}