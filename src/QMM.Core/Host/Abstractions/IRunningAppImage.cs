namespace QMM.Core.Host.Abstractions;

/// <summary>
/// The AppImage file QMM runs from (Linux). The AppImage runtime puts its path in <c>$APPIMAGE</c>.
/// </summary>
public interface IRunningAppImage
{
    /// <summary>
    /// The AppImage file's path from <c>$APPIMAGE</c>, or <see langword="null" /> when the variable is unset, empty or
    /// not an absolute path (QMM doesn't run as an AppImage, or the value can't be trusted). Read on every call; whether
    /// the file exists isn't checked.
    /// </summary>
    string? FilePath { get; }
}