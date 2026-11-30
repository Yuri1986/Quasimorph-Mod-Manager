namespace QMM.Core.SelfUpdate.Models;

/// <summary>
/// A newer QMM that the update prompt offers (spec "QMM self-update").
/// </summary>
/// <param name="CurrentVersion">The running version, for example <c>0.1.0</c>.</param>
/// <param name="NewVersion">The offered version, without the tag's <c>v</c>, for example <c>0.1.1</c>.</param>
/// <param name="ReleaseNotes">The release notes (Markdown or plain text), or <see langword="null" /> when there are
/// none.</param>
/// <param name="ReleasePage">The release's page on GitHub.</param>
/// <param name="UpdatesInPlace"><see langword="true" /> when "Update now" downloads, applies and restarts (a Velopack
/// install); <see langword="false" /> when it only opens <paramref name="ReleasePage" /> (a manual copy).</param>
public sealed record SelfUpdateOffer(
    string CurrentVersion,
    string NewVersion,
    string? ReleaseNotes,
    Uri ReleasePage,
    bool UpdatesInPlace);