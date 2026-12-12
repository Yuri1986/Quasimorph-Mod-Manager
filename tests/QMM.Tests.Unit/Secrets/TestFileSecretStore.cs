using System.IO.Abstractions;

using Microsoft.Extensions.Logging;

using QMM.Core.AppData.Abstractions;
using QMM.Platform.Shared.Secrets.Services;

namespace QMM.Tests.Unit.Secrets;

/// <summary>
/// <see cref="FileSecretStoreBase" /> with a stand-in for the OS protection: the value is stored after a marker, and a
/// file without the marker can't be read (like a blob the OS can no longer decrypt).
/// </summary>
public sealed class TestFileSecretStore : FileSecretStoreBase
{
    /// <summary>
    /// What a readable secret file starts with.
    /// </summary>
    public const string Marker = "protected:";

    public TestFileSecretStore(IFileSystem fileSystem, IAppDataPaths paths, ILogger logger)
        : base(fileSystem, paths, logger)
    {
    }

    /// <summary>
    /// When set, <see cref="WriteNewFile" /> creates the file with half the value and then throws, like a full disk.
    /// </summary>
    public bool FailWrites { get; set; }

    /// <summary>
    /// The paths <see cref="WriteNewFile" /> was given, in order.
    /// </summary>
    public List<string> WrittenFiles { get; } = [];

    /// <inheritdoc />
    protected override string ReadValue(string file)
    {
        var content = FileSystem.File.ReadAllText(file);
        return content.StartsWith(Marker, StringComparison.Ordinal)
            ? content[Marker.Length..]
            : throw new IOException("The secret can't be unprotected.");
    }

    /// <inheritdoc />
    protected override void WriteNewFile(string file, string value)
    {
        WrittenFiles.Add(file);

        // CreateNew, like the OS stores: a file left at this path makes the write fail.
        using var stream = FileSystem.FileStream.New(file, FileMode.CreateNew, FileAccess.Write);
        using var writer = new StreamWriter(stream);
        if (FailWrites)
        {
            writer.Write(Marker + value[..(value.Length / 2)]);
            writer.Flush();
            throw new IOException("There is not enough space on the disk.");
        }

        writer.Write(Marker + value);
    }
}