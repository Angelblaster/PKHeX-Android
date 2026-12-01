using System;
using Avalonia;
using Avalonia.Controls;

namespace PKHeX.Mobile.Controls;

/// <summary>
/// 화면 폭에 따라 열 개수가 바뀌는 입력 폼용 패널.
/// 폰(좁음)에서는 2열, 태블릿에서는 3~4열로 자연스럽게 늘어납니다.
/// <c>AdaptiveGrid.FullRow="True"</c> 인 자식은 한 줄 전체를 차지합니다.
/// </summary>
public sealed class AdaptiveGrid : Panel
{
    public static readonly StyledProperty<double> MinItemWidthProperty =
        AvaloniaProperty.Register<AdaptiveGrid, double>(nameof(MinItemWidth), 150);
    public static readonly StyledProperty<int> MaxColumnsProperty =
        AvaloniaProperty.Register<AdaptiveGrid, int>(nameof(MaxColumns), 4);
    public static readonly StyledProperty<double> SpacingProperty =
        AvaloniaProperty.Register<AdaptiveGrid, double>(nameof(Spacing), 12);
    public static readonly AttachedProperty<bool> FullRowProperty =
        AvaloniaProperty.RegisterAttached<AdaptiveGrid, Control, bool>("FullRow");
    public static readonly AttachedProperty<int> ColumnSpanProperty =
        AvaloniaProperty.RegisterAttached<AdaptiveGrid, Control, int>("ColumnSpan", 1);

    static AdaptiveGrid()
    {
        AffectsMeasure<AdaptiveGrid>(MinItemWidthProperty, MaxColumnsProperty, SpacingProperty);
        AffectsParentMeasure<AdaptiveGrid>(FullRowProperty, ColumnSpanProperty);
    }

    public double MinItemWidth { get => GetValue(MinItemWidthProperty); set => SetValue(MinItemWidthProperty, value); }
    public int MaxColumns { get => GetValue(MaxColumnsProperty); set => SetValue(MaxColumnsProperty, value); }
    public double Spacing { get => GetValue(SpacingProperty); set => SetValue(SpacingProperty, value); }
    public static bool GetFullRow(Control c) => c.GetValue(FullRowProperty);
    public static void SetFullRow(Control c, bool v) => c.SetValue(FullRowProperty, v);
    public static int GetColumnSpan(Control c) => c.GetValue(ColumnSpanProperty);
    public static void SetColumnSpan(Control c, int v) => c.SetValue(ColumnSpanProperty, v);

    private int Columns(double width)
    {
        if (double.IsInfinity(width) || width <= 0)
            return 2;
        var cols = (int)((width + Spacing) / (MinItemWidth + Spacing));
        return Math.Clamp(cols, 1, Math.Max(1, MaxColumns));
    }

    private int SpanOf(Control c, int cols) => GetFullRow(c) ? cols : Math.Clamp(GetColumnSpan(c), 1, cols);

    protected override Size MeasureOverride(Size available)
    {
        int cols = Columns(available.Width);
        double colW = double.IsInfinity(available.Width) ? MinItemWidth : (available.Width - Spacing * (cols - 1)) / cols;
        double y = 0, rowH = 0;
        int col = 0;
        foreach (var child in Children)
        {
            if (!child.IsVisible) continue;
            int span = SpanOf(child, cols);
            if (col + span > cols) { y += rowH + Spacing; rowH = 0; col = 0; }
            child.Measure(new Size(colW * span + Spacing * (span - 1), double.PositiveInfinity));
            rowH = Math.Max(rowH, child.DesiredSize.Height);
            col += span;
        }
        var width = double.IsInfinity(available.Width) ? cols * MinItemWidth : available.Width;
        return new Size(width, y + rowH);
    }

    protected override Size ArrangeOverride(Size final)
    {
        int cols = Columns(final.Width);
        double colW = (final.Width - Spacing * (cols - 1)) / cols;
        double y = 0, rowH = 0;
        int col = 0;
        // 1차: 줄 높이를 알아야 하므로 줄 단위로 배치
        var row = new System.Collections.Generic.List<(Control c, int col, int span)>();
        void Flush()
        {
            foreach (var (c, cc, sp) in row)
                c.Arrange(new Rect(cc * (colW + Spacing), y, colW * sp + Spacing * (sp - 1), rowH));
            row.Clear();
        }
        foreach (var child in Children)
        {
            if (!child.IsVisible) continue;
            int span = SpanOf(child, cols);
            if (col + span > cols)
            {
                Flush();
                y += rowH + Spacing; rowH = 0; col = 0;
            }
            row.Add((child, col, span));
            rowH = Math.Max(rowH, child.DesiredSize.Height);
            col += span;
        }
        Flush();
        return final;
    }
}
