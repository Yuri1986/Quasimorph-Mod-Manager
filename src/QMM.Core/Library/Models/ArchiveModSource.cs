namespace QMM.Core.Library.Models;

/// <summary>
/// A local archive; not updatable (the user re-imports a newer archive).
/// </summary>
/// <param name="FileName">The archive's file name, without its folder (for "Add folder": the folder's name).</param>
/// <param name="Sha256">The archive's SHA-256, lowercase hex; <see langword="null" /> for "Add folder".</param>
/// <param name="ImportedAt">When it was imported (UTC).</param>
public sealed record ArchiveModSource(string FileName, string? Sha256, DateTimeOffset ImportedAt) : ModSource;