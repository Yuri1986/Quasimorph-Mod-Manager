namespace QMM.Core.Library.Models;

/// <summary>
/// A local archive; not updatable (the user re-imports a newer archive).
/// </summary>
/// <param name="FileName">The archive's file name, without its folder.</param>
/// <param name="Sha256">The archive's SHA-256, lowercase hex.</param>
/// <param name="ImportedAt">When it was imported (UTC).</param>
public sealed record ArchiveModSource(string FileName, string Sha256, DateTimeOffset ImportedAt) : ModSource;