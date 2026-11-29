using QMM.Core.Trash.Exceptions;

namespace QMM.Core.Trash.Abstractions;

/// <summary>
/// One way of using the OS's own trash (Recycle Bin, freedesktop trash, Finder). Each OS registers one or more, in the
/// order they are tried.
/// </summary>
public interface ISystemTrash
{
    /// <summary>
    /// A short name for messages, for example <c>gio trash</c>.
    /// </summary>
    string Name { get; }

    /// <summary>
    /// Moves the existing folder or file at the absolute <paramref name="path" /> to the trash.
    /// </summary>
    /// <exception cref="SystemTrashException">The item couldn't be trashed; it is still where it was.</exception>
    Task MoveToTrashAsync(string path, CancellationToken cancellationToken);
}