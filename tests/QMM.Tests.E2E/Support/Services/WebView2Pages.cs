using System.Diagnostics;

using Microsoft.Playwright;

using QMM.Core.Host.Abstractions;

namespace QMM.Tests.E2E.Support.Services;

/// <summary>
/// Playwright connected to QMM's WebView2 over the Chrome DevTools Protocol (plan 130, issues 22 and 23). The nightly
/// E2E job starts Appium with <c>WEBVIEW2_ADDITIONAL_BROWSER_ARGUMENTS=--remote-debugging-port=&lt;port&gt;</c>, so every
/// WebView2 QMM creates listens on that port (<c>QMM_E2E_WEBVIEW2_PORT</c>, default 9222). Playwright then sees the
/// real page inside QMM's window, with QMM's page script, profile and messages, which the Playwright tests on page
/// snapshots can't. Disposing disconnects without closing QMM's web view.
/// </summary>
public sealed class WebView2Pages : IAsyncDisposable
{
    private static readonly TimeSpan ConnectTimeout = TimeSpan.FromMinutes(1);

    private readonly string _endpoint;
    private readonly Func<string>? _describeScreen;
    private IPlaywright? _playwright;
    private IBrowser? _browser;

    /// <param name="environment">Reads <c>QMM_E2E_WEBVIEW2_PORT</c>.</param>
    /// <param name="describeScreen">Called when no page appears, to add what QMM shows (for example
    /// <see cref="QmmSession.DescribeScreen" />).</param>
    public WebView2Pages(ISystemEnvironment environment, Func<string>? describeScreen = null)
    {
        _describeScreen = describeScreen;
        ArgumentNullException.ThrowIfNull(environment);
        var port = environment.GetEnvironmentVariable("QMM_E2E_WEBVIEW2_PORT") is { Length: > 0 } configured ? configured : "9222";
        _endpoint = $"http://127.0.0.1:{port}";
    }

    /// <summary>
    /// Connects (retrying while the web view starts) and waits for a page whose address contains
    /// <paramref name="addressPart" />.
    /// </summary>
    /// <exception cref="TimeoutException">When no such page appears in time.</exception>
    public async Task<IPage> WaitForPageAsync(string addressPart)
    {
        _playwright ??= await Playwright.CreateAsync();
        var stopwatch = Stopwatch.StartNew();
        Exception? last = null;
        while (stopwatch.Elapsed < ConnectTimeout)
        {
            try
            {
                _browser ??= await _playwright.Chromium.ConnectOverCDPAsync(_endpoint);
                var page = _browser.Contexts.SelectMany(context => context.Pages)
                    .FirstOrDefault(candidate => candidate.Url.Contains(addressPart, StringComparison.OrdinalIgnoreCase));
                if (page is not null)
                {
                    return page;
                }
            }
            catch (PlaywrightException exception)
            {
                last = exception;
                _browser = null;
            }

            await Task.Delay(TimeSpan.FromSeconds(1));
        }

        throw new TimeoutException(
            $"No WebView2 page with '{addressPart}' at {_endpoint} within {ConnectTimeout.TotalSeconds:0} s. Is "
                + "WEBVIEW2_ADDITIONAL_BROWSER_ARGUMENTS set for the Appium server?" + (last is null ? string.Empty : $" Last error: {last.Message}")
                + $" Edge and WebView processes running: {EdgeProcesses()}."
                + (_describeScreen is null ? string.Empty : $" {_describeScreen()}"));
    }

    private static string EdgeProcesses()
    {
        var names = Process.GetProcesses()
            .Select(process => process.ProcessName)
            .Where(name => name.Contains("edge", StringComparison.OrdinalIgnoreCase) || name.Contains("webview", StringComparison.OrdinalIgnoreCase))
            .GroupBy(name => name, StringComparer.OrdinalIgnoreCase)
            .Select(group => $"{group.Key} x{group.Count()}");
        var list = string.Join(", ", names) is { Length: > 0 } joined ? joined : "none";
        return $"{list}. WebView2 browser command lines and port users: {Diagnose()}";
    }

    // Whether QMM's WebView2 got the DevTools switch, and what holds the port: WMI and netstat, through PowerShell.
    private static string Diagnose()
    {
        const string script =
            "Get-CimInstance Win32_Process -Filter \"name='msedgewebview2.exe'\" | Where-Object { $_.CommandLine -notmatch '--type=' } "
            + "| ForEach-Object { $_.CommandLine }; netstat -ano | Select-String ':9222'";
        try
        {
            using var process = Process.Start(new ProcessStartInfo("powershell.exe", ["-NoProfile", "-Command", script])
            {
                RedirectStandardOutput = true,
                UseShellExecute = false,
            })!;
            var output = process.StandardOutput.ReadToEnd();
            process.WaitForExit(30_000);
            return output.Trim();
        }
        catch (System.ComponentModel.Win32Exception exception)
        {
            return $"(PowerShell failed: {exception.Message})";
        }
    }

    /// <summary>
    /// Drops the connection, for example after QMM closed its browser window, so the next wait connects again.
    /// </summary>
    public async Task DisconnectAsync()
    {
        if (_browser is not null)
        {
            await _browser.DisposeAsync();
            _browser = null;
        }
    }

    public async ValueTask DisposeAsync()
    {
        await DisconnectAsync();
        _playwright?.Dispose();
    }
}