using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.VisualTree;

using QMM.App.Dialogs.Models;
using QMM.App.Dialogs.Services;
using QMM.App.Dialogs.Views;
using QMM.App.Threading.Services;

namespace QMM.Tests.UI.Support.Services;

/// <summary>
/// A shown owner window with the real dialog service, which shows one registered dialog view in a
/// <see cref="DialogWindow" />. Create, use and close it inside one headless dispatch.
/// </summary>
public sealed class DialogHost
{
    private DialogHost(Window owner, AvaloniaDialogService dialogs)
    {
        Owner = owner;
        Dialogs = dialogs;
    }

    public Window Owner { get; }

    public AvaloniaDialogService Dialogs { get; }

    /// <summary>
    /// The dialog the service shows on top of the owner.
    /// </summary>
    public DialogWindow Dialog => Owner.OwnedWindows.OfType<DialogWindow>().Single();

    /// <summary>
    /// Shows the owner window, with a dialog service that knows only <paramref name="view" />.
    /// </summary>
    public static DialogHost Show(ViewRegistration view)
    {
        var owner = new Window();
        owner.Show();
        var views = new ViewFactory([view]);
        return new DialogHost(owner, new AvaloniaDialogService(views, new FixedOwner(owner), new AvaloniaUiDispatcher()));
    }

    /// <summary>
    /// Runs pending UI work, so a dialog the service was asked for is shown, and returns it.
    /// </summary>
    public DialogWindow ShownDialog()
    {
        Dispatcher.UIThread.RunJobs();
        return Dialog;
    }

    /// <summary>
    /// The control with <paramref name="automationId" /> in the open dialog.
    /// </summary>
    public T Find<T>(string automationId)
        where T : Control =>
        Dialog.GetVisualDescendants().OfType<T>().Single(control => AutomationProperties.GetAutomationId(control) == automationId);

    /// <summary>
    /// Closes the owner window.
    /// </summary>
    public void Close() => Owner.Close();
}