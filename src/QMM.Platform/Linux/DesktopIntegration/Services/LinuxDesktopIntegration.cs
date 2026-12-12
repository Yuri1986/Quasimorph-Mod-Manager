using System.IO.Abstractions;
using System.Runtime.Versioning;

using Microsoft.Extensions.Logging;

using QMM.Core.DesktopIntegration.Abstractions;
using QMM.Core.DesktopIntegration.Models;
using QMM.Core.DesktopIntegration.Services;
using QMM.Core.Host.Abstractions;
using QMM.Core.Processes.Abstractions;
using QMM.Core.Processes.Models;

namespace QMM.Platform.Linux.DesktopIntegration.Services;

/// <summary>
/// <see cref="IDesktopIntegration" /> on Linux, following the XDG specifications: the menu entry is
/// <c>$XDG_DATA_HOME/applications/quasimorph-mod-manager.desktop</c>, the icon
/// <c>$XDG_DATA_HOME/icons/hicolor/512x512/apps/quasimorph-mod-manager.png</c>, and the desktop shortcut the same entry
/// in the desktop folder (<c>XDG_DESKTOP_DIR</c> from <c>user-dirs.dirs</c>, else <c>~/Desktop</c>), executable and
/// marked trusted for GNOME. The entries point at the AppImage file (<c>$APPIMAGE</c>) or the running executable.
/// </summary>
[UnsupportedOSPlatform("windows")]
public sealed class LinuxDesktopIntegration : IDesktopIntegration
{
    private const string FileName = DesktopEntryNames.Id + ".desktop";

    private const UnixFileMode EntryMode = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute
        | UnixFileMode.GroupRead | UnixFileMode.GroupExecute | UnixFileMode.OtherRead | UnixFileMode.OtherExecute;

    private readonly IFileSystem _fileSystem;
    private readonly IRunningAppImage _appImage;
    private readonly IXdgDirectories _xdg;
    private readonly IProcessRunner _processes;
    private readonly IApplicationIcon _icon;
    private readonly ApplicationExecutable _executable;
    private readonly IDesktopEntryFormatter _formatter;
    private readonly ILogger<LinuxDesktopIntegration> _logger;

