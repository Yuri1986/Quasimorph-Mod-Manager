using QMM.Core.Installation.Models;

namespace QMM.Core.Installation.Abstractions;

/// <summary>
/// Puts a mod's files into its folder with the safe swap (spec Rules 2 and 3).
/// </summary>
public interface IModFolderSwapper
{
    /// <summary>
    /// Copies <paramref name="modRoot" /> into <c>&lt;target&gt;.qmm-tmp</c>, renames an existing target to
    /// <c>.qmm-old</c>, renames the copy into place, copies back the config-like files (<c>.txt</c>, <c>.ini</c>,
    /// <c>.cfg</c>, <c>.config</c>, <c>.json</c>, <c>.yaml</c>, <c>.yml</c>, <c>.toml</c>) of the old folder that the
    /// new version doesn't contain, and trashes <c>.qmm-old</c>. When a step before the final rename fails (or is cancelled), the
    /// copy is deleted and the old folder is put back, then the exception is rethrown. A <c>.qmm-old</c> left by an
    /// earlier interrupted swap is trashed first (or renamed back into place when the target is missing).
    /// </summary>
    /// <param name="modRoot">The mod's root folder; it is only read.</param>
    /// <param name="targetPath">The full path of the target folder under the mods folder.</param>
    /// <param name="cancellationToken">Checked while copying, before the old folder is touched.</param>
    /// <returns>
    /// The user files copied back, as paths relative to the target, and why the old folder couldn't be read when that
    /// failed (the new version stays in place).
    /// </returns>
    /// <exception cref="IOException">A step failed; the message names the folder. A <c>.qmm-old</c> left next to an
    /// existing target that can't be trashed fails the swap this way before anything else is touched.</exception>
    Task<ModFolderSwapResult> SwapAsync(string modRoot, string targetPath, CancellationToken cancellationToken = default);
}