using Microsoft.Extensions.Logging;

using QMM.App.Library.Abstractions;
using QMM.App.ModLists.Abstractions;
using QMM.App.Threading.Abstractions;
using QMM.Core.ModLists.Models;

namespace QMM.App.ModLists.Services;

/// <summary>
/// <see cref="ICurrentListTracker" /> over the staged load order and the mod-list session. Use it on the UI thread.
/// </summary>
public sealed class CurrentListTracker : ICurrentListTracker, IDisposable
{
    private readonly IStagedLoadOrder _stagedOrder;
    private readonly IModListSession _session;
    private readonly IStagedOrderEditor _editor;
    private readonly IUiDispatcher _dispatcher;
    private readonly ILogger<CurrentListTracker> _logger;

    // Every UniqueModName installed at some scan since the current list was loaded (or since QMM started): a list entry
    // that wasn't installed since then is a missing mod, not a removed one, and doesn't make the list out of date.
    private readonly HashSet<string> _seenInstalled = new(StringComparer.Ordinal);

    // The installed mods when this tracker last looked, or null before the first scan it saw.
    private HashSet<string>? _lastInstalled;
    private bool _started;
    private bool _disposed;

    public CurrentListTracker(
        IStagedLoadOrder stagedOrder,
        IModListSession session,
        IStagedOrderEditor editor,
        IUiDispatcher dispatcher,
        ILogger<CurrentListTracker> logger)
    {
        ArgumentNullException.ThrowIfNull(stagedOrder);
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(editor);
        ArgumentNullException.ThrowIfNull(dispatcher);
        ArgumentNullException.ThrowIfNull(logger);
        _stagedOrder = stagedOrder;
        _session = session;
        _editor = editor;
        _dispatcher = dispatcher;
        _logger = logger;
    }

    /// <inheritdoc />
    public IReadOnlyList<string> MissingNames
    {
        get
        {
            var installed = new HashSet<string>(_stagedOrder.Installed, StringComparer.Ordinal);
            return [.. CurrentNames().Where(name => !installed.Contains(name) && !_seenInstalled.Contains(name))];
        }
    }

    /// <inheritdoc />
    public void ListLoaded()
    {
        _seenInstalled.Clear();
        _seenInstalled.UnionWith(_stagedOrder.Installed);
        if (_started && !_disposed)
        {
            Update();
        }
    }

    /// <inheritdoc />
    public void Start()
    {
        if (_started || _disposed)
        {
            return;
        }

        _started = true;
        _stagedOrder.Changed += OnChanged;
        _session.Changed += OnChanged;
        Update();
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        if (_started)
        {
            _stagedOrder.Changed -= OnChanged;
            _session.Changed -= OnChanged;
        }
    }

    private void OnChanged(object? sender, EventArgs e) => Update();

    private void Update()
    {
        var installed = new HashSet<string>(_stagedOrder.Installed, StringComparer.Ordinal);
        var added = TakeAddedSinceLastScan(installed);
        _seenInstalled.UnionWith(installed);

        var list = CurrentList();
        var names = CurrentNames();
        _stagedOrder.SetListChanges(names.Count(name => _seenInstalled.Contains(name) && !installed.Contains(name)));

        // Mods of the current list installed since the last scan (a loaded list's missing mods, queued for download)
        // join the Active list in the list's order. Posted: this runs while the staged load order raises Changed.
        var joining = names
            .Where(name => added.Contains(name) && !_stagedOrder.ActiveNames.Contains(name, StringComparer.Ordinal))
            .ToList();
        if (joining.Count > 0)
        {
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation(
                    "Activating {Count} newly installed mods of the current mod list {ModList}",
                    joining.Count,
                    list!.Name);
            }

            _dispatcher.Post(() => _editor.Activate(joining));
        }
    }

    private ModList? CurrentList() => _session.Current is { } current ? _session.Find(current) : null;

    private List<string> CurrentNames() => CurrentList()?.Mods.Select(mod => mod.UniqueModName).ToList() ?? [];

    // The mods installed now that weren't at the last update; none at the first scan this tracker sees. Before any
    // scan nothing is known (no load order, no mods), so that state is no baseline.
    private HashSet<string> TakeAddedSinceLastScan(HashSet<string> installed)
    {
        if (_stagedOrder.Staged is null && installed.Count == 0)
        {
            return [];
        }

        var previous = _lastInstalled;
        _lastInstalled = installed;
        return previous is null
            ? []
            : new HashSet<string>(installed.Where(name => !previous.Contains(name)), StringComparer.Ordinal);
    }
}