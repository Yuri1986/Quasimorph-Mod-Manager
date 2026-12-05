using QMM.App.Startup.Abstractions;
using QMM.App.Startup.Models;

namespace QMM.App.Startup.Services;

/// <summary>
/// Parses the command-line switches QMM understands and collects <c>--&lt;Setting&gt;=&lt;value&gt;</c> overrides.
/// Unknown arguments are ignored.
/// </summary>
public sealed class StartupOptionsParser : IStartupOptionsParser
{
    /// <inheritdoc />
    public StartupOptions Parse(IReadOnlyList<string> args)
    {
        ArgumentNullException.ThrowIfNull(args);

        var options = StartupOptions.Default;
        var settingArguments = new List<string>();
        for (var i = 0; i < args.Count; i++)
        {
            switch (args[i])
            {
                case "--version":
                    options = options with { ShowVersion = true };
                    break;
                case "--exit-after-startup":
                    options = options with { ExitAfterStartup = true };
                    break;
                case "--app-data" when i + 1 < args.Count:
                    options = options with { AppDataPath = args[++i] };
                    break;
                case "--update-feed" when i + 1 < args.Count:
                    options = options with { UpdateFeed = args[++i] };
                    break;
                case var argument when IsSettingArgument(argument):
                    settingArguments.Add(argument);
                    break;
            }
        }

        return settingArguments.Count == 0 ? options : options with { SettingArguments = settingArguments };
    }

    // --<Setting>=<value>, for example --LogLevel=Debug.
    private static bool IsSettingArgument(string argument) =>
        argument.StartsWith("--", StringComparison.Ordinal) && argument.IndexOf('=', StringComparison.Ordinal) > 2;
}