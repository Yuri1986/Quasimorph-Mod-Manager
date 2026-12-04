using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Media;

namespace QMM.App.Theme.Views;

/// <summary>
/// Draws a Lucide icon (an <c>Icon.*</c> geometry from <c>Icons.axaml</c>) the way Lucide's SVGs do: round 2-unit
/// strokes on a 24 × 24 grid, scaled to the control's size, in the inherited foreground colour.
/// </summary>
public sealed class LucideIcon : Control
{
    /// <summary>
    /// The icon's geometry on the 24 × 24 grid.
    /// </summary>
    public static readonly StyledProperty<Geometry?> DataProperty =
        AvaloniaProperty.Register<LucideIcon, Geometry?>(nameof(Data));

    /// <summary>
    /// The stroke colour; inherited, so an icon in a button takes the button's text colour.
    /// </summary>
    public static readonly StyledProperty<IBrush?> ForegroundProperty =
        TextElement.ForegroundProperty.AddOwner<LucideIcon>();

    private const double GridSize = 24;
    private const double StrokeWidth = 2;

    static LucideIcon() => AffectsRender<LucideIcon>(DataProperty, ForegroundProperty);

    /// <summary>
    /// The icon's geometry on the 24 × 24 grid.
    /// </summary>
    public Geometry? Data
    {
        get => GetValue(DataProperty);
        set => SetValue(DataProperty, value);
    }

    /// <summary>
    /// The stroke colour.
    /// </summary>
    public IBrush? Foreground
    {
        get => GetValue(ForegroundProperty);
        set => SetValue(ForegroundProperty, value);
    }

    /// <inheritdoc />
    public override void Render(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (Data is not { } data || Foreground is not { } brush)
        {
            return;
        }

        var size = Math.Min(Bounds.Width, Bounds.Height);
        var scale = size / GridSize;
        var offset = new Vector((Bounds.Width - size) / 2, (Bounds.Height - size) / 2);
        var pen = new Pen(brush, StrokeWidth, lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round);
        using (context.PushTransform(Matrix.CreateScale(scale, scale) * Matrix.CreateTranslation(offset)))
        {
            context.DrawGeometry(null, pen, data);
        }
    }
}