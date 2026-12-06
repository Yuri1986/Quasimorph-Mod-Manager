using System.IO.Abstractions;

using QMM.Core.SteamCmd.Abstractions;
using QMM.Core.SteamCmd.Models;

namespace QMM.Tests.Common.SteamCmd.Services;

/// <summary>
/// <see cref="ISteamCmdBootstrapper" /> that records each folder, reports <see cref="ProgressToReport" />, and either
/// "installs" (writes an empty <c>steamcmd.sh</c> into the folder on the given file system) or fails with
/// <see cref="Problem" />. With <see cref="Gate" /> set, it waits for the gate (or cancellation, unless
/// <see cref="IgnoresCancellation" />) before finishing.
/// </summary>
public sealed class FakeSteamCmdBootstrapper : ISteamCmdBootstrapper
{
    private readonly List<string> _folders = [];

    private readonly IFileSystem _fileSystem;

    public FakeSteamCmdBootstrapper(IFileSystem fileSystem)
    {
        _fileSystem = fileSystem;
    }

    /// <summary>
    /// The folders asked for, in order.
    /// </summary>
    public IReadOnlyList<string> Folders => _folders;

    /// <summary>
    /// The problem to fail with, or <see langword="null" /> to succeed.
    /// </summary>
    public SteamCmdProblem? Problem { get; set; }

    /// <summary>
    /// Progress reported before finishing.
    /// </summary>
    public IReadOnlyList<SteamCmdBootstrapProgress> ProgressToReport { get; set; } = [];

    /// <summary>
    /// When set, the bootstrap waits for it before finishing.
    /// </summary>
    public TaskCompletionSource? Gate { get; set; }

    /// <summary>
    /// When set, the bootstrap ignores its cancellation token, like a download that ends just as it is cancelled.
    /// </summary>
    public bool IgnoresCancellation { get; set; }

    /// <inheritdoc />
    public async Task<SteamCmdBootstrapResult> BootstrapAsync(
        string folder,
        IProgress<SteamCmdBootstrapProgress>? progress,
        CancellationToken cancellationToken)
    {
        _folders.Add(folder);
        if (IgnoresCancellation)
        {
            cancellationToken = CancellationToken.None;
        }

        foreach (var value in ProgressToReport)
        {
            progress?.Report(value);
        }

        if (Gate is not null)
        {
            await Gate.Task.WaitAsync(cancellationToken);
        }

        if (Problem is not null)
        {
            return new SteamCmdBootstrapResult(Problem);
        }

        _fileSystem.Directory.CreateDirectory(folder);
        await _fileSystem.File.WriteAllTextAsync(_fileSystem.Path.Combine(folder, "steamcmd.sh"), string.Empty, cancellationToken);
        return new SteamCmdBootstrapResult(null);
    }
}