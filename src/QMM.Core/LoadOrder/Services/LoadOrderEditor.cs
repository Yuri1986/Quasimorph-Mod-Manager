using QMM.Core.Library.Models;
using QMM.Core.LoadOrder.Abstractions;

namespace QMM.Core.LoadOrder.Services;

/// <summary>
/// <see cref="ILoadOrderEditor" />: list edits with ordinal name comparison, as the game uses.
/// </summary>
public sealed class LoadOrderEditor : ILoadOrderEditor
{
    /// <inheritdoc />
    public ModLoadOrder CleanUp(ModLoadOrder loadOrder, IReadOnlySet<string> installed)
    {
        ArgumentNullException.ThrowIfNull(loadOrder);
        ArgumentNullException.ThrowIfNull(installed);

        return new ModLoadOrder(
            [.. loadOrder.Order.Where(installed.Contains)],
            [.. loadOrder.Disabled.Where(installed.Contains)]);
    }
}