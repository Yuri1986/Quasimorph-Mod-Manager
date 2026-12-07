namespace QMM.App.Dialogs.Abstractions;

/// <summary>
/// Shortens a list of names for a dialog: the first few by name, then how many more there are.
/// </summary>
public interface IShortListFormatter
{
    /// <summary>
    /// One bullet line ("• name") for each of the first <c>ShortListFormatter.MaxListed</c> items, then
    /// "• and N more" when there are more. The caller joins the lines.
    /// </summary>
    IReadOnlyList<string> Lines(IReadOnlyList<string> items);
}