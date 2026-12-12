using Avalonia.Controls;

using QMM.App.Dialogs.Abstractions;

namespace QMM.Tests.UI.Support.Services;

/// <summary>
/// An <see cref="IWindowOwnerProvider" /> that always names the same window as the owner of dialogs.
/// </summary>
public sealed class FixedOwner : IWindowOwnerProvider
{
    private readonly Window _owner;

    public FixedOwner(Window owner)
    {
        _owner = owner;
    }

    public Window? GetOwner() => _owner;
}