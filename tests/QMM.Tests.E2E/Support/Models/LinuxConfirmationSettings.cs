namespace QMM.Tests.E2E.Support.Models;

/// <summary>
/// What the Linux confirmation job (<c>.github/workflows/linux-confirmation.yml</c>) hands the flows.
/// </summary>
/// <param name="AppPath">The published Linux QMM.</param>
/// <param name="WinePrefix">A Wine prefix made by <c>wineboot</c>, as Heroic makes one.</param>
/// <param name="FakeGameExe">A Windows executable that only waits (built with mingw-w64), run under Wine as the
/// game.</param>
/// <param name="Wine">The Wine launcher, for example <c>wine</c>.</param>
public sealed record LinuxConfirmationSettings(string AppPath, string WinePrefix, string FakeGameExe, string Wine);