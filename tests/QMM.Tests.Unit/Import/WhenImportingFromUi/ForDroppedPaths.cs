using QMM.Core.Library.Models;
using QMM.Tests.Common.Import.Services;

namespace QMM.Tests.Unit.Import.WhenImportingFromUi;

/// <summary>
/// A dropped path: the workflow finds out whether it is a folder or an archive (review AF-B6), not the view model.
/// </summary>
public class ForDroppedPaths : ImportWorkflowTestBase
{
    [Test]
    public async Task AFolder_IsCopiedLikeAddFolder()
    {
        var folder = FileSystem.Path.Combine(Import.Root, "unpacked", "ShowHunger");
        FileSystem.Directory.CreateDirectory(folder);
        FileSystem.File.WriteAllText(FileSystem.Path.Combine(folder, "modmanifest.json"), """{ "UniqueModName": "NBKRedSpy_ShowHunger" }""");

        var installed = await Workflow.ImportDroppedAsync([folder]);

        await Assert.That(installed).IsTrue();
        await Assert.That(FileSystem.Directory.Exists(folder)).IsTrue();
        var source = (ArchiveModSource)(await Pipeline.StateStore.LoadAsync())["NBKRedSpy_ShowHunger"].Source!;
        await Assert.That(source.FileName).IsEqualTo("ShowHunger");
        await Assert.That(source.Sha256).IsNull();
    }

    [Test]
    public async Task AFile_IsImportedLikeAnArchive()
    {
        var path = Import.WriteArchive("ShowHunger.zip", new TestArchive().Mod("ShowHunger", "NBKRedSpy_ShowHunger").ToZip());

        var installed = await Workflow.ImportDroppedAsync([path]);

        await Assert.That(installed).IsTrue();
        var source = (ArchiveModSource)(await Pipeline.StateStore.LoadAsync())["NBKRedSpy_ShowHunger"].Source!;
        await Assert.That(source.FileName).IsEqualTo("ShowHunger.zip");
        await Assert.That(source.Sha256).IsNotNull();
        await Assert.That(Import.StagingLeftovers()).IsEmpty();
    }
}