using System.Text.Json;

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
public sealed class SettingsTrustNotice(
    ISettingsStore settings,
    IDialogService dialogs,
    ILogger<SettingsTrustNotice> logger) : ITrustNotice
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

    /// <inheritdoc />
    public async Task<bool> AcknowledgeAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            if ((await settings.LoadAsync(cancellationToken)).TrustNoticeAcknowledged == true)
            {
                return true;
            }
        }
        catch (Exception exception) when (exception is JsonFileException or IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(exception, "Couldn't read whether the trust notice was confirmed");
        }

        if (!await dialogs.ConfirmAsync(DialogTitle, Message, ContinueButton, CancelButton))
        {
            return false;
        }

        try
        {
            await settings.UpdateAsync(file => file with { TrustNoticeAcknowledged = true }, cancellationToken);
            logger.LogInformation("The trust notice was confirmed");
        }
        catch (Exception exception) when (exception is JsonFileException or JsonException or IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(exception, "Couldn't remember that the trust notice was confirmed");
        }

        return true;
    }
}