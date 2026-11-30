using QMM.App.WorkshopBrowser.Abstractions;

namespace QMM.Tests.Common.WorkshopBrowser.Services;

/// <summary>
/// An <see cref="IInstalledWorkshopItems" /> whose IDs a test sets; <see cref="Set" /> raises <see cref="Changed" />
/// as a library scan would.
/// </summary>
public sealed class FakeInstalledWorkshopItems : IInstalledWorkshopItems
{
    private HashSet<ulong> _ids = [];

    /// <inheritdoc />
    public event EventHandler? Changed;

    /// <inheritdoc />
    public IReadOnlySet<ulong> Ids => _ids;

    /// <summary>
    /// Replaces the IDs without raising <see cref="Changed" />, as if they were there before.
    /// </summary>
    public FakeInstalledWorkshopItems With(params ulong[] ids)
    {
        _ids = [.. ids];
        return this;
    }

    /// <summary>
    /// Replaces the IDs and raises <see cref="Changed" />.
    /// </summary>
    public void Set(params ulong[] ids)
    {
        _ids = [.. ids];
        Changed?.Invoke(this, EventArgs.Empty);
    }
}