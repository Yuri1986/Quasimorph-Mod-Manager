using System.Globalization;
using System.IO.Abstractions;

using QMM.Core.Host.Abstractions;
using QMM.Core.Trash.Abstractions;
using QMM.Core.Trash.Exceptions;

namespace QMM.Platform.MacOS.Trash.Services;

/// <summary>
/// <see cref="ISystemTrash" /> that moves the item into <c>~/.Trash</c> directly, for when Finder can't be used. The
/// item shows up in the Trash, but without "Put Back".
/// </summary>
public sealed class MacOSHomeTrash(IFileSystem fileSystem, ISystemEnvironment environment) : ISystemTrash
{
    /// <inheritdoc />
    public string Name => "~/.Trash";

    /// <inheritdoc />
    public Task MoveToTrashAsync(string path, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        cancellationToken.ThrowIfCancellationRequested();

        var home = environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (string.IsNullOrEmpty(home))
        {
            throw new SystemTrashException("The home folder is unknown.");
        }

        var source = fileSystem.Path.TrimEndingDirectorySeparator(fileSystem.Path.GetFullPath(path));
        var trash = fileSystem.Path.Combine(home, ".Trash");
        try
        {
            fileSystem.Directory.CreateDirectory(trash);
            var target = FreeName(trash, fileSystem.Path.GetFileName(source));
            if (fileSystem.Directory.Exists(source))
            {
                fileSystem.Directory.Move(source, target);
            }
            else
            {
                fileSystem.File.Move(source, target);
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new SystemTrashException($"Couldn't move it to {trash}: {exception.Message}", exception);
        }

        return Task.CompletedTask;
    }

    /// <summary>
    /// <c>name</c>, or <c>name 2</c>, <c>name 3</c>, ... like Finder, when the name is taken.
    /// </summary>
    private string FreeName(string trash, string name)
    {
        var target = fileSystem.Path.Combine(trash, name);
        for (var attempt = 2; fileSystem.Directory.Exists(target) || fileSystem.File.Exists(target); attempt++)
        {
            target = fileSystem.Path.Combine(trash, string.Create(CultureInfo.InvariantCulture, $"{name} {attempt}"));
        }

        return target;
    }
}