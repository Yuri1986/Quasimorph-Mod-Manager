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
    private const string FileName = DesktopEntryFormatter.Id + ".desktop";

    private const UnixFileMode EntryMode = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute
        | UnixFileMode.GroupRead | UnixFileMode.GroupExecute | UnixFileMode.OtherRead | UnixFileMode.OtherExecute;

    private readonly IFileSystem _fileSystem;
    private readonly ISystemEnvironment _environment;
    private readonly IProcessRunner _processes;
    private readonly IApplicationIcon _icon;
    private readonly ApplicationExecutable _executable;
    private readonly IDesktopEntryFormatter _formatter;
    private readonly ILogger<LinuxDesktopIntegration> _logger;

    public LinuxDesktopIntegration(
        IFileSystem fileSystem,
        ISystemEnvironment environment,
        IProcessRunner processes,
        IApplicationIcon icon,
        ApplicationExecutable executable,
        IDesktopEntryFormatter formatter,
        ILogger<LinuxDesktopIntegration> logger)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(environment);
        ArgumentNullException.ThrowIfNull(processes);
        ArgumentNullException.ThrowIfNull(icon);
        ArgumentNullException.ThrowIfNull(executable);
        ArgumentNullException.ThrowIfNull(formatter);
        ArgumentNullException.ThrowIfNull(logger);
        _fileSystem = fileSystem;
        _environment = environment;
        _processes = processes;
        _icon = icon;
        _executable = executable;
        _formatter = formatter;
        _logger = logger;
    }

    /// <inheritdoc />
    public bool IsAvailable => true;

    private string Home => _environment.GetFolderPath(Environment.SpecialFolder.UserProfile) is { Length: > 0 } home
        ? home
        : throw new IOException("The home folder is unknown.");

    private string DataHome => Absolute(_environment.GetEnvironmentVariable("XDG_DATA_HOME"))
        ?? Path.Combine(Home, ".local", "share");

    private string MenuEntryPath => Path.Combine(DataHome, "applications", FileName);

    private string IconPath => Path.Combine(DataHome, "icons", "hicolor", "512x512", "apps", DesktopEntryFormatter.Id + ".png");

    private string DesktopShortcutPath => Path.Combine(DesktopFolder(), FileName);

    private string TargetPath => Absolute(_environment.GetEnvironmentVariable("APPIMAGE")) ?? _executable.Path;

    /// <inheritdoc />
    public DesktopIntegrationState GetState() =>
        new(IsOurs(MenuEntryPath), IsOurs(DesktopShortcutPath));

    /// <inheritdoc />
    public async Task ApplyAsync(DesktopIntegrationState wanted, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(wanted);

        var hasIcon = wanted.MenuEntry || wanted.DesktopShortcut ? WriteIcon() : DeleteIcon();
        var entry = _formatter.Format(TargetPath, hasIcon);
        await SetAsync(MenuEntryPath, wanted.MenuEntry, entry, trust: false, cancellationToken).ConfigureAwait(false);
        await SetAsync(DesktopShortcutPath, wanted.DesktopShortcut, entry, trust: true, cancellationToken).ConfigureAwait(false);
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation(
                "Desktop integration set: application menu {MenuEntry}, desktop shortcut {DesktopShortcut}",
                wanted.MenuEntry,
                wanted.DesktopShortcut);
        }
    }

    /// <inheritdoc />
    public async Task RefreshAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var state = GetState();
            if (state == DesktopIntegrationState.None)
            {
                return;
            }

            var target = _formatter.QuoteExec(TargetPath);
            if (Exec(MenuEntryPath) is not { } menuExec || menuExec == target)
            {
                if (Exec(DesktopShortcutPath) is not { } desktopExec || desktopExec == target)
                {
                    return;
                }
            }

            await ApplyAsync(state, cancellationToken).ConfigureAwait(false);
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

    private static string? Absolute(string? path) =>
        !string.IsNullOrEmpty(path) && Path.IsPathFullyQualified(path) ? path : null;

    private bool IsOurs(string path)
    {
        try
        {
            return _fileSystem.File.Exists(path)
                && _fileSystem.File.ReadAllText(path).Contains(DesktopEntryFormatter.ManagedKey + "=true", StringComparison.Ordinal);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    private string? Exec(string path) => IsOurs(path) ? _formatter.ReadExec(_fileSystem.File.ReadAllText(path)) : null;

    private async Task SetAsync(string path, bool wanted, string entry, bool trust, CancellationToken cancellationToken)
    {
        if (!wanted)
        {
            if (IsOurs(path))
            {
                _fileSystem.File.Delete(path);
            }

            return;
        }

        var folder = Path.GetDirectoryName(path)!;
        if (trust && !_fileSystem.Directory.Exists(folder))
        {
            throw new IOException($"There is no desktop folder ({folder}).");
        }

        _fileSystem.Directory.CreateDirectory(folder);
        _fileSystem.File.WriteAllText(path, entry);
        _fileSystem.File.SetUnixFileMode(path, EntryMode);
        if (trust)
        {
            await TrustAsync(path, cancellationToken).ConfigureAwait(false);
        }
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

    private bool WriteIcon()
    {
        _fileSystem.Directory.CreateDirectory(Path.GetDirectoryName(IconPath)!);
        using var source = _icon.OpenPng();
        using var target = _fileSystem.File.Create(IconPath);
        source.CopyTo(target);
        return true;
    }

    private bool DeleteIcon()
    {
        if (_fileSystem.File.Exists(IconPath))
        {
            _fileSystem.File.Delete(IconPath);
        }

        return false;
    }

    // user-dirs.dirs holds lines such as XDG_DESKTOP_DIR="$HOME/Desktop" (only $HOME is allowed as a variable).
    private string DesktopFolder()
    {
        var configHome = Absolute(_environment.GetEnvironmentVariable("XDG_CONFIG_HOME")) ?? Path.Combine(Home, ".config");
        var userDirs = Path.Combine(configHome, "user-dirs.dirs");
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
                value = value.StartsWith("$HOME", StringComparison.Ordinal) ? Home + value["$HOME".Length..] : value;
                if (Path.IsPathFullyQualified(value))
                {
                    return value;
                }
            }
        }

        return Path.Combine(Home, "Desktop");
    }
}