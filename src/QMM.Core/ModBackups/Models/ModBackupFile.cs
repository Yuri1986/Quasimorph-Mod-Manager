using System.Text.Json;
using System.Text.Json.Serialization;

namespace QMM.Core.ModBackups.Models;

/// <summary>
/// The QMM metadata file inside a mod backup (spec "Mod backups"): <c>qmm-backup.json</c> at the root of the zip,
/// next to the mod's folder. It says which mod the backup holds and where QMM got it from, so importing the backup
/// restores the mod with its source.
/// </summary>
/// <param name="Format">Always <see cref="FormatName" />.</param>
/// <param name="Version">The format's version, <see cref="CurrentVersion" /> when written.</param>
/// <param name="CreatedAt">When the backup was made (UTC).</param>
/// <param name="Mod">The mod in the backup.</param>
public sealed record ModBackupFile(string Format, int Version, DateTimeOffset CreatedAt, ModBackupEntry? Mod)
{
    /// <summary>
    /// The metadata file's name at the root of the backup.
    /// </summary>
    public const string FileName = "qmm-backup.json";

    /// <summary>
    /// The value of <see cref="Format" />.
    /// </summary>
    public const string FormatName = "qmm-mod-backup";

    /// <summary>
    /// The version this QMM writes and the newest it reads.
    /// </summary>
    public const int CurrentVersion = 1;

    /// <summary>
    /// The options the file is written and read with: web names, indented, without <see langword="null" /> values.
    /// Read-only from the start, so no caller can change the format for everyone else.
    /// </summary>
    public static readonly JsonSerializerOptions SerializerOptions = CreateSerializerOptions();

    private static JsonSerializerOptions CreateSerializerOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web)
        {
            WriteIndented = true,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        };
        options.MakeReadOnly(populateMissingResolver: true);
        return options;
    }
}