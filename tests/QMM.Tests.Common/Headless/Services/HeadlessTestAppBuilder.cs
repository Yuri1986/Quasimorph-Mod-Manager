using Avalonia;
using Avalonia.Headless;

namespace QMM.Tests.Common.Headless.Services;

/// <summary>
/// Entry point that <see cref="HeadlessUnitTestSession" /> uses to build the headless app.
/// </summary>
public static class HeadlessTestAppBuilder
{
    /// <summary>
    /// Builds the headless app with Skia rendering, so screenshots can be captured later.
    /// </summary>
    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<HeadlessTestApp>()
            .UseSkia()
            .WithInterFont()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false });
}