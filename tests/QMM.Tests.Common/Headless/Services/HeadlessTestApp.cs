using Avalonia;

using QMM.App.Theme.Views;

namespace QMM.Tests.Common.Headless.Services;

/// <summary>
/// The Avalonia application used by headless UI tests: QMM's theme (Fluent plus QMM's palette and icons) without the desktop lifetime.
/// </summary>
public sealed class HeadlessTestApp : Application
{
    /// <inheritdoc />
    public override void Initialize() => Styles.Add(new QmmTheme());
}