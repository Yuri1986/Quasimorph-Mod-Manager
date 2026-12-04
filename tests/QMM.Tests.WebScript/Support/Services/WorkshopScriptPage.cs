using Microsoft.Playwright;

using QMM.Core.WorkshopBrowser.Models;
using QMM.Core.WorkshopBrowser.Services;

namespace QMM.Tests.WebScript.Support.Services;

/// <summary>
/// A browser page that runs <c>Assets/workshop.js</c> the way QMM does: on a Steam address, with an
/// <c>invokeCSharpAction</c> bridge that records the posted messages, and with the state script QMM builds. With a
/// fixture, every request to <c>steamcommunity.com</c> is answered from the fixture file and nothing else loads; without
/// one, the real page loads (the weekly live check).
/// </summary>
/// <param name="browserName">The Playwright browser: <c>chromium</c> or <c>webkit</c>.</param>
public sealed class WorkshopScriptPage(string browserName) : IAsyncDisposable
{
    private const string BridgeScript = """
        window.__qmmMessages = [];
        window.invokeCSharpAction = function (body) { window.__qmmMessages.push(body); };
        """;

    private readonly WorkshopPageMessageParser _parser = new();
    private readonly WorkshopPageStateScript _stateScript = new();
    private IPlaywright? _playwright;
    private IBrowser? _browser;
    private readonly List<string> _pageErrors = [];

    /// <summary>
    /// The page; available after <see cref="LoadAsync" />.
    /// </summary>
    public IPage Page { get; private set; } = null!;

    /// <summary>
    /// The uncaught errors the page threw since it was opened, for example React's hydration errors.
    /// </summary>
    public IReadOnlyList<string> PageErrors => _pageErrors;

    /// <summary>
    /// The script as QMM ships it.
    /// </summary>
    public string Script { get; } = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Assets", "workshop.js"));

    /// <summary>
    /// Opens <paramref name="url" /> (answered from <paramref name="fixture" /> in <c>Fixtures/</c> when given), then
    /// runs the script once, as QMM does after a completed navigation.
    /// </summary>
    /// <remarks><c>QMM_SKIP_WEBKIT=1</c> skips the WebKit runs on a machine where Playwright's WebKit can't be
    /// installed; CI runs both browsers.</remarks>
    public async Task LoadAsync(string url, string? fixture)
    {
        Skip.When(
            browserName == "webkit" && Environment.GetEnvironmentVariable("QMM_SKIP_WEBKIT") == "1",
            "QMM_SKIP_WEBKIT=1: WebKit isn't installed on this machine.");
        await OpenAsync();
        if (fixture is not null)
        {
            var html = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "Fixtures", fixture));
            await Page.RouteAsync("**/*", route => route.Request.Url == url
                ? route.FulfillAsync(new RouteFulfillOptions { Body = html, ContentType = "text/html; charset=utf-8" })
                : route.AbortAsync());
        }

        await Page.GotoAsync(url, new PageGotoOptions { WaitUntil = WaitUntilState.DOMContentLoaded });
        await RunScriptAsync();
    }

    /// <summary>
    /// Opens the real page at <paramref name="url" />, waits for it to settle, and returns what
    /// <paramref name="function" /> (a JavaScript function returning a string) reports, without running the script.
    /// </summary>
    public async Task<string> DumpAsync(string url, string function)
    {
        await OpenAsync();
        await Page.GotoAsync(url, new PageGotoOptions { WaitUntil = WaitUntilState.Load });
        await Page.WaitForTimeoutAsync(3000);
        return await Page.EvaluateAsync<string>(function);
    }

    /// <summary>
    /// Runs the script again, as QMM does after each completed navigation and History API change.
    /// </summary>
    public Task RunScriptAsync() => Page.EvaluateAsync(Script);

    /// <summary>
    /// Hands the script the installed and queued IDs with the state script QMM builds.
    /// </summary>
    public Task SetStateAsync(ulong[] installed, ulong[] queued) =>
        Page.EvaluateAsync(_stateScript.Build(new WorkshopPageState(installed, queued)));

    /// <summary>
    /// The messages the script posted, read with the parser QMM uses.
    /// </summary>
    public async Task<IReadOnlyList<WorkshopPageMessage>> MessagesAsync()
    {
        var bodies = await Page.EvaluateAsync<string[]>("window.__qmmMessages");
        return [.. bodies.Select(_parser.Parse).OfType<WorkshopPageMessage>()];
    }

    /// <summary>
    /// Waits up to <paramref name="timeout" /> for a message of <paramref name="type" />.
    /// </summary>
    /// <returns>The first such message, or <see langword="null" />.</returns>
    public async Task<WorkshopPageMessage?> WaitForMessageAsync(string type, TimeSpan timeout)
    {
        var deadline = DateTime.UtcNow + timeout;
        do
        {
            if ((await MessagesAsync()).FirstOrDefault(message => message.Type == type) is { } found)
            {
                return found;
            }

            await Task.Delay(100);
        }
        while (DateTime.UtcNow < deadline);

        return null;
    }

    private async Task OpenAsync()
    {
        _playwright = await Playwright.CreateAsync();
        var type = browserName == "webkit" ? _playwright.Webkit : _playwright.Chromium;
        _browser = await type.LaunchAsync(new EnvironmentBrowserLaunchOptionsProvider(browserName).Create());
        Page = await _browser.NewPageAsync();
        _pageErrors.Clear();
        Page.PageError += (_, error) => _pageErrors.Add(error);
        await Page.AddInitScriptAsync(BridgeScript);
    }

    /// <inheritdoc />
    /// <remarks>The page can be loaded again afterwards.</remarks>
    public async ValueTask DisposeAsync()
    {
        if (_browser is not null)
        {
            await _browser.DisposeAsync();
            _browser = null;
        }

        _playwright?.Dispose();
        _playwright = null;
    }
}