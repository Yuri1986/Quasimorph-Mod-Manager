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

    /// <summary>
    /// The answer to a lookup; the default says the author is unknown.
    /// </summary>
    public Func<InstalledMod, CancellationToken, Task<ModAuthor?>> Respond { get; set; } =
        (_, _) => Task.FromResult<ModAuthor?>(null);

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

    /// <inheritdoc />
    /// <remarks>Safe to call from several threads at once, as the Inactive list's author sort does.</remarks>
    public Task<ModAuthor?> ResolveAsync(InstalledMod mod, CancellationToken cancellationToken = default)
    {
        lock (_requests)
        {
            _requests.Add(mod);
        }

        return Respond(mod, cancellationToken);
    }
}