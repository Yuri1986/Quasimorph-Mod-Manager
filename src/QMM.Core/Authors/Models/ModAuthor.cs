namespace QMM.Core.Authors.Models;

/// <summary>
/// Who made a mod, as far as QMM can tell, for the details panel.
/// </summary>
/// <param name="Name">The author's name: the Steam persona name, the GitHub owner or the manifest's <c>Author</c>;
/// <see langword="null" /> when only <paramref name="ProfilePage" /> is known (a Steam profile whose name couldn't be
/// read).</param>
/// <param name="ProfilePage">The author's page (Steam profile, GitHub owner, or the manifest's <c>AuthorUrl</c>);
/// <see langword="null" /> when there is none.</param>
public sealed record ModAuthor(string? Name, Uri? ProfilePage);