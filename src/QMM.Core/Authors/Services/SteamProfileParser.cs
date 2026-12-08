using System.Xml;
using System.Xml.Linq;

using QMM.Core.Authors.Abstractions;

namespace QMM.Core.Authors.Services;

/// <summary>
/// <see cref="ISteamProfileParser" /> on <c>System.Xml.Linq</c>, with DTDs refused.
/// </summary>
public sealed class SteamProfileParser : ISteamProfileParser
{
    private static readonly XmlReaderSettings Settings = new()
    {
        DtdProcessing = DtdProcessing.Prohibit,
        XmlResolver = null,
    };

    /// <inheritdoc />
    public string? PersonaName(string xml)
    {
        ArgumentNullException.ThrowIfNull(xml);

        XDocument document;
        try
        {
            using var text = new StringReader(xml);
            using var reader = XmlReader.Create(text, Settings);
            document = XDocument.Load(reader);
        }
        catch (XmlException)
        {
            // Steam sometimes answers with an HTML page (a rate limit or an outage).
            return null;
        }

        return document.Root is { Name.LocalName: "profile" } profile
            && profile.Element("steamID")?.Value is { } name
            && !string.IsNullOrWhiteSpace(name)
            ? name.Trim()
            : null;
    }
}