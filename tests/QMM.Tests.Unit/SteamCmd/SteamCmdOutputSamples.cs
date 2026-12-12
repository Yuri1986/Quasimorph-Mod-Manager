using System.Globalization;

namespace QMM.Tests.Unit.SteamCmd;

/// <summary>
/// SteamCMD output as it appears in a real run (shape and wording), with <c>{folder}</c> standing for the SteamCMD
/// folder. Lines other than the result lines vary by version and system language.
/// </summary>
public static class SteamCmdOutputSamples
{
    public const ulong Downloaded = 3348894966;

    public const ulong Failed = 1000000001;

    public const ulong Silent = 1000000002;

    /// <summary>
    /// A batch where one item downloads, one fails and one gets no result line; with German noise around it.
    /// </summary>
    public static readonly string[] MixedBatch =
    [
        "Redirecting stderr to '{folder}/logs/stderr.txt'",
        "[  0%] Checking for available updates...",
        "[----] Verifying installation...",
        "Steam Console Client (c) Valve Corporation - version 1716584667",
        "-- type 'quit' to exit --",
        "Steam-API wird geladen...OK",
        "Anonyme Verbindung mit Steam Public wird hergestellt...OK",
        "Downloading item 3348894966 ...Success. Downloaded item 3348894966 to \"{folder}/steamapps/workshop/content/2059170/3348894966\" (1542 bytes) ",
        "Downloading item 1000000001 ...ERROR! Download item 1000000001 failed (File Not Found).",
        "Downloading item 1000000002 ...ERROR! Timeout downloading item 1000000002",
    ];

    /// <summary>
    /// A 64-bit Linux without the 32-bit loader: the shell can't find the 32-bit binary's interpreter.
    /// </summary>
    public static readonly string[] Missing32BitLoader =
    [
        "{folder}/steamcmd.sh: line 39: {folder}/linux32/steamcmd: No such file or directory",
    ];

    /// <summary>
    /// A Linux with the loader but without the 32-bit C++ runtime.
    /// </summary>
    public static readonly string[] Missing32BitLibrary =
    [
        "{folder}/linux32/steamcmd: error while loading shared libraries: libstdc++.so.6: cannot open shared object file: No such file or directory",
    ];

    /// <summary>
    /// The result line of a downloaded item.
    /// </summary>
    public static string Success(ulong id) =>
        string.Create(
            CultureInfo.InvariantCulture,
            $"Downloading item {id} ...Success. Downloaded item {id} to \"{{folder}}/steamapps/workshop/content/2059170/{id}\" (10 bytes)");

    /// <summary>
    /// The result line of an item that failed for <paramref name="reason" />.
    /// </summary>
    public static string Failure(ulong id, string reason = "Failure") =>
        string.Create(CultureInfo.InvariantCulture, $"Downloading item {id} ...ERROR! Download item {id} failed ({reason}).");
}