namespace QMM.App.Import.Models;

/// <summary>
/// What importing one archive, folder or dropped path did: <see cref="ImportFailed" />, <see cref="ImportSkipped" /> or
/// <see cref="ImportFinished" />.
/// </summary>
/// <param name="Name">The archive's or folder's file name, as the user knows it.</param>
public abstract record ImportOutcome(string Name);