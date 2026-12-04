using QMM.Core.Shell.Exceptions;

namespace QMM.Core.Shell.Abstractions;

/// <summary>
/// Opens folders in the file manager, web pages in the system browser and log files in the default text editor.
/// </summary>
public interface IShellLauncher
{
    /// <summary>
    /// Opens the existing folder <paramref name="path" /> in the OS file manager.
    /// </summary>
    /// <exception cref="DirectoryNotFoundException">The folder doesn't exist.</exception>
    /// <exception cref="ShellLaunchException">The file manager couldn't be started or reported an error.</exception>
    Task OpenFolderAsync(string path, CancellationToken cancellationToken);

    /// <summary>
    /// Opens the web page <paramref name="url" /> in the system browser, or a Workshop item page in the Steam client
    /// (<c>steam://url/CommunityFilePage/&lt;id&gt;</c>; other <c>steam://</c> links are refused).
    /// </summary>
    /// <exception cref="ArgumentException"><paramref name="url" /> isn't an absolute http or https address or a Steam
    /// Workshop item page.</exception>
    /// <exception cref="ShellLaunchException">The browser couldn't be started or reported an error.</exception>
    Task OpenUrlAsync(Uri url, CancellationToken cancellationToken);

    /// <summary>
    /// Opens the existing log file <paramref name="path" /> (<c>.log</c> or <c>.txt</c>) in the app the OS uses for
    /// it, usually a text editor. Other files are refused, because opening them could run a program.
    /// </summary>
    /// <exception cref="ArgumentException"><paramref name="path" /> isn't a <c>.log</c> or <c>.txt</c> file.</exception>
    /// <exception cref="FileNotFoundException">The file doesn't exist.</exception>
    /// <exception cref="ShellLaunchException">The opener couldn't be started or reported an error.</exception>
    Task OpenLogFileAsync(string path, CancellationToken cancellationToken);
}