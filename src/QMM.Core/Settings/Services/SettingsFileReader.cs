using QMM.Core.AppData.Abstractions;
using QMM.Core.Settings.Abstractions;
using QMM.Core.Settings.Models;
using QMM.Core.Storage.Abstractions;
using QMM.Core.Storage.Exceptions;

namespace QMM.Core.Settings.Services;

/// <summary>
/// <see cref="ISettingsFileReader" /> through <see cref="IJsonFileStore{T}" />, so migrations and corrupt-file
/// handling are the store's. Singleton: it keeps the last result.
/// </summary>
public sealed class SettingsFileReader : ISettingsFileReader
{
    private readonly IJsonFileStore<SettingsFile> _store;
    private readonly IAppDataPaths _paths;
    private volatile SettingsFileReadResult? _lastResult;
    private SettingsFile? _saved;

    public SettingsFileReader(IJsonFileStore<SettingsFile> store, IAppDataPaths paths)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(paths);
        _store = store;
        _paths = paths;
    }

    /// <inheritdoc />
    public SettingsFileReadResult? LastResult => _lastResult;

    /// <inheritdoc />
    public SettingsFileReadResult Read()
    {
        var result = Interlocked.Exchange(ref _saved, null) is { } saved
            ? new SettingsFileReadResult(saved, SettingsFileStatus.Loaded, null)
            : ReadFile();
        _lastResult = result;
        return result;
    }

    /// <inheritdoc />
    public void UseSaved(SettingsFile saved)
    {
        ArgumentNullException.ThrowIfNull(saved);
        Volatile.Write(ref _saved, saved);
    }

    /// <inheritdoc />
    public void ForgetSaved() => Volatile.Write(ref _saved, null);

    private SettingsFileReadResult ReadFile()
    {
        try
        {
            // Configuration providers load synchronously; this blocking read happens when the configuration is built
            // at startup (a reload after a save uses the saved content instead). Running the load on the thread pool
            // keeps its awaits off a UI synchronization context, so blocking here can't deadlock.
            var path = _paths.SettingsFile;
            var content = Task.Run(() => _store.LoadAsync(path)).GetAwaiter().GetResult();
            return content is null
                ? new SettingsFileReadResult(new SettingsFile(), SettingsFileStatus.Missing, null)
                : new SettingsFileReadResult(content, SettingsFileStatus.Loaded, null);
        }
        catch (JsonFileCorruptException exception)
        {
            return new SettingsFileReadResult(new SettingsFile(), SettingsFileStatus.Corrupt, exception.Message);
        }
        catch (JsonFileVersionTooNewException exception)
        {
            return new SettingsFileReadResult(new SettingsFile(), SettingsFileStatus.TooNew, exception.Message);
        }
        catch (IOException exception)
        {
            return new SettingsFileReadResult(new SettingsFile(), SettingsFileStatus.Unreadable, exception.Message);
        }
        catch (UnauthorizedAccessException exception)
        {
            return new SettingsFileReadResult(new SettingsFile(), SettingsFileStatus.Unreadable, exception.Message);
        }
    }
}