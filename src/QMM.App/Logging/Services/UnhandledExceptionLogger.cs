using Avalonia.Threading;

using Microsoft.Extensions.Logging;

using QMM.App.Logging.Abstractions;
using QMM.Core.Logging.Abstractions;

namespace QMM.App.Logging.Services;

/// <summary>
/// <see cref="IUnhandledExceptionLogger" />: UI-thread and process crashes are <c>Critical</c>, unobserved tasks
/// <c>Error</c>. When the process is about to die, the log is flushed first. Register it as a singleton: it holds
/// event subscriptions, released on dispose.
/// </summary>
public sealed class UnhandledExceptionLogger : IUnhandledExceptionLogger, IDisposable
{
    private readonly ILogger<UnhandledExceptionLogger> _logger;
    private readonly ILogFlusher _flusher;
    private Exception? _lastUiException;
    private bool _attached;

    public UnhandledExceptionLogger(ILogger<UnhandledExceptionLogger> logger, ILogFlusher flusher)
    {
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(flusher);
        _logger = logger;
        _flusher = flusher;
    }

    /// <inheritdoc />
    public void Attach()
    {
        if (_attached)
        {
            return;
        }

        AppDomain.CurrentDomain.UnhandledException += OnProcessException;
        TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;
        Dispatcher.UIThread.UnhandledException += OnUiThreadException;
        _attached = true;
    }

    public void Dispose()
    {
        if (!_attached)
        {
            return;
        }

        AppDomain.CurrentDomain.UnhandledException -= OnProcessException;
        TaskScheduler.UnobservedTaskException -= OnUnobservedTaskException;
        Dispatcher.UIThread.UnhandledException -= OnUiThreadException;
        _attached = false;
    }

    /// <summary>
    /// Logs an exception the UI thread didn't handle. The process crashes afterwards, so the process handler flushes.
    /// </summary>
    public void LogUiThreadException(Exception exception)
    {
        _lastUiException = exception;
        _logger.LogCritical(exception, "Unhandled exception on the UI thread");
    }

    /// <summary>
    /// Logs a faulted task whose exception nobody observed.
    /// </summary>
    public void LogUnobservedTaskException(Exception exception) =>
        _logger.LogError(exception, "Unobserved exception in a background task");

    /// <summary>
    /// Logs an exception that reached the process, then flushes the log if the process is terminating. An exception
    /// already logged from the UI thread isn't logged twice.
    /// </summary>
    public void LogProcessException(object exceptionObject, bool isTerminating)
    {
        if (!ReferenceEquals(exceptionObject, _lastUiException))
        {
            var level = isTerminating ? LogLevel.Critical : LogLevel.Error;
            if (_logger.IsEnabled(level))
            {
                _logger.Log(
                    level,
                    exceptionObject as Exception,
                    "Unhandled exception (process terminating: {IsTerminating}): {ExceptionObject}",
                    isTerminating,
                    exceptionObject);
            }
        }

        if (isTerminating)
        {
            _flusher.FlushAndClose();
        }
    }

    private void OnProcessException(object? sender, UnhandledExceptionEventArgs e) =>
        LogProcessException(e.ExceptionObject, e.IsTerminating);

    private void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e) =>
        LogUnobservedTaskException(e.Exception);

    private void OnUiThreadException(object? sender, DispatcherUnhandledExceptionEventArgs e) =>
        LogUiThreadException(e.Exception);
}