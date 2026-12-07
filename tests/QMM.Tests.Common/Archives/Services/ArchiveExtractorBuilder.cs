using System.IO.Abstractions;

using QMM.Core.Archives.Models;
using QMM.Core.Archives.Services;
using QMM.Core.Storage.Services;
using QMM.Tests.Common.AppData.Services;
using QMM.Tests.Common.Storage.Services;

namespace QMM.Tests.Common.Archives.Services;

/// <summary>
/// Builds the real <see cref="ArchiveExtractor" /> with the spec's caps, on an in-memory file system unless one is
/// given (for example for a <c>GitHubAssetSelector</c>, which asks it which file names are archives).
/// </summary>
public sealed class ArchiveExtractorBuilder
{
    /// <summary>
    /// The caps the extractor applies; the spec's by default.
    /// </summary>
    public ArchiveLimits Limits { get; init; } = ArchiveLimits.Default;

    public ArchiveExtractor Build(IFileSystem? fileSystem = null)
    {
        var files = fileSystem ?? new FakeFileSystem();
        var containment = new PathContainment(files, new FixedAppDataLocation(files.Path.GetTempPath()));
        return new ArchiveExtractor(files, new ArchiveEntryPathResolver(files, containment), new LimitedStreamCopier(files), Limits);
    }
}