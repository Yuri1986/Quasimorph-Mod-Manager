namespace QMM.Core.AppData.Models;

/// <summary>
/// How <c>&lt;AppData&gt;</c> is chosen.
/// </summary>
/// <param name="RootOverride">
/// The <c>--app-data</c> folder, or <see langword="null" /> for the platform default. A relative path is resolved
/// against the current folder.
/// </param>
public sealed record AppDataOptions(string? RootOverride);