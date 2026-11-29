namespace QMM.Core.ModPrefs.Exceptions;

/// <summary>
/// The game's <c>modprefs.json</c> can't be used. QMM never rewrites or moves it in that case: it belongs to the game.
/// </summary>
public sealed class ModPrefsUnreadableException : Exception
{
    public ModPrefsUnreadableException()
    {
    }

    public ModPrefsUnreadableException(string message)
        : base(message)
    {
    }

    public ModPrefsUnreadableException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    public ModPrefsUnreadableException(string path, string reason, Exception? innerException = null)
        : base($"{path} can't be read ({reason}). It was left unchanged.", innerException)
    {
        Path = path;
    }

    /// <summary>
    /// The file's path.
    /// </summary>
    public string? Path { get; }
}