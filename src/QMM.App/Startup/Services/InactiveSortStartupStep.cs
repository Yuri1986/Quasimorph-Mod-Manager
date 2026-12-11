using QMM.App.Library.Abstractions;
using QMM.App.Startup.Abstractions;

namespace QMM.App.Startup.Services;

/// <summary>
/// The startup step that reads how the Inactive list was last sorted and puts its sort menu above it
/// (<see cref="IInactiveListSort.StartAsync" />), before the library scan fills it.
/// </summary>
public sealed class InactiveSortStartupStep : IStartupStep
{
    private readonly IInactiveListSort _sort;

    public InactiveSortStartupStep(IInactiveListSort sort)
    {
        ArgumentNullException.ThrowIfNull(sort);
        _sort = sort;
    }

    /// <inheritdoc />
    public string Name => "Inactive list order";

    /// <inheritdoc />
    public bool RunsAfterFirstRunWizard => false;

    /// <inheritdoc />
    public Task RunAsync(CancellationToken cancellationToken = default) => _sort.StartAsync(cancellationToken);
}