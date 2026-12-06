using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Media;

namespace PKHeX.Mobile.Controls;

/// <summary>
/// 24×24 격자로 그린 선 아이콘. 글자색(Foreground)을 물려받아 버튼 상태에 맞춰 색이 바뀌어요.
/// 선 굵기도 아이콘 크기에 비례해서 작은 아이콘도 무게감이 같아요.
/// </summary>
public sealed class Glyph : Control
{
    public static readonly StyledProperty<Geometry?> DataProperty =
        AvaloniaProperty.Register<Glyph, Geometry?>(nameof(Data));

    public static readonly StyledProperty<IBrush?> ForegroundProperty =
        TextElement.ForegroundProperty.AddOwner<Glyph>();

    public static readonly StyledProperty<double> StrokeThicknessProperty =
        AvaloniaProperty.Register<Glyph, double>(nameof(StrokeThickness), 2.0);

    public static readonly StyledProperty<bool> IsFilledProperty =
        AvaloniaProperty.Register<Glyph, bool>(nameof(IsFilled));

    public static readonly StyledProperty<double> SizeProperty =
        AvaloniaProperty.Register<Glyph, double>(nameof(Size), 20.0);

    static Glyph()
    {
        AffectsRender<Glyph>(DataProperty, ForegroundProperty, StrokeThicknessProperty, IsFilledProperty);
        AffectsMeasure<Glyph>(SizeProperty);
    }

    public Geometry? Data { get => GetValue(DataProperty); set => SetValue(DataProperty, value); }
    public IBrush? Foreground { get => GetValue(ForegroundProperty); set => SetValue(ForegroundProperty, value); }
    public double StrokeThickness { get => GetValue(StrokeThicknessProperty); set => SetValue(StrokeThicknessProperty, value); }
    public bool IsFilled { get => GetValue(IsFilledProperty); set => SetValue(IsFilledProperty, value); }
    public double Size { get => GetValue(SizeProperty); set => SetValue(SizeProperty, value); }

    protected override Size MeasureOverride(Size availableSize) => new(Size, Size);

    public override void Render(DrawingContext context)
    {
        if (Data is not { } g || Foreground is not { } brush)
            return;
        var b = Bounds;
        var s = Math.Min(b.Width, b.Height) / 24.0;
        if (s <= 0)
            return;
        var ox = (b.Width - (24 * s)) / 2;
        var oy = (b.Height - (24 * s)) / 2;
        using (context.PushTransform(Matrix.CreateScale(s, s) * Matrix.CreateTranslation(ox, oy)))
        {
            if (IsFilled)
                context.DrawGeometry(brush, null, g);
            else
                context.DrawGeometry(null, new Pen(brush, StrokeThickness, lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round), g);
        }
    }
}
