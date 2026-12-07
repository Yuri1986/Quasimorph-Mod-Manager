using QMM.Core.Settings.Models;
using QMM.Core.Workshop.Abstractions;

namespace QMM.Core.Settings.Services;

/// <summary>
/// Workshop browser start page: an http(s) URL on <c>steamcommunity.com</c> or <c>www.steamcommunity.com</c>.
/// </summary>
public sealed class WorkshopStartPageValidator : SettingValidatorBase
{
    private readonly IWorkshopUrls _urls;

    public WorkshopStartPageValidator(IWorkshopUrls urls)
    {
        ArgumentNullException.ThrowIfNull(urls);
        _urls = urls;
    }

    /// <inheritdoc />
    public override SettingKey Key => SettingKey.WorkshopStartPage;

    /// <inheritdoc />
    public override string DisplayName => "Workshop browser start page";

    /// <inheritdoc />
    public override SettingValidationResult Validate(QmmSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        var page = settings.WorkshopStartPage;
        return string.IsNullOrWhiteSpace(page)
            ? Invalid("not set")
            : Uri.TryCreate(page, UriKind.Absolute, out var uri)
            && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp)
            && _urls.IsSteamCommunityHost(uri)
                ? Valid()
                : Invalid($"{page} isn't a steamcommunity.com URL");
    }
}