using System.Collections.ObjectModel;

using QMM.App.Shell.Abstractions;
using QMM.App.Threading.Abstractions;

namespace QMM.App.Shell.Services;

/// <summary>
/// <see cref="IStatusNotes" /> that applies every change on the UI thread. Register it as a singleton (shared state).
/// </summary>
public sealed class StatusNotes : IStatusNotes
{
    private readonly ObservableCollection<string> _notes = [];
    private readonly IUiDispatcher _dispatcher;

    public StatusNotes(IUiDispatcher dispatcher)
    {
        ArgumentNullException.ThrowIfNull(dispatcher);
        _dispatcher = dispatcher;
        Notes = new ReadOnlyObservableCollection<string>(_notes);
    }

    /// <inheritdoc />
    public ReadOnlyObservableCollection<string> Notes { get; }

    /// <inheritdoc />
    public void Add(string note)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(note);
        _dispatcher.Post(() =>
        {
            if (!_notes.Contains(note))
            {
                _notes.Add(note);
            }
        });
    }

    /// <inheritdoc />
    public void Remove(string note) => _dispatcher.Post(() => _notes.Remove(note));
}