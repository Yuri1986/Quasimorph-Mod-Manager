using QMM.Core.DesktopIntegration.Abstractions;

namespace QMM.App.DesktopIntegration.Services;

/// <summary>
/// <see cref="IApplicationIcon" /> from <c>Assets/QMM.png</c>, embedded in the QMM assembly.
/// </summary>
public sealed class EmbeddedApplicationIcon : IApplicationIcon
{
    /// <summary>
    /// The resource's name (the assembly's root namespace and the file's path).
    /// </summary>
    public const string ResourceName = "QMM.App.Assets.QMM.png";

    /// <inheritdoc />
    public Stream OpenPng() =>
        typeof(EmbeddedApplicationIcon).Assembly.GetManifestResourceStream(ResourceName)
        ?? throw new IOException($"The embedded icon {ResourceName} is missing.");
}