using Microsoft.Extensions.Logging.Testing;

using QMM.App.Operations.Services;
using QMM.Tests.Common.Dialogs.Services;
using QMM.Tests.Common.Settings.Services;

namespace QMM.Tests.Unit.Operations;

/// <summary>
/// An <see cref="OperationGuard" /> over the substitute preflight setup, with recorded dialogs and log entries.
/// </summary>
public abstract class GuardTestBase : OperationsTestBase
{
    protected GuardTestBase() => Guard = new OperationGuard(Preflight, Dialogs, SettingsWindow, Logger);

    protected RecordingDialogService Dialogs { get; } = new();

    protected RecordingSettingsWindowOpener SettingsWindow { get; } = new();

    protected FakeLogger<OperationGuard> Logger { get; } = new();

    protected OperationGuard Guard { get; }
}