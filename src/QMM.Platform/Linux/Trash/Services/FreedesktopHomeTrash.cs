using System.Globalization;
using System.IO.Abstractions;
using System.Text;

using QMM.Core.Host.Abstractions;
using QMM.Core.Time.Abstractions;
using QMM.Core.Trash.Abstractions;
using QMM.Core.Trash.Exceptions;

namespace QMM.Platform.Linux.Trash.Services;

/// <summary>
/// <see cref="ISystemTrash" /> that follows the freedesktop.org Trash specification for the home trash,
/// <c>$XDG_DATA_HOME/Trash</c> (default <c>~/.local/share/Trash</c>). Items on another file system fail, because the
/// home trash only takes items it can rename into place.
/// </summary>
public sealed class FreedesktopHomeTrash(IFileSystem fileSystem, ISystemEnvironment environment, IClock clock)
    : ISystemTrash
{
    private const string InfoExtension = ".trashinfo";

    /// <inheritdoc />
    public string Name => "freedesktop trash";

    /// <inheritdoc />
    public Task MoveToTrashAsync(string path, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        cancellationToken.ThrowIfCancellationRequested();

        var source = fileSystem.Path.TrimEndingDirectorySeparator(fileSystem.Path.GetFullPath(path));
        var trash = fileSystem.Path.Combine(GetDataHome(), "Trash");
        var filesFolder = fileSystem.Path.Combine(trash, "files");
        var infoFolder = fileSystem.Path.Combine(trash, "info");
        try
        {
            fileSystem.Directory.CreateDirectory(filesFolder);
            fileSystem.Directory.CreateDirectory(infoFolder);
            var (name, infoFile) = ReserveName(infoFolder, filesFolder, fileSystem.Path.GetFileName(source), source);
            try
            {
                var target = fileSystem.Path.Combine(filesFolder, name);
                if (fileSystem.Directory.Exists(source))
                {
                    fileSystem.Directory.Move(source, target);
                }
                else
                {
                    fileSystem.File.Move(source, target);
                }
            }
            catch
            {
                fileSystem.File.Delete(infoFile);
                throw;
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new SystemTrashException($"Couldn't move it to {trash}: {exception.Message}", exception);
        }

        return Task.CompletedTask;
    }

    /// <summary>
    /// Creates <c>info/&lt;name&gt;.trashinfo</c> with <see cref="FileMode.CreateNew" />, which reserves the name in
    /// <c>files/</c> as the specification requires. Tries <c>name</c>, <c>name.2</c>, <c>name.3</c>, ...
    /// </summary>
    private (string Name, string InfoFile) ReserveName(
        string infoFolder,
        string filesFolder,
        string originalName,
        string source)
    {
        var content = Encoding.UTF8.GetBytes(CreateInfo(source));
        for (var attempt = 1; ; attempt++)
        {
            var name = attempt == 1
                ? originalName
                : string.Create(CultureInfo.InvariantCulture, $"{originalName}.{attempt}");
            var infoFile = fileSystem.Path.Combine(infoFolder, name + InfoExtension);
            var filesEntry = fileSystem.Path.Combine(filesFolder, name);
            if (fileSystem.File.Exists(infoFile) || fileSystem.Directory.Exists(filesEntry)
                || fileSystem.File.Exists(filesEntry))
            {
                continue;
            }

            try
            {
                using var stream = fileSystem.FileStream.New(infoFile, FileMode.CreateNew, FileAccess.Write);
                stream.Write(content);
                return (name, infoFile);
            }
            catch (IOException) when (fileSystem.File.Exists(infoFile))
            {
                // Another program took the name in the meantime: try the next one.
            }
        }
    }

    private string CreateInfo(string source)
    {
        // The specification asks for local time, without a time zone.
        var deletionDate = clock.UtcNow.ToLocalTime().ToString("yyyy-MM-dd'T'HH:mm:ss", CultureInfo.InvariantCulture);
        return $"[Trash Info]\nPath={EncodePath(source)}\nDeletionDate={deletionDate}\n";
    }

    private static string EncodePath(string path) =>
        string.Join('/', path.Split('/').Select(Uri.EscapeDataString));

    private string GetDataHome()
    {
        // As the XDG Base Directory spec requires, a relative XDG_DATA_HOME is ignored.
        var dataHome = environment.GetEnvironmentVariable("XDG_DATA_HOME");
        if (!string.IsNullOrEmpty(dataHome) && fileSystem.Path.IsPathRooted(dataHome))
        {
            return dataHome;
        }

        var home = environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        return string.IsNullOrEmpty(home)
            ? throw new SystemTrashException("The home folder is unknown.")
            : fileSystem.Path.Combine(home, ".local", "share");
    }
}