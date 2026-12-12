using QMM.Core.Library.Models;
using QMM.Core.Storage.Exceptions;

namespace QMM.Tests.Unit.Library.WhenStoringState;

/// <summary>
/// state.json written by a newer QMM is never written over.
/// </summary>
public class ForStateFromNewerQmm : LibraryTestBase
{
    private const string NewerState = """{ "schemaVersion": 99, "mods": {} }""";

    [Test]
    public async Task RecordingState_RefusesToOverwriteTheFile()
    {
        WriteStateFile(NewerState);
        using var store = CreateStateStore();

        await Assert.That(() => store.SetAsync(Entry("Other", new ManualModSource())))
            .Throws<JsonFileVersionTooNewException>();
        await Assert.That(FileSystem.File.ReadAllText(StateFile)).IsEqualTo(NewerState);
    }
}