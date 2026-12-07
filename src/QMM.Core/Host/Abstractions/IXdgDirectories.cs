using QMM.Core.Host.Exceptions;

namespace QMM.Core.Host.Abstractions;

/// <summary>
/// The user's home folder and the XDG base directories (Linux). Every value follows the XDG Base Directory
/// specification: a variable that is unset, empty or not an absolute path is ignored, and the default under the home
/// folder is used instead. Values are read from the environment on every call.
/// </summary>
public interface IXdgDirectories
{
    /// <summary>
    /// The user's home folder.
    /// </summary>
    /// <exception cref="HomeFolderNotFoundException">The OS doesn't report a home folder.</exception>
    string Home { get; }

    /// <summary>
    /// <c>$XDG_DATA_HOME</c>, default <c>~/.local/share</c>.
    /// </summary>
    /// <exception cref="HomeFolderNotFoundException">The default is needed and there is no home folder.</exception>
    string DataHome { get; }

    /// <summary>
    /// <c>$XDG_CONFIG_HOME</c>, default <c>~/.config</c>.
    /// </summary>
    /// <exception cref="HomeFolderNotFoundException">The default is needed and there is no home folder.</exception>
    string ConfigHome { get; }

    /// <summary>
    /// <c>$XDG_CACHE_HOME</c>, default <c>~/.cache</c>.
    /// </summary>
    /// <exception cref="HomeFolderNotFoundException">The default is needed and there is no home folder.</exception>
    string CacheHome { get; }

    /// <summary>
    /// <c>$XDG_STATE_HOME</c>, default <c>~/.local/state</c>.
    /// </summary>
    /// <exception cref="HomeFolderNotFoundException">The default is needed and there is no home folder.</exception>
    string StateHome { get; }
}