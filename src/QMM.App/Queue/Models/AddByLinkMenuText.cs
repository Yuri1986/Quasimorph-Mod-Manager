namespace QMM.App.Queue.Models;

/// <summary>
/// The wording of the top bar's Add mod ▾ item that opens the Add by link or ID dialog, for messages that point to it.
/// The item's header in the main window must read <see cref="Item" />; a UI test checks that it does.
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