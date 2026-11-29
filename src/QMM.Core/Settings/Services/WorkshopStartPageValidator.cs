using QMM.Core.Settings.Models;

namespace QMM.Core.Settings.Services;

/// <summary>
/// Workshop browser start page: an http(s) URL on <c>steamcommunity.com</c>.
/// </summary>
public sealed class WorkshopStartPageValidator : SettingValidatorBase
{
    private const string SteamCommunityHost = "steamcommunity.com";

    /// <inheritdoc />
    public override SettingKey Key => SettingKey.WorkshopStartPage;

    /// <inheritdoc />
    protected override string DisplayName => "Workshop browser start page";

    /// <inheritdoc />
    public override SettingValidationResult Validate(QmmSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        var page = settings.WorkshopStartPage;
        return string.IsNullOrWhiteSpace(page)
            ? Invalid("not set")
            : Uri.TryCreate(page, UriKind.Absolute, out var uri)
            && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp)
            && string.Equals(uri.Host, SteamCommunityHost, StringComparison.OrdinalIgnoreCase)
                ? Valid()
                : Invalid($"{page} isn't a steamcommunity.com URL");
    }
}