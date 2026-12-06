using Microsoft.Extensions.Time.Testing;

using QMM.App.Library.Services;
using QMM.Core.Library.Models;
using QMM.Core.Library.Services;

namespace QMM.Tests.Unit.Library.WhenFormattingModText;

public class ForProblems
{
    private readonly ModDisplayFormatter _formatter;

    public ForProblems()
    {
        var time = new FakeTimeProvider();
        time.SetLocalTimeZone(TimeZoneInfo.CreateCustomTimeZone("QMM+2", TimeSpan.FromHours(2), "QMM+2", "QMM+2"));
        _formatter = new ModDisplayFormatter(new ModSourceDetector(), time);
    }

    [Test]
    public async Task DuplicateNamesTheSharedNameAndEveryFolder()
    {
        var text = _formatter.FormatProblem(new ModProblem(
            ModProblemKind.DuplicateUniqueModName,
            ["3469678797 Mod Configuration Menu", "MCM"],
            "Crynano_ModConfigMenu"));

        await Assert.That(text).Contains("Crynano_ModConfigMenu");
        await Assert.That(text).Contains("\"MCM\"");
        await Assert.That(text).Contains("\"3469678797 Mod Configuration Menu\"");
    }

    [Test]
    public async Task DependencyProblemsNameTheModAndTheDependency()
    {
        var missing = _formatter.FormatProblem(
            new ModProblem(ModProblemKind.MissingDependency, ["Menu"], "Menu", "Crynano_ModConfigMenu"));
        var order = _formatter.FormatProblem(
            new ModProblem(ModProblemKind.LoadsBeforeDependency, ["Menu"], "Menu", "Crynano_ModConfigMenu"));

        await Assert.That(missing).IsEqualTo("Menu (\"Menu\") needs Crynano_ModConfigMenu, which no enabled mod provides.");
        await Assert.That(order).IsEqualTo("Menu (\"Menu\") loads before its dependency Crynano_ModConfigMenu.");
    }

    [Test]
    public async Task ALoadFailureNamesTheFolderTheLocalTimeAndTheReason()
    {
        var loggedAt = new DateTimeOffset(2026, 11, 29, 14, 2, 0, TimeSpan.Zero);
        var text = _formatter.FormatProblem(
            new ModProblem(ModProblemKind.LoadFailed, ["MCM"], "Crynano_ModConfigMenu", Detail: "broken", LoggedAt: loggedAt));

        await Assert.That(text).IsEqualTo("\"MCM\" failed to load at the last game start (2026-11-29 16:02): broken");
    }

    [Test]
    public async Task ManifestProblemsNameTheFolder()
    {
        var missing = _formatter.FormatProblem(new ModProblem(ModProblemKind.MissingManifest, ["Broken"]));
        var invalid = _formatter.FormatProblem(
            new ModProblem(ModProblemKind.InvalidManifest, ["Broken"], Detail: "UniqueModName is missing."));

        await Assert.That(missing).IsEqualTo("\"Broken\" has no modmanifest.json.");
        await Assert.That(invalid).IsEqualTo("\"Broken\" has an invalid modmanifest.json: UniqueModName is missing.");
    }
}