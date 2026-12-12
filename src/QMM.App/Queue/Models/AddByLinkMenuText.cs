namespace QMM.App.Queue.Models;

/// <summary>
/// The wording of the top bar's Add mod ▾ item that opens the Add by link or ID dialog, for messages that point to it.
/// The main window binds the item's header to <see cref="Item" /> (<c>x:Static</c>); a UI test checks that it reads the same.
/// </summary>
public static class AddByLinkMenuText
{
    /// <summary>
    /// The item's header.
    /// </summary>
    public const string Item = "Workshop or GitHub link or ID...";

    /// <summary>
    /// The way to the item from the top bar.
    /// </summary>
    public const string Path = "Add mod → " + Item;
}