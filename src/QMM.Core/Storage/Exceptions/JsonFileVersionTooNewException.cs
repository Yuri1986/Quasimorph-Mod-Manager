namespace QMM.Core.Storage.Exceptions;

/// <summary>
/// Thrown when one of QMM's JSON files has a newer <c>schemaVersion</c> than this build knows, because a newer QMM
/// wrote it. The file is left untouched.
/// </summary>
public sealed class JsonFileVersionTooNewException(string path, int foundVersion, int supportedVersion) : JsonFileException(
        path,
        $"{path} has schemaVersion {foundVersion}, but this QMM supports up to {supportedVersion}. Update QMM to use it.")
{

    /// <summary>
    /// The version found in the file.
    /// </summary>
    public int FoundVersion { get; } = foundVersion;

    /// <summary>
    /// The newest version this build can read.
    /// </summary>
    public int SupportedVersion { get; } = supportedVersion;
}