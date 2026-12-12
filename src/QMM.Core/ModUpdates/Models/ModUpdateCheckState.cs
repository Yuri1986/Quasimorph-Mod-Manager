using System.Diagnostics.CodeAnalysis;

namespace QMM.Core.ModUpdates.Models;

/// <summary>
/// What one update check has found so far, by folder name: each source kind's checker records its answers here, and
/// the check turns them into its <see cref="ModUpdateCheckResult" />.
/// </summary>
public sealed class ModUpdateCheckState
{
    private readonly Dictionary<string, RemoteModVersion> _versions;
    private readonly Dictionary<string, string> _titles;
    private readonly HashSet<string> _answered;
    private readonly List<string> _errors = [];

    /// <summary>
    /// Creates an empty state.
    /// </summary>
    /// <param name="folders">Compares folder names, like every other folder path on this OS.</param>
    public ModUpdateCheckState(StringComparer folders)
    {
        ArgumentNullException.ThrowIfNull(folders);
        _versions = new Dictionary<string, RemoteModVersion>(folders);
        _titles = new Dictionary<string, string>(folders);
        _answered = new HashSet<string>(folders);
    }

    /// <summary>
    /// The newest version recorded for <paramref name="folder" />.
    /// </summary>
    public bool TryGetVersion(string folder, [MaybeNullWhen(false)] out RemoteModVersion version) =>
        _versions.TryGetValue(folder, out version);

    /// <summary>
    /// The title the source gave for <paramref name="folder" />, if any.
    /// </summary>
    public string? TitleOf(string folder) => _titles.GetValueOrDefault(folder);

    /// <summary>
    /// The result: <paramref name="updates" /> with everything recorded.
    /// </summary>
    public ModUpdateCheckResult ToResult(IReadOnlyList<ModUpdateCandidate> updates) =>
        new(updates, _versions, _errors, _answered);

    /// <summary>
    /// The folder's source answered, with nothing to show for it (an unknown baseline that isn't banned).
    /// </summary>
    public void Answer(string folder) => _answered.Add(folder);

    /// <summary>
    /// The folder's source answered with its newest version, and the title the source gave, if any.
    /// </summary>
    public void Answer(string folder, RemoteModVersion version, string? title = null)
    {
        _answered.Add(folder);
        _versions[folder] = version;
        if (title is not null)
        {
            _titles[folder] = title;
        }
    }

    /// <summary>
    /// A source couldn't be asked; <paramref name="message" /> says why, in one sentence.
    /// </summary>
    public void Fail(string message) => _errors.Add(message);
}