namespace QMM.Core.Versioning.Abstractions;

/// <summary>
/// Supplies the running build's informational version.
/// </summary>
public interface IVersionProvider
{
    /// <summary>
    /// The informational version, for example <c>1.2.3</c>.
    /// </summary>
    string InformationalVersion { get; }
}