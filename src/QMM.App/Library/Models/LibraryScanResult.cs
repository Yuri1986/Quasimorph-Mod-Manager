using QMM.Core.Library.Models;
using QMM.Core.LoadFailures.Models;

namespace QMM.App.Library.Models;

/// <summary>
/// What one library scan found, handed to the library on the UI thread.
/// </summary>
/// <param name="Snapshot">The installed mods, the load order and the problems.</param>
/// <param name="LoadFailures">The load failures of the last game start, or <see langword="null" /> when Player.log
/// wasn't read.</param>
public sealed record LibraryScanResult(LibrarySnapshot Snapshot, PlayerLogReport? LoadFailures);