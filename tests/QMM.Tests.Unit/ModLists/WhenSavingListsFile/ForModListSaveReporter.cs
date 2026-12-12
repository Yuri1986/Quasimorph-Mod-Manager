using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

using QMM.App.Dialogs.Models;
using QMM.App.ModLists.Services;
using QMM.Tests.Common.Dialogs.Services;

namespace QMM.Tests.Unit.ModLists.WhenSavingListsFile;

/// <summary>
/// A change of the mod lists whose file can't be saved is logged and shown, and the caller learns it wasn't written.
/// </summary>
public class ForModListSaveReporter
{
    private readonly RecordingDialogService _dialogs = new();
    private readonly FakeLogger<ModListSaveReporter> _logger = new();

    private ModListSaveReporter Reporter() => new(_dialogs, _logger);

    [Test]
    public async Task ASaveThatWorks_ReturnsTrue_AndShowsNothing()
    {
        var saved = await Reporter().TrySaveAsync(() => Task.CompletedTask);

        await Assert.That(saved).IsTrue();
        await Assert.That(_dialogs.Shown).IsEmpty();
    }

    [Test]
    [Arguments(typeof(IOException))]
    [Arguments(typeof(UnauthorizedAccessException))]
    public async Task AFileError_ReturnsFalse_IsLoggedAndShown(Type exceptionType)
    {
        var exception = (Exception)Activator.CreateInstance(exceptionType, "disk full")!;

        var saved = await Reporter().TrySaveAsync(() => throw exception);

        await Assert.That(saved).IsFalse();
        var dialog = _dialogs.Shown.Single();
        await Assert.That(dialog.Kind).IsEqualTo(DialogKind.Error);
        await Assert.That(dialog.Title).IsEqualTo("Can't save the mod lists");
        await Assert.That(dialog.Message).IsEqualTo("disk full");
        await Assert.That(_logger.LatestRecord.Level).IsEqualTo(LogLevel.Error);
        await Assert.That(_logger.LatestRecord.Exception).IsSameReferenceAs(exception);
    }

    [Test]
    public async Task AnyOtherError_IsPassedOn()
    {
        await Assert.That(() => Reporter().TrySaveAsync(() => throw new InvalidOperationException("unexpected")))
            .Throws<InvalidOperationException>();
        await Assert.That(_dialogs.Shown).IsEmpty();
    }
}