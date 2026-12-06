using QMM.Core.SelfRemoval.Abstractions;
using QMM.Core.SelfRemoval.Models;

namespace QMM.Tests.Common.SelfRemoval.Services;

/// <summary>
/// An <see cref="IQmmRemoval" /> with options set by the test, which records the requests and fails on request.
/// </summary>
public sealed class FakeQmmRemoval : IQmmRemoval
{
    /// <summary>
    /// What <see cref="GetOptions" /> returns.
    /// </summary>
    public QmmRemovalOptions Options { get; set; } =
        new(QmmRemovalKind.InApp, "/home/user/Apps/QMM.AppImage", "/home/user/.local/share/quasimorph-mod-manager", "/home/user/Apps/QMM.AppImage");

    /// <summary>
    /// The requests received, in order.
    /// </summary>
    public List<QmmRemovalRequest> Requests { get; } = [];

    /// <summary>
    /// When set, <see cref="RemoveAsync" /> throws it.
    /// </summary>
    public Exception? Failure { get; set; }

    /// <inheritdoc />
    public QmmRemovalOptions GetOptions() => Options;

    /// <inheritdoc />
    public Task RemoveAsync(QmmRemovalRequest request, CancellationToken cancellationToken = default)
    {
        Requests.Add(request);
        return Failure is null ? Task.CompletedTask : Task.FromException(Failure);
    }
}