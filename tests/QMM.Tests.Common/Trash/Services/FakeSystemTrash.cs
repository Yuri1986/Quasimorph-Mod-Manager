using System.IO.Abstractions;

using QMM.Core.Trash.Abstractions;
using QMM.Core.Trash.Exceptions;

namespace QMM.Tests.Common.Trash.Services;

/// <summary>
/// <see cref="ISystemTrash" /> that either deletes the item from a fake file system (as if it went to the trash) or
/// fails with a <see cref="SystemTrashException" />. Records every path it was given.
/// </summary>
public sealed class FakeSystemTrash(string name, IFileSystem fileSystem, string? failure = null) : ISystemTrash
{
    /// <summary>
    /// Every path passed in, in order.
    /// </summary>
    public List<string> Calls { get; } = [];

    /// <inheritdoc />
    public string Name => name;

    /// <inheritdoc />
    public Task MoveToTrashAsync(string path, CancellationToken cancellationToken)
    {
        Calls.Add(path);
        if (failure is not null)
        {
            throw new SystemTrashException(failure);
        }

        if (fileSystem.Directory.Exists(path))
        {
            fileSystem.Directory.Delete(path, recursive: true);
        }
        else
        {
            fileSystem.File.Delete(path);
        }

        return Task.CompletedTask;
    }
}