using QMM.Core.Host.Abstractions;
using QMM.Tests.E2E.Support.Models;

namespace QMM.Tests.E2E.Support.Services;

/// <summary>
/// Reads the Linux confirmation job's environment variables: <c>QMM_E2E_APP</c>, <c>QMM_LINUX_WINE_PREFIX</c> and
/// <c>QMM_LINUX_FAKE_GAME</c> (all required), and <c>QMM_LINUX_WINE</c> (default <c>wine</c>).
/// </summary>
public sealed class LinuxConfirmationSettingsReader
{
    private readonly ISystemEnvironment _environment;

    public LinuxConfirmationSettingsReader(ISystemEnvironment environment)
    {
        _environment = environment;
    }

    /// <summary>
    /// Reads the settings.
    /// </summary>
    /// <exception cref="InvalidOperationException">When one is missing or doesn't exist.</exception>
    public LinuxConfirmationSettings Read()
    {
        var app = Required("QMM_E2E_APP");
        var prefix = Required("QMM_LINUX_WINE_PREFIX");
        var game = Required("QMM_LINUX_FAKE_GAME");
        if (!File.Exists(app) || !Directory.Exists(Path.Combine(prefix, "drive_c")) || !File.Exists(game))
        {
            throw new InvalidOperationException(
                $"QMM_E2E_APP ({app}), QMM_LINUX_WINE_PREFIX ({prefix}, needs drive_c) or QMM_LINUX_FAKE_GAME ({game}) doesn't exist.");
        }

        var wine = _environment.GetEnvironmentVariable("QMM_LINUX_WINE") is { Length: > 0 } configured ? configured : "wine";
        return new LinuxConfirmationSettings(Path.GetFullPath(app), Path.GetFullPath(prefix), Path.GetFullPath(game), wine);
    }

    private string Required(string name) =>
        _environment.GetEnvironmentVariable(name) is { Length: > 0 } value
            ? value
            : throw new InvalidOperationException(
                $"Set {name} (see the Linux job in .github/workflows/e2e.yml).");
}