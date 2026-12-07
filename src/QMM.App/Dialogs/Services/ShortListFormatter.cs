using System.Globalization;

using QMM.App.Dialogs.Abstractions;

namespace QMM.App.Dialogs.Services;

/// <summary>
/// <see cref="IShortListFormatter" /> that names the first <see cref="MaxListed" /> items.
/// </summary>
public sealed class ShortListFormatter : IShortListFormatter
{
    /// <summary>
    /// How many items are named before "and N more".
    /// </summary>
    public const int MaxListed = 10;

    /// <inheritdoc />
    public IReadOnlyList<string> Lines(IReadOnlyList<string> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        var lines = items.Take(MaxListed).Select(item => "• " + item).ToList();
        if (items.Count > MaxListed)
        {
            lines.Add(string.Create(CultureInfo.CurrentCulture, $"• and {items.Count - MaxListed} more"));
        }

        return lines;
    }
}