namespace QMM.Core.AppData.Abstractions;

/// <summary>
/// The platform's default <c>&lt;AppData&gt;</c> folder. One implementation per OS in QMM.Platform.
/// </summary>
public interface IAppDataLocation
{
    /// <summary>
    /// Returns the absolute default <c>&lt;AppData&gt;</c> folder for the current user.
    /// </summary>
    /// <exception cref="InvalidOperationException">The OS doesn't report the folder it is derived from.</exception>
    string GetDefaultRoot();
}