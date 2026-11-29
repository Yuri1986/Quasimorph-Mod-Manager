namespace QMM.Core.Library.Abstractions;

/// <summary>
/// Makes mod folder names portable (spec: "Platform specifics", folder names).
/// </summary>
public interface IFolderNameSanitizer
{
    /// <summary>
    /// The longest title, in text elements, that <see cref="TruncateTitle" /> keeps.
    /// </summary>
    int MaxTitleLength { get; }

    /// <summary>
    /// Replaces characters Windows rejects (<c>&lt;&gt;:"/\|?*</c> and control characters) with spaces on every OS,
    /// collapses runs of spaces, trims leading spaces and trailing dots and spaces, and appends <c>_</c> to a
    /// Windows device name (<c>CON</c>, <c>NUL</c>, <c>COM1</c>, ...). Other Unicode, such as <c>—</c>, is kept.
    /// Returns an empty string when nothing usable is left.
    /// </summary>
    string Sanitize(string name);

    /// <summary>
    /// Cuts <paramref name="title" /> to <see cref="MaxTitleLength" /> text elements (never inside a surrogate pair
    /// or a combining sequence) and trims trailing dots and spaces again.
    /// </summary>
    string TruncateTitle(string title);
}