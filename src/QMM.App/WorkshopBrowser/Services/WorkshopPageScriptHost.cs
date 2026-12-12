using System.Runtime.InteropServices;

using Microsoft.Extensions.Logging;

using QMM.App.Threading.Abstractions;
using QMM.App.WorkshopBrowser.Abstractions;
using QMM.Core.Queue.Abstractions;
using QMM.Core.WorkshopBrowser.Abstractions;
using QMM.Core.WorkshopBrowser.Models;

namespace QMM.App.WorkshopBrowser.Services;

/// <summary>
/// <see cref="IWorkshopPageScriptHost" /> on <see cref="IWorkshopScriptSource" /> (read on each run, so an edited
/// script is used on the next page) and <see cref="IWorkshopPageStateScript" />. Changes to the queue and the library
/// are pushed once per UI turn, however many rows changed. Register it as a singleton: it holds the attached web view
/// and subscribes to the queue and the library.
/// </summary>
public sealed class WorkshopPageScriptHost : IWorkshopPageScriptHost, IDisposable
{
    private readonly IWorkshopScriptSource _source;
    private readonly IWorkshopPageStateScript _stateScript;
    private readonly IDownloadQueue _queue;
    private readonly IInstalledWorkshopItems _installed;
    private readonly IUiDispatcher _dispatcher;
    private readonly ILogger<WorkshopPageScriptHost> _logger;
    private IWorkshopWebView? _webView;
    private bool _missingLogged;
    // 1 while a push is posted; set from the queue's and the library's Changed events, which may arrive on any thread.
    private int _pushPending;

    public WorkshopPageScriptHost(
        IWorkshopScriptSource source,
        IWorkshopPageStateScript stateScript,
        IDownloadQueue queue,
        IInstalledWorkshopItems installed,
        IUiDispatcher dispatcher,
        ILogger<WorkshopPageScriptHost> logger)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(stateScript);
        ArgumentNullException.ThrowIfNull(queue);
        ArgumentNullException.ThrowIfNull(installed);
        ArgumentNullException.ThrowIfNull(dispatcher);
        ArgumentNullException.ThrowIfNull(logger);
        _source = source;
        _stateScript = stateScript;
        _queue = queue;
        _installed = installed;
        _dispatcher = dispatcher;
        _logger = logger;
    }

    /// <inheritdoc />
    public void Attach(IWorkshopWebView webView)
    {
        ArgumentNullException.ThrowIfNull(webView);
        if (_webView is null)
        {
            _queue.Changed += OnStateChanged;
            _installed.Changed += OnStateChanged;
        }

        _webView = webView;
        _missingLogged = false;
    }

    /// <inheritdoc />
    public void Detach()
    {
        if (_webView is null)
        {
            return;
        }

        _queue.Changed -= OnStateChanged;
        _installed.Changed -= OnStateChanged;
        _webView = null;
    }

    /// <inheritdoc />
    public async Task RunAsync()
    {
        if (_webView is not { } webView)
        {
            return;
        }

        var script = await _source.ReadAsync();
        if (!ReferenceEquals(webView, _webView))
        {
            return;
        }

        if (script is null)
        {
            if (!_missingLogged)
            {
                _missingLogged = true;
                _logger.LogWarning("The Workshop page script (Assets/workshop.js) is missing or empty; the browser works without badges");
            }

            return;
        }

        if (await TryRunAsync(webView, script))
        {
            await PushStateAsync(webView);
        }
    }

    /// <inheritdoc />
    public void Dispose() => Detach();

    private void OnStateChanged(object? sender, EventArgs e)
    {
        if (Interlocked.Exchange(ref _pushPending, 1) == 1)
        {
            return;
        }

        _dispatcher.Post(() =>
        {
            Volatile.Write(ref _pushPending, 0);
            if (_webView is { } webView)
            {
                Observe(PushStateAsync(webView), "send the queue and the installed mods to the page");
            }
        });
    }

    // The state push after a change can't be awaited by the event; this awaits it and logs a failure.
    private async void Observe(Task task, string action)
    {
        try
        {
            await task;
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Couldn't {Action}", action);
        }
    }

    private async Task PushStateAsync(IWorkshopWebView webView)
    {
        var queued = _queue.Entries.Select(entry => entry.WorkshopId).OfType<ulong>().ToList();
        var state = new WorkshopPageState([.. _installed.Ids], queued);
        await TryRunAsync(webView, _stateScript.Build(state));
    }

    private async Task<bool> TryRunAsync(IWorkshopWebView webView, string script)
    {
        try
        {
            await webView.RunScriptAsync(script);
            return true;
        }
        catch (Exception exception) when (exception is InvalidOperationException or OperationCanceledException or COMException)
        {
            // The page may already be gone; the next completed navigation runs the script again. No caller can cancel
            // this run (RunAsync and the state push take no token), so a cancellation is the engine's own, for a page
            // that went away.
            _logger.LogDebug(exception, "The Workshop page script didn't run");
            return false;
        }
    }
}