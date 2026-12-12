using QMM.App.Library.Abstractions;
using QMM.App.Library.ViewModels;

namespace QMM.Tests.Common.Library.Services;

/// <summary>
/// Row actions that do nothing, for rows whose commands a test doesn't run.
/// </summary>
public sealed class IdleModRowActions : IModRowActions
{
    /// <inheritdoc />
    public Task ToggleActiveAsync(ModRowViewModel row) => Task.CompletedTask;

    /// <inheritdoc />
    public Task UpdateAsync(ModRowViewModel row) => Task.CompletedTask;

    /// <inheritdoc />
    public Task SyncAsync(ModRowViewModel row) => Task.CompletedTask;

    /// <inheritdoc />
    public Task PinAsync(ModRowViewModel row) => Task.CompletedTask;

    /// <inheritdoc />
    public Task UnpinAsync(ModRowViewModel row) => Task.CompletedTask;

    /// <inheritdoc />
    public void MoveUp(ModRowViewModel row)
    {
    }

    /// <inheritdoc />
    public void MoveDown(ModRowViewModel row)
    {
    }

    /// <inheritdoc />
    public Task BackUpAsync(ModRowViewModel row) => Task.CompletedTask;

    /// <inheritdoc />
    public Task RemoveAsync(ModRowViewModel row) => Task.CompletedTask;
}