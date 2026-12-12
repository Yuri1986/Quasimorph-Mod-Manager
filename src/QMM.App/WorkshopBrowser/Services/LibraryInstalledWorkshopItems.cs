using System.Collections.Specialized;

using QMM.App.Library.Abstractions;
using QMM.App.WorkshopBrowser.Abstractions;
using QMM.Core.Library.Models;

namespace QMM.App.WorkshopBrowser.Services;

/// <summary>
/// <see cref="IInstalledWorkshopItems" /> over the library's installed mods, which every scan (and every download run)
/// refreshes. Register it as a singleton: it subscribes to the library for its lifetime.
/// </summary>
public sealed class LibraryInstalledWorkshopItems : IInstalledWorkshopItems, IDisposable
{
    private readonly ILibraryState _library;

    public LibraryInstalledWorkshopItems(ILibraryState library)
    {
        ArgumentNullException.ThrowIfNull(library);
        _library = library;
        _library.ModsChanged += OnModsChanged;
    }

    /// <inheritdoc />
    public event EventHandler? Changed;

    /// <inheritdoc />
    public IReadOnlySet<ulong> Ids =>
        _library.InstalledMods.Select(mod => mod.Source).OfType<WorkshopModSource>().Select(source => source.WorkshopId).ToHashSet();

    /// <inheritdoc />
    public void Dispose() => _library.ModsChanged -= OnModsChanged;

    private void OnModsChanged(object? sender, NotifyCollectionChangedEventArgs e) => Changed?.Invoke(this, EventArgs.Empty);
}