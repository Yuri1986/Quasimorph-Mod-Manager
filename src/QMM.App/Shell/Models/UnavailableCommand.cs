using System.Windows.Input;

namespace QMM.App.Shell.Models;

/// <summary>
/// The command of a menu item whose feature isn't built yet: it can never run, so the item shows disabled. The
/// feature that implements the item replaces it with a real command.
/// </summary>
/// <param name="Feature">The feature in <c>plans/001-features.md</c> that implements the item, for example "F08".</param>
public sealed record UnavailableCommand(string Feature) : ICommand
{
    /// <inheritdoc />
    /// <remarks>Never raised: the command never becomes available.</remarks>
    public event EventHandler? CanExecuteChanged
    {
        add { }
        remove { }
    }

    /// <summary>
    /// The tooltip text for the disabled item.
    /// </summary>
    public string ToolTip => $"Coming in {Feature}";

    /// <inheritdoc />
    public bool CanExecute(object? parameter) => false;

    /// <inheritdoc />
    public void Execute(object? parameter)
    {
    }
}