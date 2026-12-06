using QMM.Core.AppData.Abstractions;
using QMM.Core.Host.Abstractions;
using QMM.Core.Host.Exceptions;

namespace QMM.Platform.Linux.AppData.Services;

/// <summary>
/// The default <c>&lt;AppData&gt;</c> on Linux: <c>$XDG_DATA_HOME/quasimorph-mod-manager</c>, or
/// <c>~/.local/share/quasimorph-mod-manager</c> when <c>XDG_DATA_HOME</c> is unset, empty or relative (the XDG Base
/// Directory spec says to ignore relative values).
/// </summary>
public sealed class LinuxAppDataLocation : IAppDataLocation
{
    private const string FolderName = "quasimorph-mod-manager";

    private readonly IXdgDirectories _xdg;

    public LinuxAppDataLocation(IXdgDirectories xdg)
    {
        ArgumentNullException.ThrowIfNull(xdg);
        _xdg = xdg;
    }

    /// <inheritdoc />
    public StringComparison PathComparison => StringComparison.Ordinal;

    /// <inheritdoc />
    public string GetDefaultRoot()
    {
        try
        {
            return Path.Combine(_xdg.DataHome, FolderName);
        }
        catch (HomeFolderNotFoundException exception)
        {
            throw new InvalidOperationException(
                "Neither XDG_DATA_HOME nor the home folder is set. Start QMM with --app-data <folder>.",
                exception);
        }
    }
}