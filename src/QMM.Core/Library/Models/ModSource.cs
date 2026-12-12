using System.Text.Json.Serialization;

using QMM.Core.ModLists.Models;
using QMM.Core.ModUpdates.Models;

namespace QMM.Core.Library.Models;

/// <summary>
/// Where an installed mod came from (spec: "Mod sources and identity"). Stored in <c>state.json</c> as an object
/// whose <c>kind</c> is <c>workshop</c>, <c>github</c>, <c>archive</c> or <c>manual</c>.
/// </summary>
/// <remarks>
/// What a kind decides from its own data alone (its pin, whether a newer version updates it, its mod-list entry) is a
/// member here that the kind overrides, so the services that use it need no switch on the kind. What needs a service
/// (asking Steam or GitHub, installing, restoring a backup) is one strategy per kind, registered in the container.
/// </remarks>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
[JsonDerivedType(typeof(WorkshopModSource), "workshop")]
[JsonDerivedType(typeof(GitHubModSource), "github")]
[JsonDerivedType(typeof(ArchiveModSource), "archive")]
[JsonDerivedType(typeof(ManualModSource), "manual")]
public abstract record ModSource
{
    /// <summary>
    /// Whether QMM can update a mod from this source by itself (Workshop and GitHub). Such a mod follows new versions,
    /// so it can be pinned to the one it has.
    /// </summary>
    [JsonIgnore]
    public virtual bool IsUpdatable => false;

    /// <summary>
    /// Whether the user pinned the installed copy, so no update replaces it.
    /// </summary>
    [JsonIgnore]
    public virtual bool IsPinned => false;

    /// <summary>
    /// This source with its pin set, everything else as it is; <see langword="null" /> when the source can't be pinned
    /// (it isn't <see cref="IsUpdatable" />).
    /// </summary>
    public virtual ModSource? AsPinned() => null;

    /// <summary>
    /// This source with its pin cleared, everything else as it is; <see langword="null" /> when the source can't be
    /// pinned (it isn't <see cref="IsUpdatable" />).
    /// </summary>
    public virtual ModSource? AsUnpinned() => null;

    /// <summary>
    /// Whether <paramref name="remote" />, a version the source offers, is newer than the copy installed from it, pin or
    /// not. <paramref name="state" /> is the mod's entry in <c>state.json</c>, <see langword="null" /> when it has none.
    /// A source QMM can't update never has a newer version.
    /// </summary>
    public virtual bool IsUpdatedBy(RemoteModVersion remote, ModStateEntry? state) => false;

    /// <summary>
    /// The mod's entry in a mod list, with what QMM needs to download it again from this source.
    /// </summary>
    /// <param name="uniqueModName">The mod's UniqueModName.</param>
    /// <param name="title">The title to show while the mod isn't installed.</param>
    public virtual ModListEntry ToListEntry(string uniqueModName, string? title) => new(uniqueModName, title);
}