using QMM.Core.Settings.Models;

using Velopack.Sources;

namespace QMM.App.SelfUpdate.Abstractions;

/// <summary>
/// Chooses the feed Velopack updates from: the GitHub releases of <c>ProductInfo.UpdateRepository</c>, or the test-only
/// feed given with <c>--update-feed</c> (spec "Command line").
/// </summary>
public interface IVelopackUpdateSourceFactory
{
    /// <summary>
    /// Creates the update source for one request.
    /// </summary>
    /// <param name="channel">The update channel: GitHub releases the channel doesn't offer are left out of the feed; a
    /// test feed offers whatever it holds.</param>
    IUpdateSource Create(QmmUpdateChannel channel);
}