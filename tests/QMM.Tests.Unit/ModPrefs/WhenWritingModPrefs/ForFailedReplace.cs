using QMM.Tests.Unit.Installation;

namespace QMM.Tests.Unit.ModPrefs.WhenWritingModPrefs;

/// <summary>
/// A failed replace of <c>modprefs.json</c> reports its own error, even when the temporary file can't be removed.
/// </summary>
public class ForFailedReplace : InstallTestBase
{
    private const string Original = """{ "Order": ["A"], "Disabled": [] }""";

    [Test]
    public async Task TheOriginalError_IsThrown_WhenTheTemporaryFileCantBeDeleted()
    {
        Pipeline.WriteModPrefs(Original);
        FileSystem.MoveFault = (_, destination) =>
            destination == Pipeline.ModPrefsFile ? new IOException("Simulated crash while replacing the file.") : null;
        FileSystem.DeleteFault = path =>
            path.Contains(".qmm-tmp-", StringComparison.Ordinal) ? new UnauthorizedAccessException("Simulated locked file.") : null;

        await Assert.That(() => Pipeline.ModPrefs.UpdateAsync(prefs => prefs with { Disabled = ["A"] }))
            .Throws<IOException>()
            .WithMessage("Simulated crash while replacing the file.");
        await Assert.That(FileSystem.File.ReadAllText(Pipeline.ModPrefsFile)).IsEqualTo(Original);
    }

    [Test]
    public async Task TheTemporaryFile_IsRemoved()
    {
        Pipeline.WriteModPrefs(Original);
        FileSystem.MoveFault = (_, destination) =>
            destination == Pipeline.ModPrefsFile ? new IOException("Simulated crash while replacing the file.") : null;

        await Assert.That(() => Pipeline.ModPrefs.UpdateAsync(prefs => prefs with { Disabled = ["A"] })).Throws<IOException>();

        var temporary = FileSystem.Directory.GetFiles(Pipeline.GameDataFolder, "modprefs.json.qmm-tmp-*");
        await Assert.That(temporary).IsEmpty();
    }
}