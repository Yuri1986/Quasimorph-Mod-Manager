using System.IO.Compression;

namespace QMM.Tests.E2E.Support.Services;

/// <summary>
/// Makes the archives the import scenarios pick in the file dialog, inside the root folder given to the
/// constructor (a fake install's temp folder): zips of one or several mod folders, and archives QMM must refuse.
/// </summary>
public sealed class ArchiveBuilder
{
    private readonly string _root;

    public ArchiveBuilder(string root)
    {
        _root = root;
    }

    /// <summary>
    /// A zip of mod folders, each with a <c>modmanifest.json</c> naming its UniqueModName.
    /// </summary>
    /// <param name="fileName">The archive's file name, for example <c>pack.zip</c>.</param>
    /// <param name="mods">Each mod's folder (its path inside the archive) and UniqueModName.</param>
    public string ModZip(string fileName, params (string Folder, string UniqueModName)[] mods)
    {
        ArgumentNullException.ThrowIfNull(mods);
        var path = Path.Combine(_root, fileName);
        using var zip = ZipFile.Open(path, ZipArchiveMode.Create);
        foreach (var (folder, uniqueModName) in mods)
        {
            Write(zip, $"{folder}/modmanifest.json", $$"""{ "UniqueModName": "{{uniqueModName}}", "Assemblies": [] }""");
            Write(zip, $"{folder}/readme.txt", uniqueModName);
        }

        return path;
    }

    /// <summary>
    /// A zip with a mod whose second entry climbs out of the extraction folder (zip-slip).
    /// </summary>
    public string ZipSlip(string fileName)
    {
        var path = Path.Combine(_root, fileName);
        using var zip = ZipFile.Open(path, ZipArchiveMode.Create);
        Write(zip, "Slip/modmanifest.json", """{ "UniqueModName": "QMM_E2E_Slip", "Assemblies": [] }""");
        Write(zip, "../qmm-e2e-escaped.txt", "outside");
        return path;
    }

    /// <summary>
    /// A zip of files with no <c>modmanifest.json</c> anywhere.
    /// </summary>
    public string NoManifest(string fileName)
    {
        var path = Path.Combine(_root, fileName);
        using var zip = ZipFile.Open(path, ZipArchiveMode.Create);
        Write(zip, "NotAMod/readme.txt", "no manifest here");
        return path;
    }

    /// <summary>
    /// A file named like a 7-Zip archive (QMM refuses it by its extension before reading it).
    /// </summary>
    public string SevenZip(string fileName)
    {
        var path = Path.Combine(_root, fileName);
        File.WriteAllBytes(path, [0x37, 0x7A, 0xBC, 0xAF, 0x27, 0x1C, 0x00, 0x04]);
        return path;
    }

    private static void Write(ZipArchive zip, string entryName, string content)
    {
        using var writer = new StreamWriter(zip.CreateEntry(entryName).Open());
        writer.Write(content);
    }
}