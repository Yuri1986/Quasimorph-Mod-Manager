namespace QMM.App.Import.Models;

/// <summary>
/// The archive or folder couldn't be read (not found, an unsupported format, no <c>modmanifest.json</c>, a zip-slip
/// entry, over the caps), so nothing was installed from it.
/// </summary>
/// <param name="Name">The archive's or folder's file name.</param>
/// <param name="Error">Why, in plain words.</param>
public sealed record ImportFailed(string Name, string Error) : ImportOutcome(Name);