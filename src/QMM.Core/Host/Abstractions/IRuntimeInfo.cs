namespace QMM.Core.Host.Abstractions;

/// <summary>
/// Describes the OS and runtime QMM runs on, for the first log entries and bug reports.
/// </summary>
public interface IRuntimeInfo
{
    /// <summary>
    /// The OS name and version.
    /// </summary>
    string OSDescription { get; }

    /// <summary>
    /// The runtime identifier, for example <c>linux-x64</c>.
    /// </summary>
    string RuntimeIdentifier { get; }

    /// <summary>
    /// The .NET version, for example <c>.NET 10.0.1</c>.
    /// </summary>
    string FrameworkDescription { get; }
}