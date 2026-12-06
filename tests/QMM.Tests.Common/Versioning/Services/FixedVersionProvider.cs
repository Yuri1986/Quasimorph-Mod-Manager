using QMM.Core.Versioning.Abstractions;

namespace QMM.Tests.Common.Versioning.Services;

/// <summary>
/// <see cref="IVersionProvider" /> with a fixed version.
/// </summary>
public sealed class FixedVersionProvider : IVersionProvider
{
    public FixedVersionProvider(string version = "1.2.3")
    {
        InformationalVersion = version;
    }

    /// <inheritdoc />
    public string InformationalVersion { get; }
}