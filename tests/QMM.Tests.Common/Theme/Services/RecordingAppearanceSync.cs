using QMM.App.Theme.Abstractions;
using QMM.Core.Settings.Models;

namespace QMM.Tests.Common.Theme.Services;

/// <summary>
/// <see cref="IAppearanceSync" /> that records previews instead of painting the app.
/// </summary>
public sealed class RecordingAppearanceSync : IAppearanceSync
{
    /// <summary>
    /// The looks previewed, in order.
    /// </summary>
    public List<(ThemeSetting Theme, AccentSetting Accent)> Previews { get; } = [];

    /// <summary>
    /// How often <see cref="EndPreview" /> was called.
    /// </summary>
    public int EndPreviewCount { get; private set; }

    /// <inheritdoc />
    public void Start()
    {
    }

    /// <inheritdoc />
    public void Preview(ThemeSetting theme, AccentSetting accent) => Previews.Add((theme, accent));

    /// <inheritdoc />
    public void EndPreview() => EndPreviewCount++;
}