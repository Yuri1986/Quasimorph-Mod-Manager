namespace QMM.Core.Storage.Abstractions;

/// <summary>
/// Tells whether a path lies inside a folder, or is the same folder. Both paths are made full and lose a trailing separator first.
/// </summary>
public interface IPathContainment
{
    /// <summary>
    /// True when <paramref name="path" /> is below <paramref name="folder" /> (not the folder itself), compared the way
    /// the OS compares paths: case-insensitive on Windows, ordinal on Linux.
    /// </summary>
    bool IsInside(string folder, string path);

    /// <summary>
    /// True when <paramref name="path" /> is <paramref name="folder" /> or below it, compared ordinally on every OS. For
    /// security checks (zip-slip) that must never accept a path only because the OS's rule is looser.
    /// </summary>
    bool IsAtOrInsideExactly(string folder, string path);

    /// <summary>
    /// True when <paramref name="first" /> and <paramref name="second" /> are the same path, compared the way the OS
    /// compares paths: case-insensitive on Windows, ordinal on Linux.
    /// </summary>
    bool IsSame(string first, string second);
}