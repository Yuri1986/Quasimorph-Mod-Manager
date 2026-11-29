namespace QMM.Core.GameDetection.Abstractions;

/// <summary>
/// Lists the root folders of the fixed drives that are ready, such as <c>C:\</c> and <c>D:\</c> on Windows.
/// </summary>
public interface IDriveEnumerator
{
    /// <summary>
    /// Returns the root folder of every ready fixed drive.
    /// </summary>
    IReadOnlyList<string> GetFixedDriveRoots();
}