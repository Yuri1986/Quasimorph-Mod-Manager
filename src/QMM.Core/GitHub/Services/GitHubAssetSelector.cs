using System.Text;
using System.Text.RegularExpressions;

using QMM.Core.Archives.Abstractions;
using QMM.Core.Archives.Models;
using QMM.Core.GitHub.Abstractions;
using QMM.Core.GitHub.Models;

namespace QMM.Core.GitHub.Services;

/// <summary>
/// <see cref="IGitHubAssetSelector" />. A version number is a run of digits, optionally after a <c>v</c> and with
/// further <c>.</c>-separated digit runs (<c>1.4.2</c>, <c>v2</c>), that stands between non-alphanumeric characters
/// or the ends of the name, so <c>QM2Mod</c> keeps its digit and the <c>.zip</c> extension is never part of it.
/// </summary>
public sealed partial class GitHubAssetSelector : IGitHubAssetSelector
{
    /// <summary>
    /// The <c>assetPattern</c> that means "the repository's source archive" (no file name contains <c>:</c>).
    /// </summary>
    public const string ZipballPattern = ":zipball";

    private readonly IArchiveExtractor _extractor;

    public GitHubAssetSelector(IArchiveExtractor extractor)
    {
        ArgumentNullException.ThrowIfNull(extractor);
        _extractor = extractor;
    }

    /// <inheritdoc />
    public GitHubAssetSelection Select(GitHubRelease release, string? assetPattern)
    {
        ArgumentNullException.ThrowIfNull(release);
        var archives = release.Assets.Where(asset => IsArchive(asset.Name)).ToList();
        if (assetPattern == ZipballPattern && archives.Count == 0)
        {
            return new GitHubZipballSelected();
        }

        if (!string.IsNullOrEmpty(assetPattern) && assetPattern != ZipballPattern)
        {
            var matches = archives.Where(asset => Matches(assetPattern, asset.Name)).ToList();
            if (matches.Count == 1)
            {
                return new GitHubAssetSelected(matches[0]);
            }
        }

        return archives.Count switch
        {
            0 => new GitHubNoArchiveFound(),
            1 => new GitHubAssetSelected(archives[0]),
            _ => new GitHubAssetChoiceNeeded(archives),
        };
    }

    /// <inheritdoc />
    public GitHubDownloadTarget ForAsset(GitHubReleaseAsset asset)
    {
        ArgumentNullException.ThrowIfNull(asset);
        return new GitHubDownloadTarget(SafeFileName(asset.Name), asset.BrowserDownloadUrl, DerivePattern(asset.Name), false);
    }

    /// <inheritdoc />
    public GitHubDownloadTarget ForZipball(string repository, GitHubRelease release)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(repository);
        ArgumentNullException.ThrowIfNull(release);
        var url = release.ZipballUrl ?? throw new InvalidOperationException($"Release {release.TagName} has no source archive.");
        return new GitHubDownloadTarget(SafeFileName($"{repository}-{release.TagName}.zip"), url, ZipballPattern, true);
    }

    // Whether the file is an archive QMM can install.
    private bool IsArchive(string fileName)
    {
        ArgumentNullException.ThrowIfNull(fileName);
        // A bare extension (".zip") names no file.
        return _extractor.IsSupported(fileName)
            && !ArchiveFormats.Extensions.Contains(fileName, StringComparer.OrdinalIgnoreCase);
    }

    // The asset name with its version numbers turned into a wildcard.
    private static string DerivePattern(string assetName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(assetName);
        var extension = ArchiveFormats.Extensions.FirstOrDefault(candidate =>
            assetName.EndsWith(candidate, StringComparison.OrdinalIgnoreCase)) ?? string.Empty;
        var stem = assetName[..^extension.Length];
        var pattern = Wildcards().Replace(Version().Replace(stem, "*"), "*");
        return pattern + assetName[^extension.Length..];
    }

    // Whether the asset name matches the pattern.
    private static bool Matches(string pattern, string assetName)
    {
        ArgumentNullException.ThrowIfNull(pattern);
        ArgumentNullException.ThrowIfNull(assetName);
        var regex = new StringBuilder("^");
        var parts = pattern.Split('*');
        for (var i = 0; i < parts.Length; i++)
        {
            if (i > 0)
            {
                regex.Append(".+?");
            }

            regex.Append(Regex.Escape(parts[i]));
        }

        regex.Append('$');
        return Regex.IsMatch(
            assetName,
            regex.ToString(),
            RegexOptions.CultureInvariant | RegexOptions.IgnoreCase,
            TimeSpan.FromSeconds(1));
    }

    // A release file name is GitHub's, so it is reduced to a plain file name before it is used as a path.
    private static string SafeFileName(string name)
    {
        var builder = new StringBuilder(name.Length);
        foreach (var character in name)
        {
            builder.Append(char.IsAsciiLetterOrDigit(character) || character is '.' or '-' or '_' or '+' ? character : '_');
        }

        var safe = builder.ToString().TrimStart('.');
        return safe.Length == 0 ? "download.zip" : safe;
    }

    [GeneratedRegex("(?<![A-Za-z0-9])[vV]?[0-9]+(?:\\.[0-9]+)*(?![A-Za-z0-9])", RegexOptions.CultureInvariant, 1000)]
    private static partial Regex Version();

    [GeneratedRegex("\\*{2,}", RegexOptions.CultureInvariant, 1000)]
    private static partial Regex Wildcards();
}