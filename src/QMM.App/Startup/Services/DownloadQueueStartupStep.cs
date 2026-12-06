using QMM.App.Queue.ViewModels;
using QMM.App.Startup.Abstractions;

namespace QMM.App.Startup.Services;

/// <summary>
/// The startup step that reads the saved download queue (<see cref="DownloadQueueViewModel.LoadAsync" />).
/// </summary>
public sealed class DownloadQueueStartupStep : IStartupStep
{
    private readonly DownloadQueueViewModel _queue;

    public DownloadQueueStartupStep(DownloadQueueViewModel queue)
    {
        ArgumentNullException.ThrowIfNull(queue);
        _queue = queue;
    }

    /// <inheritdoc />
    public string Name => "download queue";

    /// <inheritdoc />
    public bool RunsAfterFirstRunWizard => false;

    /// <inheritdoc />
    public Task RunAsync(CancellationToken cancellationToken = default) => _queue.LoadAsync(cancellationToken);
}