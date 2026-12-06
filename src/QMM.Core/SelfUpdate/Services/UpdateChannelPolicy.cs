using QMM.Core.SelfUpdate.Abstractions;
using QMM.Core.Settings.Models;
using QMM.Core.Versioning.Abstractions;

namespace QMM.Core.SelfUpdate.Services;

/// <summary>
/// <see cref="IUpdateChannelPolicy" /> on the first identifier of a version's pre-release label.
/// </summary>
public sealed class UpdateChannelPolicy : IUpdateChannelPolicy
{
    private readonly ISemanticVersionComparer _versions;

    public UpdateChannelPolicy(ISemanticVersionComparer versions)
    {
        ArgumentNullException.ThrowIfNull(versions);
        _versions = versions;
    }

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

    private ReleaseKind KindOf(string version)
    {
        if (!_versions.TryCompare(version, version, out _))
        {
            return ReleaseKind.NotAVersion;
        }

        if (!_versions.IsPreRelease(version))
        {
            return ReleaseKind.Stable;
        }

        var withoutBuild = version.Split('+')[0];
        var label = withoutBuild[(withoutBuild.IndexOf('-', StringComparison.Ordinal) + 1)..].Split('.')[0];
        return label switch
        {
            "rc" => ReleaseKind.ReleaseCandidate,
            "dev" => ReleaseKind.Developer,
            _ => ReleaseKind.OtherPreRelease,
        };
    }

    private enum ReleaseKind
    {
        NotAVersion,
        Stable,
        ReleaseCandidate,
        Developer,
        OtherPreRelease,
    }
}