using Avalonia.Markup.Xaml;
using Avalonia.Styling;

namespace QMM.App.Theme.Views;

/// <summary>
/// QMM's styles and resources (<c>QmmTheme.axaml</c>).
/// </summary>
public partial class QmmTheme : Styles
{
    public QmmTheme() => AvaloniaXamlLoader.Load(this);
}