using QMM.App.Library.Abstractions;
using QMM.App.Library.ViewModels;
using QMM.Core.Library.Models;

namespace QMM.App.Library.Services;

/// <summary>
/// <see cref="IModRowOrdering" />. Names and authors compare in the current culture, ignoring case, like the search;
/// dates are the UTC times QMM recorded. The sort is stable, so rows that tie on name keep their scan order.
/// </summary>
public sealed class ModRowOrdering : IModRowOrdering
{
    /// <inheritdoc />
    public IReadOnlyList<ModRowViewModel> Sort(
        IEnumerable<ModRowViewModel> rows,
        ModSortOrder order,
        IReadOnlyDictionary<string, string> authors)
    {
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentNullException.ThrowIfNull(order);
        ArgumentNullException.ThrowIfNull(authors);

        var byName = StringComparer.CurrentCultureIgnoreCase;
        var grouped = rows.OrderBy(row => row.CanBeActive ? 0 : 1);
        var sorted = order.Key switch
        {
            ModSortKey.Author => ByValue(grouped, row => authors.GetValueOrDefault(row.Folder), byName, order.Direction),
            ModSortKey.Installed => ByValue(grouped, row => row.Mod.State?.InstalledAt, Comparer<DateTimeOffset?>.Default, order.Direction),
            ModSortKey.Updated => ByValue(grouped, UploadedAt, Comparer<DateTimeOffset?>.Default, order.Direction),
            _ => order.Direction == SortDirection.Descending
                ? grouped.ThenByDescending(row => row.Title, byName)
                : grouped.ThenBy(row => row.Title, byName),
        };
        return [.. sorted];
    }

    // When the installed copy was published: the Workshop item's time_updated, or the GitHub release's published_at.
    private static DateTimeOffset? UploadedAt(ModRowViewModel row) => row.Mod.Source switch
    {
        WorkshopModSource => row.Mod.State?.TimeUpdated,
        GitHubModSource gitHub => gitHub.PublishedAt,
        _ => null,
    };

    // Rows with a value first, in the direction asked, then rows without one; ties by name, A to Z.
    private static IOrderedEnumerable<ModRowViewModel> ByValue<TValue>(
        IOrderedEnumerable<ModRowViewModel> rows,
        Func<ModRowViewModel, TValue?> value,
        IComparer<TValue?> comparer,
        SortDirection direction)
    {
        var withValueFirst = rows.ThenBy(row => value(row) is null ? 1 : 0);
        var byValue = direction == SortDirection.Descending
            ? withValueFirst.ThenByDescending(value, comparer)
            : withValueFirst.ThenBy(value, comparer);
        return byValue.ThenBy(row => row.Title, StringComparer.CurrentCultureIgnoreCase);
    }
}