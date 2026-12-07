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
    public QmmUpdateChannel Resolve(QmmUpdateChannel setting, string runningVersion)
    {
        var own = KindOf(runningVersion) switch
        {
            ReleaseKind.Stable or ReleaseKind.NotAVersion => QmmUpdateChannel.Stable,
            ReleaseKind.ReleaseCandidate => QmmUpdateChannel.ReleaseCandidate,
            _ => QmmUpdateChannel.Developer,
        };
        return own > setting ? own : setting;
    }

    /// <inheritdoc />
    public bool Offers(QmmUpdateChannel channel, string version) => KindOf(version) switch
    {
        ReleaseKind.Stable => true,
        ReleaseKind.ReleaseCandidate => channel == QmmUpdateChannel.ReleaseCandidate,
        ReleaseKind.Developer => channel == QmmUpdateChannel.Developer,
        _ => false,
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