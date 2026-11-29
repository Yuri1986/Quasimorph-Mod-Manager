using System.Reflection;

using QMM.Core.Versioning.Abstractions;

namespace QMM.Core.Versioning.Services;

/// <summary>
/// Reads the informational version from the QMM assembly.
/// </summary>
public sealed class AssemblyVersionProvider : IVersionProvider
{
    /// <inheritdoc />
    public string InformationalVersion { get; } =
        typeof(AssemblyVersionProvider).Assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
        ?? "0.0.0";
}