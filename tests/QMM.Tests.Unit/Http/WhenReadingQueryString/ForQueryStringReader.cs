using QMM.Core.Http.Models;
using QMM.Core.Http.Services;

namespace QMM.Tests.Unit.Http.WhenReadingQueryString;

public class ForQueryStringReader
{
    private readonly QueryStringReader _reader = new();

    [Test]
    public async Task Parameters_AreReadInOrder_Unescaped()
    {
        var parameters = _reader.Read(new Uri("https://example.com/page?id=123&search%20text=a%26b&id=456"));

        await Assert.That(parameters).IsEquivalentTo(
            [new QueryParameter("id", "123"), new QueryParameter("search text", "a&b"), new QueryParameter("id", "456")],
            TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    [Test]
    public async Task ANameWithoutEquals_HasNoValue_AndEmptyPairsAreLeftOut()
    {
        var parameters = _reader.Read(new Uri("https://example.com/page?&flag&empty=&"));

        await Assert.That(parameters).IsEquivalentTo(
            [new QueryParameter("flag", null), new QueryParameter("empty", string.Empty)],
            TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    [Test]
    public async Task NoQuery_GivesNoParameters()
    {
        await Assert.That(_reader.Read(new Uri("https://example.com/page"))).IsEmpty();
        await Assert.That(_reader.Read(new Uri("relative/page", UriKind.Relative))).IsEmpty();
    }
}