using System.Globalization;

using QMM.App.Library.Abstractions;
using QMM.Core.Library.Abstractions;
using QMM.Core.Library.Models;

namespace QMM.App.Library.Services;

/// <summary>
/// <see cref="IModLabelFormatter" /> with the library's English texts.
/// </summary>
public sealed class ModLabelFormatter : IModLabelFormatter
{
    private readonly IModSourceDetector _sourceDetector;

    public ModLabelFormatter(IModSourceDetector sourceDetector)
    {
        ArgumentNullException.ThrowIfNull(sourceDetector);
        _sourceDetector = sourceDetector;
    }

    /// <inheritdoc />
    public string FormatTitle(InstalledMod mod)
    {
        ArgumentNullException.ThrowIfNull(mod);

        return !string.IsNullOrWhiteSpace(mod.State?.Title)
            ? mod.State.Title
            : _sourceDetector.GetTitleFromFolderName(mod.Folder) is { Length: > 0 } title ? title : mod.Folder;
    }

    /// <inheritdoc />
    public string FormatSource(ModSource source) => source switch
    {
        WorkshopModSource workshop => $"Workshop {workshop.WorkshopId.ToString(CultureInfo.InvariantCulture)}",
        GitHubModSource gitHub => $"GitHub {gitHub.Owner}/{gitHub.Repo}",
        ArchiveModSource archive => $"Archive {archive.FileName}",
        ManualModSource => "Manual",
        _ => throw new ArgumentOutOfRangeException(nameof(source), source, "Unknown mod source."),
    };
}