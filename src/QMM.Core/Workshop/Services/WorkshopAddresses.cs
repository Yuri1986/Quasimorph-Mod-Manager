using System.Globalization;

using QMM.Core.Workshop.Abstractions;

namespace QMM.Core.Workshop.Services;

/// <summary>
/// <see cref="IWorkshopAddresses" /> on <c>https://steamcommunity.com</c>.
/// </summary>
public sealed class WorkshopAddresses : IWorkshopAddresses
{
    /// <inheritdoc />
    public Uri DetailPage(ulong id) =>
        new(string.Create(CultureInfo.InvariantCulture, $"https://steamcommunity.com/sharedfiles/filedetails/?id={id}"));

    /// <inheritdoc />
    public Uri ChangeNotesPage(ulong id) =>
        new(string.Create(CultureInfo.InvariantCulture, $"https://steamcommunity.com/sharedfiles/filedetails/changelog/{id}"));

    /// <inheritdoc />
    public Uri ProfilePage(ulong steamId) =>
        new(string.Create(CultureInfo.InvariantCulture, $"https://steamcommunity.com/profiles/{steamId}"));

    /// <inheritdoc />
    public Uri ProfileXml(ulong steamId) =>
        new(string.Create(CultureInfo.InvariantCulture, $"https://steamcommunity.com/profiles/{steamId}/?xml=1"));
}