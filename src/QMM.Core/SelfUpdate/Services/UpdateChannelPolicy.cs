using QMM.Core.SelfUpdate.Abstractions;
using QMM.Core.Settings.Models;
using QMM.Core.Versioning.Models;

namespace QMM.Core.SelfUpdate.Services;

/// <summary>
/// <see cref="IUpdateChannelPolicy" /> on the first identifier of a version's pre-release label
/// (<see cref="SemanticVersion.PreRelease" />).
/// </summary>
public sealed class UpdateChannelPolicy : IUpdateChannelPolicy
{
    /// <inheritdoc />
    public IReadOnlyList<string> Eligible(QmmUpdateChannel channel, IEnumerable<string> tags)
    {
        ArgumentNullException.ThrowIfNull(tags);
        var kinds = tags.Select(tag => (Tag: tag, Kind: KindOf(tag))).ToList();
        foreach (var group in PreferenceOf(channel))
        {
            var eligible = kinds.Where(entry => group.Contains(entry.Kind)).Select(entry => entry.Tag).ToList();
            if (eligible.Count > 0)
            {
                return eligible;
            }
        }

        return [];
    }

    // The groups of kinds a channel takes, most preferred first.
    private static ReleaseKind[][] PreferenceOf(QmmUpdateChannel channel) => channel switch
    {
        QmmUpdateChannel.Stable => [[ReleaseKind.Stable], [ReleaseKind.ReleaseCandidate], [ReleaseKind.Developer]],
        QmmUpdateChannel.ReleaseCandidate => [[ReleaseKind.Stable, ReleaseKind.ReleaseCandidate], [ReleaseKind.Developer]],
        _ => [[ReleaseKind.Stable, ReleaseKind.ReleaseCandidate, ReleaseKind.Developer]],
    };

    private static ReleaseKind KindOf(string version) =>
        !SemanticVersion.TryParse(version, out var parsed) ? ReleaseKind.NotAVersion
        : !parsed.IsPreRelease ? ReleaseKind.Stable
        : parsed.PreRelease[0] switch
        {
            "rc" => ReleaseKind.ReleaseCandidate,
            "dev" => ReleaseKind.Developer,
            _ => ReleaseKind.OtherPreRelease,
        };

    private enum ReleaseKind
    {
        NotAVersion,
        Stable,
        ReleaseCandidate,
        Developer,
        OtherPreRelease,
    }
}