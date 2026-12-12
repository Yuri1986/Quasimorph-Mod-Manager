using System.Text.Json;

using QMM.Core.Library.Models;

namespace QMM.Tests.Unit.Library.WhenAskingModSource;

/// <summary>
/// The members a source answers from its own data are not stored: <c>state.json</c>, <c>queue.json</c>, mod lists and
/// backups keep the same text. (<c>isUpdatable</c> of an updatable kind has always been written, and is ignored on
/// reading.)
/// </summary>
public class ForStoredJson
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

    private static readonly DateTimeOffset At = new(2025, 6, 7, 8, 9, 10, TimeSpan.Zero);

    public static IEnumerable<Func<(ModSource Source, string Json)>> Sources()
    {
        yield return () => (new WorkshopModSource(3348894966, Pinned: true), """{"kind":"workshop","workshopId":3348894966,"pinned":true,"isUpdatable":true}""");
        yield return () => (
            new GitHubModSource("owner", "repo", "*.zip", "v1", At, true, Pinned: true),
            """{"kind":"github","owner":"owner","repo":"repo","assetPattern":"*.zip","tag":"v1","publishedAt":"2025-06-07T08:09:10+00:00","includePrerelease":true,"pinned":true,"isUpdatable":true}""");
        yield return () => (new ArchiveModSource("mod.zip", "ab", At), """{"kind":"archive","fileName":"mod.zip","sha256":"ab","importedAt":"2025-06-07T08:09:10+00:00"}""");
        yield return () => (new ManualModSource(), """{"kind":"manual"}""");
    }

    [Test]
    [MethodDataSource(nameof(Sources))]
    public async Task EachKind_IsWrittenWithItsRecordedFieldsOnly((ModSource Source, string Json) sample)
    {
        await Assert.That(JsonSerializer.Serialize(sample.Source, Options)).IsEqualTo(sample.Json);
    }

    [Test]
    [MethodDataSource(nameof(Sources))]
    public async Task EachKind_ReadsBackEqual((ModSource Source, string Json) sample)
    {
        await Assert.That(JsonSerializer.Deserialize<ModSource>(sample.Json, Options)).IsEqualTo(sample.Source);
    }
}