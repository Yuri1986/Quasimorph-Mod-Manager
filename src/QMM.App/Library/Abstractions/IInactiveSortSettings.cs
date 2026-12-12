using QMM.Core.Library.Models;

namespace QMM.App.Library.Abstractions;

/// <summary>
/// The Inactive list's saved sort order: <c>inactiveSort</c> in <c>settings.json</c> (issue #177). A file that can't be
/// read or written is logged, not thrown.
/// </summary>
public interface IInactiveSortSettings
{
    /// <summary>
    /// Reads the saved order.
    /// </summary>
    /// <returns>The saved order, with the default for a part that isn't saved; <see langword="null" /> when
    /// <c>settings.json</c> can't be read (logged).</returns>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken" /> was cancelled.</exception>
    Task<ModSortOrder?> LoadAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Saves <paramref name="order" /> as the order for the next start; a file that can't be written is logged.
    /// </summary>
    Task SaveAsync(ModSortOrder order);
}