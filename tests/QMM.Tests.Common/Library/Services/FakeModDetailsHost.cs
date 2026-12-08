using CommunityToolkit.Mvvm.Input;

using QMM.App.Library.Abstractions;
using QMM.App.Library.ViewModels;

namespace QMM.Tests.Common.Library.Services;

/// <summary>
/// <see cref="IModDetailsHost" /> over a plain list of rows; records the scans the details panel asks for.
/// </summary>
public sealed class FakeModDetailsHost : IModDetailsHost
{
    /// <summary>
    /// The library's rows. Empty until a test adds some.
    /// </summary>
    public List<ModRowViewModel> Rows { get; } = [];

    /// <inheritdoc />
    public IReadOnlyList<ModRowViewModel> Mods => Rows;

    /// <inheritdoc />
    public IAsyncRelayCommand RemoveSelectedCommand { get; } = new AsyncRelayCommand(() => Task.CompletedTask);

    /// <summary>
    /// The rows <see cref="SelectedRows" /> answers. Empty until a test sets some.
    /// </summary>
    public List<ModRowViewModel> Selected { get; } = [];

    /// <inheritdoc />
    public IReadOnlyList<ModRowViewModel> SelectedRows() => Selected;

    /// <summary>
    /// How often <see cref="RescanAsync" /> was called.
    /// </summary>
    public int RescanCount { get; private set; }

    /// <inheritdoc />
    public Task RescanAsync()
    {
        RescanCount++;
        return Task.CompletedTask;
    }
}