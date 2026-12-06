using Microsoft.Extensions.Logging;

using QMM.App.Dialogs.Abstractions;
using QMM.App.SelfUpdate.Abstractions;
using QMM.App.Startup.Models;

namespace QMM.App.SelfUpdate.Services;

/// <summary>
/// <see cref="IUpdatedToNotice" /> on <see cref="StartupOptions.UpdatedToVersion" />, which <c>Program</c> fills from
/// Velopack's <c>OnRestarted</c> hook. That hook runs only in the run right after an update, so the notice shows once.
/// </summary>
public sealed class UpdatedToNotice : IUpdatedToNotice
{
    /// <summary>
    /// The notice's title.
    /// </summary>
    public const string Title = "QMM updated";

    private readonly StartupOptions _options;
    private readonly IDialogService _dialogs;
    private readonly ILogger<UpdatedToNotice> _logger;

    public UpdatedToNotice(StartupOptions options, IDialogService dialogs, ILogger<UpdatedToNotice> logger)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(logger);
        _options = options;
        _dialogs = dialogs;
        _logger = logger;
    }

    /// <inheritdoc />
    public Task ShowAsync()
    {
        if (_options.UpdatedToVersion is not { } version)
        {
            return Task.CompletedTask;
        }

        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("QMM restarted after updating to {Version}", version);
        }

        return _dialogs.ShowMessageAsync(Title, $"Updated to {version}.");
    }
}