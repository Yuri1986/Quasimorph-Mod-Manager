namespace QMM.Core.GameLaunch.Models;

/// <summary>
/// The game build this OS runs directly: <c>Quasimorph.exe</c> on Windows, the native <c>Quasimorph.x86_64</c> on
/// Linux. QMM.Platform registers the running OS's value as an instance.
/// </summary>
/// <param name="FileName">The executable's file name in the game folder.</param>
public sealed record GameExecutable(string FileName);