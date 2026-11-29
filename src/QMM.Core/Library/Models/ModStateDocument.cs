namespace QMM.Core.Library.Models;

/// <summary>
/// The content of <c>&lt;AppData&gt;/state.json</c>: one entry per installed mod, keyed by folder name.
/// </summary>
/// <param name="Mods">The entries, keyed by <see cref="ModStateEntry.Folder" />.</param>
public sealed record ModStateDocument(IReadOnlyDictionary<string, ModStateEntry> Mods);