using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;

using QMM.App.Library.Abstractions;
using QMM.App.Library.ViewModels;
using QMM.Core.GitHub.Services;
using QMM.Core.Library.Models;
using QMM.Core.Library.Services;
using QMM.Core.Workshop.Services;
using QMM.Tests.Common.Authors.Services;
using QMM.Tests.Common.Library.Services;
using QMM.Tests.Common.ModBackups.Services;
using QMM.Tests.Common.Removal.Services;
using QMM.Tests.Common.Shell.Services;

namespace QMM.Tests.Unit.Library;

/// <summary>
/// A details panel over a fake library host and recording openers.
/// </summary>
public abstract class ModDetailsTestBase
{
    protected FakeModDetailsHost Host { get; } = new();

    protected ScriptedThumbnailLoader Thumbnails { get; } = new();

    protected RecordingPageOpener Pages { get; } = new();

    protected RecordingFolderOpener Folders { get; } = new();

    protected RecordingModRemovalWorkflow Removal { get; } = new();

    protected RecordingModBackupWorkflow Backup { get; } = new();
    protected ScriptedModAuthorResolver Authors { get; } = new();

    protected LibraryFixture Fixture { get; } = new();

    protected ModDetailsViewModel CreateDetails() =>
        new(
            Host,
            Thumbnails,
            new ModPageLinks(new WorkshopAddresses(), new GitHubUrls()),
            Pages,
            Folders,
            Removal,
            Backup,
            Authors,
            NullLogger<ModDetailsViewModel>.Instance);

    protected ModRowViewModel AddRow(InstalledMod mod)
    {
        var row = LibraryFixture.Row(mod);
        Host.Rows.Add(row);
        return row;
    }
}