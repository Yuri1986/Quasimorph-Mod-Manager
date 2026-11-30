using System.Globalization;
using System.Text.Json;

using QMM.Core.WorkshopBrowser.Abstractions;
using QMM.Core.WorkshopBrowser.Models;

namespace QMM.Core.WorkshopBrowser.Services;

/// <summary>
/// <see cref="IWorkshopPageStateScript" /> with <see cref="JsonSerializer" />. The IDs are sorted strings, so the script
/// is the same for the same state and JavaScript never rounds a large ID.
/// </summary>
public sealed class WorkshopPageStateScript : IWorkshopPageStateScript
{
    /// <inheritdoc />
    public string Build(WorkshopPageState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        var json = JsonSerializer.Serialize(new Dictionary<string, string[]>
        {
            ["installed"] = Texts(state.Installed),
            ["queued"] = Texts(state.Queued),
        });
        return $"if (typeof window.qmmSetState === 'function') {{ window.qmmSetState({json}); }}";
    }

    private static string[] Texts(IEnumerable<ulong> ids) =>
        [.. ids.Distinct().Order().Select(id => id.ToString(CultureInfo.InvariantCulture))];
}