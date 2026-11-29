using QMM.App.Dialogs.Abstractions;

namespace QMM.Tests.Common.Dialogs.Services;

/// <summary>
/// An <see cref="IWindowService" /> that records the view models whose windows were shown.
/// </summary>
public sealed class RecordingWindowService : IWindowService
{
    private readonly List<object> _shown = [];

    /// <summary>
    /// The view models shown, in order.
    /// </summary>
    public IReadOnlyList<object> Shown => _shown;

    /// <inheritdoc />
    public void Show(object viewModel) => _shown.Add(viewModel);
}