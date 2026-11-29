using System.Globalization;

using QMM.Core.Library.Services;

namespace QMM.Tests.Unit.Library.WhenTruncatingTitle;

public class ForLongTitles
{
    private readonly FolderNameSanitizer _sanitizer = new();

    [Test]
    public async Task TheLimitIsSixty()
    {
        await Assert.That(_sanitizer.MaxTitleLength).IsEqualTo(60);
    }

    [Test]
    public async Task AShortTitle_IsUnchanged()
    {
        var title = new string('a', 60);

        await Assert.That(_sanitizer.TruncateTitle(title)).IsEqualTo(title);
    }

    [Test]
    public async Task ALongTitle_IsCutToSixty()
    {
        await Assert.That(_sanitizer.TruncateTitle(new string('a', 61))).IsEqualTo(new string('a', 60));
    }

    [Test]
    public async Task TrailingSpacesAndDots_LeftByTheCut_AreTrimmed()
    {
        var title = new string('a', 57) + " . b";

        await Assert.That(_sanitizer.TruncateTitle(title)).IsEqualTo(new string('a', 57));
    }

    [Test]
    public async Task EmojiAndCombiningMarks_AreNeverSplit()
    {
        // 59 letters, then an emoji (a surrogate pair) and an "e" with a combining acute accent.
        var title = new string('a', 59) + "🎒" + "é";

        var truncated = _sanitizer.TruncateTitle(title);

        await Assert.That(truncated).IsEqualTo(new string('a', 59) + "🎒");
        await Assert.That(new StringInfo(truncated).LengthInTextElements).IsEqualTo(60);
    }
}