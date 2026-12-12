using QMM.Core.Authors.Abstractions;
using QMM.Core.Authors.Models;
using QMM.Core.Library.Models;

namespace QMM.Tests.Common.Authors.Services;

/// <summary>
/// <see cref="IModAuthorResolver" /> that answers from <see cref="Respond" /> (by default: unknown) and records each
/// lookup.
/// </summary>
public sealed class ScriptedModAuthorResolver : IModAuthorResolver
{
    private readonly List<InstalledMod> _requests = [];
    private readonly List<IReadOnlyList<InstalledMod>> _batches = [];

    /// <summary>
    /// The answer to a lookup (<see cref="ModAuthorLookupStatus.Answered" />); the default says the author is unknown.
    /// </summary>
    public Func<InstalledMod, CancellationToken, Task<ModAuthor?>> Respond { get; set; } =
        (_, _) => Task.FromResult<ModAuthor?>(null);

    /// <summary>
    /// The whole lookup, for a test that needs a failed one; when set, <see cref="Respond" /> isn't used.
    /// </summary>
    public Func<InstalledMod, CancellationToken, Task<ModAuthorLookup>>? RespondWithLookup { get; set; }

    /// <summary>
    /// The mods looked up, in order.
    /// </summary>
    public IReadOnlyList<InstalledMod> Requests
    {
        get
        {
            lock (_requests)
            {
                return [.. _requests];
            }
        }
    }

    /// <summary>
    /// The mods of each <see cref="ResolveAllAsync" /> call, in order.
    /// </summary>
    public IReadOnlyList<IReadOnlyList<InstalledMod>> Batches
    {
        get
        {
            lock (_requests)
            {
                return [.. _batches];
            }
        }
    }

    /// <inheritdoc />
    /// <remarks>Each mod is answered by <see cref="ResolveAsync" />, one after the other.</remarks>
    public async Task<IReadOnlyList<ModAuthorLookup>> ResolveAllAsync(IReadOnlyList<InstalledMod> mods, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(mods);
        lock (_requests)
        {
            _batches.Add([.. mods]);
        }

        var lookups = new List<ModAuthorLookup>();
        foreach (var mod in mods)
        {
            lookups.Add(await ResolveAsync(mod, cancellationToken));
        }

        return lookups;
    }

    /// <inheritdoc />
    /// <remarks>Safe to call from several threads at once, as the Inactive list's author sort does.</remarks>
    public async Task<ModAuthorLookup> ResolveAsync(InstalledMod mod, CancellationToken cancellationToken = default)
    {
        lock (_requests)
        {
            _requests.Add(mod);
        }

        return RespondWithLookup is { } lookup
            ? await lookup(mod, cancellationToken)
            : new ModAuthorLookup(await Respond(mod, cancellationToken), ModAuthorLookupStatus.Answered);
    }
}