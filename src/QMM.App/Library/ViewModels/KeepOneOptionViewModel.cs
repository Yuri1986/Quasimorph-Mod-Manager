using System.Windows.Input;

namespace QMM.App.Library.ViewModels;

/// <summary>
/// One "Keep" button of a duplicate in the Problems panel: keeps <see cref="Folder" /> and removes the other copies.
/// </summary>
/// <param name="Folder">The folder to keep.</param>
/// <param name="Command">Keeps <paramref name="Folder" /> and removes the others.</param>
public sealed record KeepOneOptionViewModel(string Folder, ICommand Command)
{
    /// <summary>
    /// The button's text.
    /// </summary>
    public string Label => $"Keep \"{Folder}\"";

    /// <summary>
    /// The button's AutomationId, <c>Library.Problem.Keep.&lt;folder&gt;</c>.
    /// </summary>
    public string AutomationId => $"Library.Problem.Keep.{Folder}";
}