    public LinuxDesktopIntegration(
        IFileSystem fileSystem,
        IRunningAppImage appImage,
        IXdgDirectories xdg,
        IProcessRunner processes,
        IApplicationIcon icon,
        ApplicationExecutable executable,
        IDesktopEntryFormatter formatter,
        ILogger<LinuxDesktopIntegration> logger)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(appImage);
        ArgumentNullException.ThrowIfNull(xdg);
        ArgumentNullException.ThrowIfNull(processes);
        ArgumentNullException.ThrowIfNull(icon);
        ArgumentNullException.ThrowIfNull(executable);
        ArgumentNullException.ThrowIfNull(formatter);
        ArgumentNullException.ThrowIfNull(logger);
        _fileSystem = fileSystem;
        _appImage = appImage;
        _xdg = xdg;
        _processes = processes;
        _icon = icon;
        _executable = executable;
        _formatter = formatter;
        _logger = logger;
    }

    /// <inheritdoc />
    public bool IsAvailable => true;

    private string MenuEntryPath => Path.Combine(_xdg.DataHome, "applications", FileName);

    private string IconPath => Path.Combine(_xdg.DataHome, "icons", "hicolor", "512x512", "apps", DesktopEntryNames.Id + ".png");

    private string DesktopShortcutPath => Path.Combine(DesktopFolder(), FileName);

    private string TargetPath => _appImage.FilePath ?? _executable.Path;

    /// <inheritdoc />
    public Task<DesktopIntegrationState> GetStateAsync(CancellationToken cancellationToken = default) =>
        // Small files, but the home folder may be slow (a network home): read them off the caller's (UI) thread.
        Task.Run(ReadState, cancellationToken);

    /// <inheritdoc />
    public async Task ApplyAsync(DesktopIntegrationState wanted, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(wanted);

        // Writes and deletes files before its first await: all of it runs on the pool, off the caller's (UI) thread.
        await Task.Run(() => ApplyOnPoolAsync(wanted, cancellationToken), CancellationToken.None).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public Task RefreshAsync(CancellationToken cancellationToken = default) =>
        // Reads the entries before its first await: all of it runs on the pool, off the caller's thread.
        Task.Run(() => RefreshOnPoolAsync(cancellationToken), CancellationToken.None);

    private DesktopIntegrationState ReadState()
    {
        // The paths themselves need the home folder and user-dirs.dirs, which may be missing or unreadable: then no
        // entry counts as existing, so the Settings window and the wizard still open.
        try
        {
            return new(ReadOurEntry(MenuEntryPath) is not null, ReadOurEntry(DesktopShortcutPath) is not null);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(exception, "Couldn't read which desktop entries QMM has");
            return DesktopIntegrationState.None;
        }
    }

    private async Task ApplyOnPoolAsync(DesktopIntegrationState wanted, CancellationToken cancellationToken)
    {
        var hasIcon = wanted.MenuEntry || wanted.DesktopShortcut;
        if (hasIcon)
        {
            WriteIcon();
        }
        else
        {
            DeleteIcon();
        }

        var entry = _formatter.Format(TargetPath, hasIcon ? DesktopEntryNames.Id : null);
        if (wanted.MenuEntry)
        {
            WriteEntry(MenuEntryPath, entry);
        }
        else
        {
            RemoveEntry(MenuEntryPath);
        }

        if (wanted.DesktopShortcut)
        {
            await WriteDesktopShortcutAsync(DesktopShortcutPath, entry, cancellationToken).ConfigureAwait(false);
        }
        else
        {
            RemoveEntry(DesktopShortcutPath);
        }

        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation(
                "Desktop integration set: application menu {MenuEntry}, desktop shortcut {DesktopShortcut}",
                wanted.MenuEntry,
                wanted.DesktopShortcut);
        }
    }

    private async Task RefreshOnPoolAsync(CancellationToken cancellationToken)
    {
        try
        {
            // Each entry is read once: whether it is ours and where it points both come from that text.
            var menuEntry = ReadOurEntry(MenuEntryPath);
            var desktopShortcut = ReadOurEntry(DesktopShortcutPath);
            var state = new DesktopIntegrationState(menuEntry is not null, desktopShortcut is not null);
            if (state == DesktopIntegrationState.None)
            {
                return;
            }

            var target = _formatter.QuoteExec(TargetPath);
            if (!PointsElsewhere(menuEntry, target) && !PointsElsewhere(desktopShortcut, target))
            {
                return;
            }

            await ApplyOnPoolAsync(state, cancellationToken).ConfigureAwait(false);
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Pointed QMM's desktop entries at {Executable}", TargetPath);
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(exception, "Couldn't update QMM's desktop entries");
        }
    }

    // The entry's text when the file exists and QMM wrote it, otherwise null.
    private string? ReadOurEntry(string path)
    {
        try
        {
            if (!_fileSystem.File.Exists(path))
            {
                return null;
            }

            var text = _fileSystem.File.ReadAllText(path);
            return text.Contains(DesktopEntryNames.ManagedKey + "=true", StringComparison.Ordinal) ? text : null;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    // True when the entry is ours and runs another program than target; no entry or no Exec line counts as false.
    private bool PointsElsewhere(string? entry, string target) =>
        entry is not null && _formatter.ReadExec(entry) is { } exec && exec != target;

    // Deletes the entry at path when QMM wrote it; a missing entry or someone else's is left alone.
    private void RemoveEntry(string path)
    {
        if (ReadOurEntry(path) is not null)
        {
            _fileSystem.File.Delete(path);
        }
    }

    // Writes an executable entry, creating its folder.
    private void WriteEntry(string path, string entry)
    {
        _fileSystem.Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        _fileSystem.File.WriteAllText(path, entry);
        _fileSystem.File.SetUnixFileMode(path, EntryMode);
    }

    // The desktop folder must already exist (QMM doesn't invent one), and the shortcut is marked trusted.
    private async Task WriteDesktopShortcutAsync(string path, string entry, CancellationToken cancellationToken)
    {
        var folder = Path.GetDirectoryName(path)!;
        if (!_fileSystem.Directory.Exists(folder))
        {
            throw new IOException($"There is no desktop folder ({folder}).");
        }

        WriteEntry(path, entry);
        await TrustAsync(path, cancellationToken).ConfigureAwait(false);
    }

    // GNOME's desktop icons launch an entry only once it is trusted; elsewhere gio may be missing, which is fine.
    private async Task TrustAsync(string path, CancellationToken cancellationToken)
    {
        try
        {
            await _processes.RunAsync(new ProcessRequest("gio", ["set", path, "metadata::trusted", "true"]), null, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            if (_logger.IsEnabled(LogLevel.Debug))
            {
                _logger.LogDebug(exception, "Couldn't mark {Shortcut} as trusted with gio", path);
            }
        }
    }

    private void WriteIcon()
    {
        _fileSystem.Directory.CreateDirectory(Path.GetDirectoryName(IconPath)!);
        using var source = _icon.OpenPng();
        using var target = _fileSystem.File.Create(IconPath);
        source.CopyTo(target);
    }

    private void DeleteIcon()
    {
        if (_fileSystem.File.Exists(IconPath))
        {
            _fileSystem.File.Delete(IconPath);
        }
    }

    // user-dirs.dirs holds lines such as XDG_DESKTOP_DIR="$HOME/Desktop" (only $HOME is allowed as a variable).
    private string DesktopFolder()
    {
        var userDirs = Path.Combine(_xdg.ConfigHome, "user-dirs.dirs");
        if (_fileSystem.File.Exists(userDirs))
        {
            foreach (var line in _fileSystem.File.ReadAllLines(userDirs))
            {
                var trimmed = line.Trim();
                if (!trimmed.StartsWith("XDG_DESKTOP_DIR=", StringComparison.Ordinal))
                {
                    continue;
                }

                var value = trimmed["XDG_DESKTOP_DIR=".Length..].Trim('"');
                value = value.StartsWith("$HOME", StringComparison.Ordinal) ? _xdg.Home + value["$HOME".Length..] : value;
                if (Path.IsPathFullyQualified(value))
                {
                    return value;
                }
            }
        }

        return Path.Combine(_xdg.Home, "Desktop");
    }
}