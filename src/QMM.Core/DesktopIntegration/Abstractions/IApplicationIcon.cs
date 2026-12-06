namespace QMM.Core.DesktopIntegration.Abstractions;

/// <summary>
/// QMM's 512 px app icon as PNG, for the entries <see cref="IDesktopIntegration" /> writes. Implemented in QMM.App,
/// which embeds the file.
/// </summary>
public interface IApplicationIcon
{
    /// <summary>
    /// Opens the PNG for reading. The caller disposes the stream.
    /// </summary>
    Stream OpenPng();
}