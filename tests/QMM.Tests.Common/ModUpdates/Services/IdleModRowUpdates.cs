using System.ComponentModel;

using QMM.App.ModUpdates.Abstractions;
using QMM.Core.Library.Models;

namespace QMM.Tests.Common.ModUpdates.Services;

/// <summary>
/// Mod update commands that do nothing and never run, for rows whose commands a test doesn't run.
/// </summary>
public sealed class IdleModRowUpdates : IModRowUpdates
{
    /// <inheritdoc />
    public event PropertyChangedEventHandler? PropertyChanged
    {
        add { }
        remove { }
    }

    /// <inheritdoc />
    public bool IsBusy => false;

    /// <inheritdoc />
    public Task UpdateAsync(InstalledMod mod) => Task.CompletedTask;

    /// <inheritdoc />
    public Task SyncAsync(InstalledMod mod) => Task.CompletedTask;

    /// <inheritdoc />
    public Task SyncAsync(IReadOnlyList<InstalledMod> mods) => Task.CompletedTask;

    /// <inheritdoc />
    public Task PinAsync(InstalledMod mod) => Task.CompletedTask;

    /// <inheritdoc />
    public Task UnpinAsync(InstalledMod mod) => Task.CompletedTask;
}