using QMM.Core.ModUpdates.Models;

namespace QMM.Tests.Common.ModUpdates.Services;

/// <summary>
/// Records each reported item stage synchronously, in order.
/// </summary>
public sealed class RecordingItemProgress : IProgress<ModUpdateItemProgress>
{
    /// <summary>
    /// The reports, in order.
    /// </summary>
    public List<ModUpdateItemProgress> Reports { get; } = [];

    /// <summary>
    /// The stages reported for <paramref name="key" />, in order.
    /// </summary>
    public IReadOnlyList<ModUpdateItemStage> StagesOf(string key) =>
        [.. Reports.Where(report => report.Key == key).Select(report => report.Stage)];

    /// <inheritdoc />
    public void Report(ModUpdateItemProgress value) => Reports.Add(value);
}