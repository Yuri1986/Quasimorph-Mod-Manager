using Microsoft.Extensions.Logging.Testing;

using NSubstitute;

using QMM.App.Logging.Services;
using QMM.Core.Logging.Abstractions;

namespace QMM.Tests.Unit.Logging.WhenExceptionIsUnhandled;

public abstract class UnhandledExceptionTestBase : IDisposable
{
    protected UnhandledExceptionTestBase()
    {
        Handler = new UnhandledExceptionLogger(Logger, Flusher);
    }

    protected FakeLogger<UnhandledExceptionLogger> Logger { get; } = new();

    protected ILogFlusher Flusher { get; } = Substitute.For<ILogFlusher>();

    protected UnhandledExceptionLogger Handler { get; }

    protected InvalidOperationException Exception { get; } = new("boom");

    public void Dispose()
    {
        Handler.Dispose();
        GC.SuppressFinalize(this);
    }
}