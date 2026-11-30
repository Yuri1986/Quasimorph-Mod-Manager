using System.Collections.Specialized;

using QMM.App.Library.ViewModels;
using QMM.App.WorkshopBrowser.Abstractions;
using QMM.Core.Library.Models;

namespace QMM.App.WorkshopBrowser.Services;

/// <summary>
/// <see cref="IInstalledWorkshopItems" /> over the library view's rows, which every scan (and every download run)
/// refreshes. Register it as a singleton: it subscribes to the library for its lifetime.
/// </summary>
public sealed class LibraryInstalledWorkshopItems : IInstalledWorkshopItems, IDisposable
{
    private readonly LibraryViewModel _library;

    public LibraryInstalledWorkshopItems(LibraryViewModel library)
    {
        _library = library;
        _library.Mods.CollectionChanged += OnModsChanged;
    }

    /// <inheritdoc />
    public event EventHandler? Changed;

    /// <inheritdoc />
    public IReadOnlySet<ulong> Ids =>
        _library.Mods.Select(row => row.Mod.Source).OfType<WorkshopModSource>().Select(source => source.WorkshopId).ToHashSet();

    /// <inheritdoc />
    public void Dispose() => _library.Mods.CollectionChanged -= OnModsChanged;

    private void OnModsChanged(object? sender, NotifyCollectionChangedEventArgs e) => Changed?.Invoke(this, EventArgs.Empty);
}