using QMM.Core.Installation.Abstractions;
using QMM.Core.Installation.Models;
using QMM.Core.Library.Abstractions;
using QMM.Core.Library.Models;

namespace QMM.Core.Installation.Services;

/// <summary>
/// <see cref="ITargetFolderSelector" />: tracked, then adopted, then new (install path step 3). Folder names compare
/// case-insensitively, so the choice is the same on every file system. A new folder's name is never one that another
/// updatable source tracks, even for the same <c>UniqueModName</c>.
/// </summary>
public sealed class TargetFolderSelector : ITargetFolderSelector
{
    private readonly IFolderNameSanitizer _sanitizer;

    public TargetFolderSelector(IFolderNameSanitizer sanitizer)
    {
        ArgumentNullException.ThrowIfNull(sanitizer);
        _sanitizer = sanitizer;
    }

    /// <inheritdoc />
    public TargetFolder Select(
        IModSource source,
        ModManifest manifest,
        IReadOnlyList<InstalledMod> mods,
        IReadOnlyDictionary<string, ModStateEntry> state)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(manifest);
        ArgumentNullException.ThrowIfNull(mods);
        ArgumentNullException.ThrowIfNull(state);

        var tracked = state.Values
            .Where(source.IsSameMod)
            .OrderBy(entry => entry.Folder, StringComparer.OrdinalIgnoreCase)
            .FirstOrDefault();
        if (tracked is not null)
        {
            return new TargetFolder(tracked.Folder, TargetFolderReason.Tracked);
        }

        var untracked = mods.Where(mod => !state.ContainsKey(mod.Folder)).ToList();
        return untracked.FirstOrDefault(mod => source.IsOwnFolderName(mod.Folder)) is { } byName
            ? new TargetFolder(byName.Folder, TargetFolderReason.AdoptedByFolderName)
            : source.AdoptsByUniqueModName
            && untracked.FirstOrDefault(mod =>
                mod.Source is ManualModSource
                && string.Equals(mod.UniqueModName, manifest.UniqueModName, StringComparison.Ordinal)) is { } byManifest
            ? new TargetFolder(byManifest.Folder, TargetFolderReason.AdoptedByUniqueModName)
            : new TargetFolder(NewFolderName(source, manifest, mods, state), TargetFolderReason.New);
    }

    private string NewFolderName(
        IModSource source,
        ModManifest manifest,
        IReadOnlyList<InstalledMod> mods,
        IReadOnlyDictionary<string, ModStateEntry> state)
    {
        var name = source.GetNewFolderName(manifest);
        if (string.IsNullOrWhiteSpace(name))
        {
            name = _sanitizer.Sanitize(manifest.UniqueModName);
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            name = "mod";
        }

        var candidate = name;
        for (var number = 2; IsTakenByAnotherMod(candidate, manifest, mods, state); number++)
        {
            candidate = source.GetNumberedFolderName(name, number);
        }

        return candidate;
    }

    private static bool IsTakenByAnotherMod(
        string folder,
        ModManifest manifest,
        IReadOnlyList<InstalledMod> mods,
        IReadOnlyDictionary<string, ModStateEntry> state)
    {
        var existing = mods.FirstOrDefault(mod => string.Equals(mod.Folder, folder, StringComparison.OrdinalIgnoreCase));
        if (existing is null)
        {
            // A state entry for a folder that is gone belongs to another mod (this one wasn't tracked).
            return state.ContainsKey(folder);
        }

        // The same mod in that folder is reinstalled in place, keeping its user files, unless QMM updates it from
        // another source (Workshop, GitHub; it isn't this source's mod, or it would have been tracked): installing
        // over it would switch its source silently, so it counts as taken and the duplicate check asks.
        return !string.Equals(existing.UniqueModName, manifest.UniqueModName, StringComparison.Ordinal)
            || (state.TryGetValue(folder, out var entry) && entry.Source.IsUpdatable);
    }
}