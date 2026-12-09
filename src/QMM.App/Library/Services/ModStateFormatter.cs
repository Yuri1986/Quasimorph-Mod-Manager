using QMM.App.Library.Abstractions;
using QMM.Core.Library.Models;
using QMM.Core.LoadFailures.Models;
using QMM.Core.ModUpdates.Models;

namespace QMM.App.Library.Services;

/// <summary>
/// <see cref="IModStateFormatter" /> with the library's English texts; log times in local time through
/// <see cref="ILocalTimeFormatter" />.
/// </summary>
public sealed class ModStateFormatter : IModStateFormatter
{
    private readonly ILocalTimeFormatter _time;

    public ModStateFormatter(ILocalTimeFormatter time)
    {
        ArgumentNullException.ThrowIfNull(time);
        _time = time;
    }

    /// <inheritdoc />
    public string FormatStatus(ModStatus status) => status switch
    {
        ModStatus.UpToDate => "Up to date",
        ModStatus.UpdateAvailable => "Update available",
        ModStatus.UnknownBaseline => "Unknown baseline",
        ModStatus.RemovedFromWorkshop => "Removed from Workshop",
        ModStatus.BannedOnWorkshop => "Banned on Workshop",
        ModStatus.ReleaseMissing => "Release missing",
        ModStatus.Pinned => "Pinned",
        ModStatus.PinnedUpdateAvailable => "Pinned · newer version on the Workshop",
        ModStatus.NotUpdatable => "Not updatable",
        ModStatus.Disabled => "Disabled",
        _ => throw new ArgumentOutOfRangeException(nameof(status), status, "Unknown mod status."),
    };

    /// <inheritdoc />
    public string FormatVersion(InstalledMod mod, ModStatus status, RemoteModVersion? remote)
    {
        ArgumentNullException.ThrowIfNull(mod);

        var statusText = status == ModStatus.UpdateAvailable && remote?.Tag is { Length: > 0 } newTag
            ? $"{FormatStatus(status)}: {newTag}"
            : FormatStatus(status);
        return mod.Source is GitHubModSource { Tag: { Length: > 0 } tag } ? $"{tag} · {statusText}" : statusText;
    }

    /// <inheritdoc />
    public string FormatProblem(ModProblem problem)
    {
        ArgumentNullException.ThrowIfNull(problem);

        var folder = problem.Folders.Count > 0 ? problem.Folders[0] : string.Empty;
        return problem.Kind switch
        {
            ModProblemKind.MissingManifest => $"\"{folder}\" has no modmanifest.json.",
            ModProblemKind.InvalidManifest => $"\"{folder}\" has an invalid modmanifest.json: {problem.Detail}",
            ModProblemKind.DuplicateUniqueModName =>
                $"{problem.UniqueModName} is installed more than once: {string.Join(", ", problem.Folders.Select(f => $"\"{f}\""))}. Keep one.",
            ModProblemKind.MissingDependency =>
                $"{problem.UniqueModName} (\"{folder}\") needs {problem.Dependency}, which no enabled mod provides.",
            ModProblemKind.LoadsBeforeDependency =>
                $"{problem.UniqueModName} (\"{folder}\") loads before its dependency {problem.Dependency}.",
            ModProblemKind.LoadFailed =>
                $"\"{folder}\" failed to load at the last game start ({FormatLogTime(problem.LoggedAt)}): {problem.Detail}",
            _ => throw new ArgumentOutOfRangeException(nameof(problem), problem.Kind, "Unknown problem kind."),
        };
    }

    /// <inheritdoc />
    public string FormatLoadFailure(ModLoadFailure failure, DateTimeOffset loggedAt)
    {
        ArgumentNullException.ThrowIfNull(failure);

        return $"Failed to load at the last game start ({FormatLogTime(loggedAt)}): {failure.Reason}";
    }

    /// <inheritdoc />
    public string FormatBan(string? banReason) =>
        string.IsNullOrWhiteSpace(banReason)
            ? "Steam banned this Workshop item. A ban can mean malware: consider removing the mod."
            : $"Steam banned this Workshop item ({banReason.Trim()}). A ban can mean malware: consider removing the mod.";

    private string FormatLogTime(DateTimeOffset? loggedAt) =>
        loggedAt is { } time ? _time.FormatLocalTime(time) : "unknown time";
}