using System.Runtime.InteropServices;

using QMM.Core.Host.Abstractions;

namespace QMM.Platform.Shared.Host.Services;

/// <summary>
/// <see cref="IRuntimeInfo" /> backed by <see cref="RuntimeInformation" />.
/// </summary>
public sealed class RuntimeInfo : IRuntimeInfo
{
    /// <inheritdoc />
    public string OSDescription => RuntimeInformation.OSDescription;

    /// <inheritdoc />
    public string RuntimeIdentifier => RuntimeInformation.RuntimeIdentifier;

    /// <inheritdoc />
    public string FrameworkDescription => RuntimeInformation.FrameworkDescription;
}