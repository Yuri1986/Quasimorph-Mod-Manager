using System.Globalization;
using System.IO.Abstractions;
using System.Text;

using QMM.Core.Host.Abstractions;
using QMM.Core.Host.Exceptions;
using QMM.Core.Time.Abstractions;
using QMM.Core.Trash.Abstractions;
using QMM.Core.Trash.Exceptions;

namespace QMM.Platform.Linux.Trash.Services;

/// <summary>
/// <see cref="ISystemTrash" /> that follows the freedesktop.org Trash specification for the home trash,
/// <c>$XDG_DATA_HOME/Trash</c> (default <c>~/.local/share/Trash</c>). Items on another file system fail, because the
/// home trash only takes items it can rename into place.
/// </summary>
public sealed class FreedesktopHomeTrash : ISystemTrash
{
    private const string InfoExtension = ".trashinfo";

    private readonly IFileSystem _fileSystem;
    private readonly IXdgDirectories _xdg;
    private readonly IClock _clock;

    public FreedesktopHomeTrash(IFileSystem fileSystem, IXdgDirectories xdg, IClock clock)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(xdg);
        ArgumentNullException.ThrowIfNull(clock);
        _fileSystem = fileSystem;
        _xdg = xdg;
        _clock = clock;
    }

    /// <inheritdoc />
    public string Name => "freedesktop trash";

    /// <inheritdoc />
    public Task MoveToTrashAsync(string path, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        cancellationToken.ThrowIfCancellationRequested();

        // Creating the info file and moving the item block, so keep them off the caller's (UI) thread.
        return Task.Run(() => MoveToTrash(path), cancellationToken);
    }

    private void MoveToTrash(string path)
    {
        var source = _fileSystem.Path.TrimEndingDirectorySeparator(_fileSystem.Path.GetFullPath(path));
        var trash = _fileSystem.Path.Combine(GetDataHome(), "Trash");
        var filesFolder = _fileSystem.Path.Combine(trash, "files");
        var infoFolder = _fileSystem.Path.Combine(trash, "info");
        try
        {
            _fileSystem.Directory.CreateDirectory(filesFolder);
            _fileSystem.Directory.CreateDirectory(infoFolder);
            var (name, infoFile) = ReserveName(infoFolder, filesFolder, _fileSystem.Path.GetFileName(source), source);
            try
            {
                var target = _fileSystem.Path.Combine(filesFolder, name);
                if (_fileSystem.Directory.Exists(source))
                {
                    _fileSystem.Directory.Move(source, target);
                }
                else
                {
                    _fileSystem.File.Move(source, target);
                }
            }
            catch
            {
                _fileSystem.File.Delete(infoFile);
                throw;
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new SystemTrashException($"Couldn't move it to {trash}: {exception.Message}", exception);
        }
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
            var infoFile = _fileSystem.Path.Combine(infoFolder, name + InfoExtension);
            var filesEntry = _fileSystem.Path.Combine(filesFolder, name);
            if (_fileSystem.File.Exists(infoFile) || _fileSystem.Directory.Exists(filesEntry)
                || _fileSystem.File.Exists(filesEntry))
            {
                continue;
            }

            try
            {
                using var stream = _fileSystem.FileStream.New(infoFile, FileMode.CreateNew, FileAccess.Write);
                stream.Write(content);
                return (name, infoFile);
            }
            catch (IOException) when (_fileSystem.File.Exists(infoFile))
            {
                // Another program took the name in the meantime: try the next one.
            }
        }
    }

    private string CreateInfo(string source)
    {
        // The specification asks for local time, without a time zone.
        var deletionDate = _clock.UtcNow.ToLocalTime().ToString("yyyy-MM-dd'T'HH:mm:ss", CultureInfo.InvariantCulture);
        return $"[Trash Info]\nPath={EncodePath(source)}\nDeletionDate={deletionDate}\n";
    }

    private static string EncodePath(string path) =>
        string.Join('/', path.Split('/').Select(Uri.EscapeDataString));

    private string GetDataHome()
    {
        try
        {
            return _xdg.DataHome;
        }
        catch (HomeFolderNotFoundException exception)
        {
            throw new SystemTrashException(exception.Message, exception);
        }
    }
}