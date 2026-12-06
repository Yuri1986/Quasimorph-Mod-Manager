using Microsoft.Extensions.Logging;

using QMM.App.Dialogs.Abstractions;
using QMM.App.Import.Abstractions;
using QMM.Core.Settings.Abstractions;
using QMM.Core.Storage.Exceptions;

namespace QMM.App.Import.Services;

/// <summary>
/// <see cref="ITrustNotice" /> that remembers the confirmation as <c>trustNoticeAcknowledged</c> in
/// <c>settings.json</c>. When the file can't be read or written, the notice shows (again) rather than being skipped.
/// </summary>
public sealed class SettingsTrustNotice : ITrustNotice
{
    /// <summary>
    /// The notice's title.
    /// </summary>
    public const string DialogTitle = "Install only mods you trust";

    /// <summary>
    /// The button that goes on with the install.
    /// </summary>
    public const string ContinueButton = "Continue";

    /// <summary>
    /// The button that stops the install.
    /// </summary>
    public const string CancelButton = "Cancel";

    private const string Message =
        "Mods run code with the game's permissions: a mod can read, change or delete your files. Install mods only "
        + "from sources you trust.\n\nThis is true of Workshop items too, but archives and GitHub downloads are where "
        + "a random file is most likely to slip in. QMM shows this notice once.";

    private readonly ISettingsStore _settings;
    private readonly IDialogService _dialogs;
    private readonly ILogger<SettingsTrustNotice> _logger;

    public SettingsTrustNotice(
        ISettingsStore settings,
        IDialogService dialogs,
        ILogger<SettingsTrustNotice> logger)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(logger);
        _settings = settings;
        _dialogs = dialogs;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<bool> AcknowledgeAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            if ((await _settings.LoadAsync(cancellationToken)).TrustNoticeAcknowledged == true)
            {
                return true;
            }
        }
        catch (Exception exception) when (exception is JsonFileException or IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(exception, "Couldn't read whether the trust notice was confirmed");
        }

        if (!await _dialogs.ConfirmAsync(DialogTitle, Message, ContinueButton, CancelButton))
        {
            return false;
        }

        try
        {
            await _settings.UpdateAsync(file => file with { TrustNoticeAcknowledged = true }, cancellationToken);
            _logger.LogInformation("The trust notice was confirmed");
        }
        catch (Exception exception) when (exception is JsonFileException or IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(exception, "Couldn't remember that the trust notice was confirmed");
        }

        return true;
    }
}