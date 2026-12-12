using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using QMM.Core.Library.Models;
using QMM.Core.Settings.Abstractions;
using QMM.Core.Settings.Models;

namespace QMM.Tests.Unit.Settings.WhenReadingInactiveSort;

/// <summary>
/// <c>inactiveSort</c> in <c>settings.json</c> is a UI preference: a value QMM doesn't know falls back to the default
/// sort and never makes the whole file count as corrupt.
/// </summary>
public class ForSavedValues : SettingsTestBase
{
    [Test]
    [Arguments("""{ "key": "Size", "direction": "Descending" }""", null, SortDirection.Descending)]
    [Arguments("""{ "key": "Installed", "direction": "Sideways" }""", ModSortKey.Installed, null)]
    [Arguments("""{ "key": 7, "direction": "7" }""", null, null)]
    [Arguments("""{ "key": { "name": "Size" }, "direction": ["Up"] }""", null, null)]
    [Arguments("""{ "key": "Name, Author" }""", null, null)]
    public async Task AnUnknownValue_IsLeftOut_AndTheRestOfTheFileApplies(
        string inactiveSort,
        ModSortKey? key,
        SortDirection? direction)
    {
        WriteSettingsFile($$"""{ "schemaVersion": 1, "logRetentionDays": 30, "inactiveSort": {{inactiveSort}} }""");
        using var services = BuildServices();

        var settings = services.GetRequiredService<IOptionsMonitor<QmmSettings>>().CurrentValue;
        var file = await services.GetRequiredService<ISettingsStore>().LoadAsync();

        await Assert.That(services.GetRequiredService<ISettingsFileReader>().LastResult!.Status).IsEqualTo(SettingsFileStatus.Loaded);
        await Assert.That(settings.LogRetentionDays).IsEqualTo(30);
        await Assert.That(file.InactiveSort).IsEqualTo(new InactiveListSort { Key = key, Direction = direction });
        await Assert.That(FileSystem.File.Exists(SettingsFile)).IsTrue();
    }

    [Test]
    public async Task AKnownValue_RoundTrips()
    {
        using var services = BuildServices();
        var store = services.GetRequiredService<ISettingsStore>();
        var sort = new InactiveListSort { Key = ModSortKey.Updated, Direction = SortDirection.Descending };

        await store.UpdateAsync(file => file with { InactiveSort = sort });

        await Assert.That(ReadSettingsFile()).Contains("\"key\": \"Updated\"");
        await Assert.That(ReadSettingsFile()).Contains("\"direction\": \"Descending\"");
        await Assert.That((await store.LoadAsync()).InactiveSort).IsEqualTo(sort);
    }
}