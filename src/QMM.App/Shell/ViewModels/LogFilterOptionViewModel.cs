using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using QMM.App.Shell.Models;

namespace QMM.App.Shell.ViewModels;

/// <summary>
/// One filter chip of the log drawer.
/// </summary>
public sealed class LogFilterOptionViewModel : ObservableObject
{
    private readonly LogPaneViewModel _pane;

    public LogFilterOptionViewModel(LogFilter filter, LogPaneViewModel pane)
    {
        ArgumentNullException.ThrowIfNull(pane);
        Filter = filter;
        _pane = pane;
        PickCommand = new RelayCommand(() => _pane.Filter = Filter);
    }

    /// <summary>
    /// The filter.
    /// </summary>
    public LogFilter Filter { get; }

    /// <summary>
    /// The chip's text.
    /// </summary>
    public string Label => Filter.ToString();

    /// <summary>
    /// The chip's AutomationId.
    /// </summary>
    public string AutomationId => $"LogPane.Filter.{Filter}";

    /// <summary>
    /// Whether this is the chosen filter.
    /// </summary>
    public bool IsSelected => _pane.Filter == Filter;

    /// <summary>
    /// Chooses this filter.
    /// </summary>
    public IRelayCommand PickCommand { get; }

    /// <summary>
    /// Tells the view that the chosen filter changed.
    /// </summary>
    public void Refresh() => OnPropertyChanged(nameof(IsSelected));
}