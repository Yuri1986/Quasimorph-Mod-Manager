using Avalonia;
using Avalonia.Themes.Fluent;

namespace QMM.Tests.Common.Headless.Services;

/// <summary>
/// The Avalonia application used by headless UI tests: QMM's theme without the desktop lifetime.
/// </summary>
public sealed class HeadlessTestApp : Application
{
    /// <inheritdoc />
    public override void Initialize() => Styles.Add(new FluentTheme());
}