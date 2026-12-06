using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.VisualTree;

namespace QMM.Tests.UI.Support.Services;

/// <summary>
/// Measures where a dialog's controls end up inside its window.
/// </summary>
public sealed class DialogLayout(Window window)
{
    /// <summary>
    /// Whether the visible control with each of <paramref name="automationIds" /> lies completely inside the window's
    /// client area, so it can be seen and clicked.
    /// </summary>
    public bool AreInside(params string[] automationIds) => automationIds.All(id => IsInside(Find(id)));

    private Control Find(string automationId) =>
        window.GetVisualDescendants().OfType<Control>()
            .First(c => AutomationProperties.GetAutomationId(c) == automationId && c.IsEffectivelyVisible);

    private bool IsInside(Control control)
    {
        var topLeft = control.TranslatePoint(default, window);
        var bottomRight = control.TranslatePoint(new Point(control.Bounds.Width, control.Bounds.Height), window);
        return topLeft is { } start && bottomRight is { } end
            && control.Bounds.Width > 0 && control.Bounds.Height > 0
            && start.X >= 0 && start.Y >= 0
            && end.X <= window.ClientSize.Width + 0.5 && end.Y <= window.ClientSize.Height + 0.5;
    }
}