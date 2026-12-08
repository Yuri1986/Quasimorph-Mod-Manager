using QMM.Core.Import.Models;
using QMM.Core.Installation.Abstractions;

namespace QMM.Core.ModBackups.Models;

/// <summary>
/// The mod of a backup being imported, with the source it is installed with: a Workshop item or a GitHub mod keeps its
/// recorded source (Workshop ID and update baseline, or repository and release), so QMM updates it as before.
/// </summary>
/// <param name="Root">The found mod the backup's metadata names.</param>
/// <param name="Backup">The metadata.</param>
/// <param name="Source">What the installer gets for <paramref name="Root" />.</param>
public sealed record RestoredMod(FoundModRoot Root, ModBackupEntry Backup, IModSource Source);