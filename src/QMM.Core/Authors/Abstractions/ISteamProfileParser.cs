namespace QMM.Core.Authors.Abstractions;

/// <summary>
/// Reads the persona name from a Steam profile's XML summary (<c>/profiles/&lt;id&gt;/?xml=1</c>).
/// </summary>
public interface ISteamProfileParser
{
    /// <summary>
    /// The text of the root <c>steamID</c> element, trimmed; <see langword="null" /> when the XML can't be read, is an
    /// error answer (<c>&lt;response&gt;&lt;error&gt;</c>), or holds no name.
    /// </summary>
    string? PersonaName(string xml);
}