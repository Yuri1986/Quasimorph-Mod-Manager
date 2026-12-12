using System.Diagnostics.CodeAnalysis;

namespace QMM.Core.GitHub.Models;

/// <summary>
/// Which release file a GitHub mod installs, as remembered for its updates: a glob over the release's asset names
/// (<see cref="Pattern" />), or the repository's source archive (<see cref="Zipball" />). The <c>assetPattern</c> text
/// of <c>state.json</c> and the queue is <see cref="ToString" />, and <see cref="Parse" /> reads it back.
/// </summary>
public sealed record GitHubAssetChoice
{
    /// <summary>
    /// The <c>assetPattern</c> text that means "the repository's source archive" (no file name contains <c>:</c>).
    /// </summary>
    public const string ZipballText = ":zipball";

    private GitHubAssetChoice(string? glob)
    {
        Glob = glob;
    }

    /// <summary>
    /// The repository's source archive.
    /// </summary>
    public static GitHubAssetChoice Zipball { get; } = new(glob: null);

    /// <summary>
    /// The glob over asset names (<c>*</c> stands for one or more characters); <see langword="null" /> for the source
    /// archive.
    /// </summary>
    public string? Glob { get; }

    /// <summary>
    /// Whether it is the repository's source archive.
    /// </summary>
    [MemberNotNullWhen(false, nameof(Glob))]
    public bool IsZipball => Glob is null;

    /// <summary>
    /// The asset whose name <paramref name="glob" /> matches.
    /// </summary>
    /// <exception cref="ArgumentException"><paramref name="glob" /> is empty, or is <see cref="ZipballText" />.</exception>
    public static GitHubAssetChoice Pattern(string glob)
    {
        ArgumentException.ThrowIfNullOrEmpty(glob);
        return glob == ZipballText
            ? throw new ArgumentException($"\"{ZipballText}\" names the source archive, not a pattern.", nameof(glob))
            : new GitHubAssetChoice(glob);
    }

    /// <summary>
    /// Reads a remembered <c>assetPattern</c>: <see cref="Zipball" /> for <see cref="ZipballText" />, otherwise a
    /// <see cref="Pattern" />; <see langword="null" /> when nothing is remembered (no text, or an empty one).
    /// </summary>
    public static GitHubAssetChoice? Parse(string? text) =>
        string.IsNullOrEmpty(text) ? null : text == ZipballText ? Zipball : new GitHubAssetChoice(text);

    /// <summary>
    /// The <c>assetPattern</c> text: the glob, or <see cref="ZipballText" />.
    /// </summary>
    public override string ToString() => Glob ?? ZipballText;
}