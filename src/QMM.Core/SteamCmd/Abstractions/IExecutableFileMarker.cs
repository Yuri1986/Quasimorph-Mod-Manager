namespace QMM.Core.SteamCmd.Abstractions;

/// <summary>
/// Makes a file runnable as a program. One implementation per OS in QMM.Platform.
/// </summary>
public interface IExecutableFileMarker
{
    /// <summary>
    /// Makes <paramref name="path" /> executable: sets the execute bits on Linux and macOS; Windows decides by the
    /// file extension, so there is nothing to change.
    /// </summary>
    /// <exception cref="IOException">The file doesn't exist or its mode can't be changed.</exception>
    void MarkExecutable(string path);
}