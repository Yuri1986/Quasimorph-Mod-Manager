namespace QMM.Core.Http.Models;

/// <summary>
/// An absolute web address read from text the user typed (the Workshop browser's address box, Add by ID or URL): text
/// without a scheme (no <c>://</c>) is read with <c>https://</c> in front. Which schemes and hosts are accepted is up
/// to the caller.
/// </summary>
public readonly record struct WebAddress
{
    private const string DefaultScheme = "https://";

    private WebAddress(Uri uri)
    {
        Uri = uri;
    }

    /// <summary>
    /// The absolute address.
    /// </summary>
    public Uri Uri { get; }

    /// <summary>
    /// Reads <paramref name="text" /> as an absolute address, adding <c>https://</c> when it has no scheme.
    /// </summary>
    /// <returns><see langword="false" /> when the text isn't an absolute address even then.</returns>
    public static bool TryParse(string text, out WebAddress address)
    {
        ArgumentNullException.ThrowIfNull(text);
        var withScheme = text.Contains("://", StringComparison.Ordinal) ? text : DefaultScheme + text;
        if (Uri.TryCreate(withScheme, UriKind.Absolute, out var uri))
        {
            address = new WebAddress(uri);
            return true;
        }

        address = default;
        return false;
    }
}