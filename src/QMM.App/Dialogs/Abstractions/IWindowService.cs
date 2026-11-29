namespace QMM.App.Dialogs.Abstractions;

/// <summary>
/// Opens secondary, non-modal windows (for example the Workshop browser) for view models whose view is registered.
/// </summary>
public interface IWindowService
{
    /// <summary>
    /// Shows the window for <paramref name="viewModel" />, or brings it to the front if it is already open.
    /// </summary>
    void Show(object viewModel);
}