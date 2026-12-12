using System.Runtime.InteropServices;

using Microsoft.Extensions.Logging;

using QMM.App.WorkshopBrowser.Abstractions;

namespace QMM.App.WorkshopBrowser.Services;

/// <summary>
/// <see cref="IWorkshopScriptRunner" />: the one place that knows which engine failures mean "the page went away" and
/// how the browser's unawaited work is logged. Holds no state (register it as transient).
/// </summary>
public sealed class WorkshopScriptRunner : IWorkshopScriptRunner
{
    private readonly ILogger<WorkshopScriptRunner> _logger;

    public WorkshopScriptRunner(ILogger<WorkshopScriptRunner> logger)
    {
        ArgumentNullException.ThrowIfNull(logger);
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<bool> TryRunAsync(IWorkshopWebView webView, string script, string scriptName)
    {
        ArgumentNullException.ThrowIfNull(webView);
        try
        {
            await webView.RunScriptAsync(script);
            return true;
        }
        catch (Exception exception) when (exception is InvalidOperationException or OperationCanceledException or COMException)
        {
            // The page may already be gone; the next completed navigation runs the script again. No caller can cancel
            // this run (it takes no token), so a cancellation is the engine's own, for a page that went away.
            if (_logger.IsEnabled(LogLevel.Debug))
            {
                _logger.LogDebug(exception, "The {Script} didn't run", scriptName);
            }
            return false;
        }
    }

    /// <inheritdoc />
    // Page events can't await their work; this awaits it, so a failure is logged here instead of going unobserved.
    public async void Observe(Task task, string action)
    {
        try
        {
            await task;
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "The Workshop browser couldn't {Action}", action);
        }
    }
}