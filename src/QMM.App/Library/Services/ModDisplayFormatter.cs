using System.Globalization;

using QMM.App.Library.Abstractions;
using QMM.Core.Library.Abstractions;
using QMM.Core.Library.Models;
using QMM.Core.LoadFailures.Models;

namespace QMM.App.Library.Services;

/// <summary>
/// <see cref="IModDisplayFormatter" /> with the library's English texts, and times in the local time zone of
/// <see cref="TimeProvider" />.
/// </summary>
public sealed class ModDisplayFormatter : IModDisplayFormatter
{
    private readonly IModSourceDetector _sourceDetector;
    private readonly TimeProvider _time;

    public ModDisplayFormatter(IModSourceDetector sourceDetector, TimeProvider time)
    {
        ArgumentNullException.ThrowIfNull(sourceDetector);
        ArgumentNullException.ThrowIfNull(time);
        _sourceDetector = sourceDetector;
        _time = time;
    }

    /// <inheritdoc />
    public string FormatTitle(InstalledMod mod)
    {
        ArgumentNullException.ThrowIfNull(mod);

        if (!string.IsNullOrWhiteSpace(mod.State?.Title))
        {
            return mod.State.Title;
        }

        if (_sourceDetector.GetWorkshopIdFromFolderName(mod.Folder) is { } id)
        {
            var rest = mod.Folder[id.ToString(CultureInfo.InvariantCulture).Length..].Trim();
            if (rest.Length > 0)
            {
                return rest;
            }
        }

        return mod.Folder;
    }

    /// <inheritdoc />
    public string FormatSource(ModSource source) => source switch
    {
        WorkshopModSource workshop => $"Workshop {workshop.WorkshopId.ToString(CultureInfo.InvariantCulture)}",
        GitHubModSource gitHub => $"GitHub {gitHub.Owner}/{gitHub.Repo}",
        ArchiveModSource archive => $"Archive {archive.FileName}",
        ManualModSource => "Manual",
        _ => throw new ArgumentOutOfRangeException(nameof(source), source, "Unknown mod source."),
    };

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
        ModStatus.NotUpdatable => "Not updatable",
        ModStatus.Disabled => "Disabled",
        _ => throw new ArgumentOutOfRangeException(nameof(status), status, "Unknown mod status."),
    };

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
    public string FormatLocalTime(DateTimeOffset time) =>
        TimeZoneInfo.ConvertTime(time, _time.LocalTimeZone).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);

    /// <inheritdoc />
    public string FormatBan(string? banReason) =>
        string.IsNullOrWhiteSpace(banReason)
            ? "Steam banned this Workshop item. A ban can mean malware: consider removing the mod."
            : $"Steam banned this Workshop item ({banReason.Trim()}). A ban can mean malware: consider removing the mod.";

    private string FormatLogTime(DateTimeOffset? loggedAt) =>
        loggedAt is { } time ? FormatLocalTime(time) : "unknown time";
}