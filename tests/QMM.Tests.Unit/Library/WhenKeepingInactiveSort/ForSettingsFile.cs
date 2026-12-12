using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

using QMM.App.Library.Services;
using QMM.Core.Library.Models;
using QMM.Core.Settings.Models;
using QMM.Tests.Common.Settings.Services;

namespace QMM.Tests.Unit.Library.WhenKeepingInactiveSort;

/// <summary>
/// Issue #177: the Inactive list's order is kept as <c>inactiveSort</c> in <c>settings.json</c>; a file that can't be
/// read or written is logged, and a cancellation is passed on.
/// </summary>
public class ForSettingsFile
{
    private readonly InMemorySettingsStore _settings = new();
    private readonly FakeLogger<InactiveSortSettings> _logger = new();

    private InactiveSortSettings CreateStore() => new(_settings, _logger);

    [Test]
    public async Task NothingSaved_LoadsTheDefault()
    {
        await Assert.That(await CreateStore().LoadAsync()).IsEqualTo(ModSortOrder.Default);
    }

    [Test]
    public async Task ASavedOrder_IsLoaded()
    {
        _settings.Current = new SettingsFile { InactiveSort = new InactiveListSort { Key = ModSortKey.Author, Direction = SortDirection.Descending } };

        await Assert.That(await CreateStore().LoadAsync()).IsEqualTo(new ModSortOrder(ModSortKey.Author, SortDirection.Descending));
    }

    [Test]
    public async Task AnUnreadableFile_LoadsNothing_AndIsLogged()
    {
        _settings.Failure = new IOException("locked");

        await Assert.That(await CreateStore().LoadAsync()).IsNull();
        await Assert.That(_logger.Collector.GetSnapshot().Single().Level).IsEqualTo(LogLevel.Warning);
    }

    [Test]
    public async Task ACancelledRead_IsPassedOn()
    {
        _settings.Failure = new OperationCanceledException();

        await Assert.That(async () => await CreateStore().LoadAsync()).Throws<OperationCanceledException>();
    }

    [Test]
    public async Task Saving_WritesTheOrder()
    {
        await CreateStore().SaveAsync(new ModSortOrder(ModSortKey.Updated, SortDirection.Ascending));

        await Assert.That(_settings.Current.InactiveSort!.Key).IsEqualTo(ModSortKey.Updated);
        await Assert.That(_settings.Current.InactiveSort!.Direction).IsEqualTo(SortDirection.Ascending);
    }

    [Test]
    public async Task AFileThatCantBeWritten_IsLogged_NotThrown()
    {
        _settings.Failure = new UnauthorizedAccessException("read-only");

        await CreateStore().SaveAsync(new ModSortOrder(ModSortKey.Updated, SortDirection.Ascending));

        await Assert.That(_logger.Collector.GetSnapshot().Single().Level).IsEqualTo(LogLevel.Warning);
    }
}