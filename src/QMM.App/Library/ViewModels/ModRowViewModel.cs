using Avalonia.Media.Imaging;

using QMM.Core.Library.Models;

namespace QMM.App.Library.ViewModels;

/// <summary>
/// One row of the library list. Read-only: enabling, disabling and reordering come with F15.
/// </summary>
public sealed class ModRowViewModel(
    InstalledMod mod,
    string title,
    string source,
    ModStatus status,
    string statusText,
    bool? isEnabled,
    int? loadPosition,
    Bitmap? thumbnail) : IDisposable
{
    /// <summary>
    /// The scanned mod.
    /// </summary>
    public InstalledMod Mod { get; } = mod;

    /// <summary>
    /// The folder name in the mods folder.
    /// </summary>
    public string Folder => Mod.Folder;

    /// <summary>
    /// The row's AutomationId, <c>Library.Mod.&lt;folder&gt;</c>.
    /// </summary>
    public string AutomationId => $"Library.Mod.{Mod.Folder}";

    /// <summary>
    /// The title.
    /// </summary>
    public string Title { get; } = title;

    /// <summary>
    /// The manifest's <c>UniqueModName</c>, or "—" when the manifest is missing or invalid.
    /// </summary>
    public string UniqueModName => Mod.UniqueModName ?? "—";

    /// <summary>
    /// The source with its ID or <c>owner/repo</c>.
    /// </summary>
    public string Source { get; } = source;

    /// <summary>
    /// The status.
    /// </summary>
    public ModStatus Status { get; } = status;

    /// <summary>
    /// The status as text.
    /// </summary>
    public string StatusText { get; } = statusText;

    /// <summary>
    /// Whether the game loads the mod; <see langword="null" /> when the load order is unknown.
    /// </summary>
    public bool? IsEnabled { get; } = isEnabled;

    /// <summary>
    /// The 1-based position in the game's load order; <see langword="null" /> when the mod isn't in it or the load
    /// order is unknown.
    /// </summary>
    public int? LoadPosition { get; } = loadPosition;

    /// <summary>
    /// The load position as text, "—" when unknown.
    /// </summary>
    public string LoadPositionText => LoadPosition?.ToString(System.Globalization.CultureInfo.CurrentCulture) ?? "—";

    /// <summary>
    /// The manifest's dependencies, comma separated.
    /// </summary>
    public string Dependencies => string.Join(", ", Mod.Manifest.Manifest?.Dependencies ?? []);

    /// <summary>
    /// The thumbnail, if the mod has a readable one.
    /// </summary>
    public Bitmap? Thumbnail { get; } = thumbnail;

    /// <summary>
    /// Releases the thumbnail.
    /// </summary>
    public void Dispose() => Thumbnail?.Dispose();
}