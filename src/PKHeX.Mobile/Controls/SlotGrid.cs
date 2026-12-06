using System;
using Avalonia;
using Avalonia.Controls;

namespace PKHeX.Mobile.Controls;

/// <summary>
/// 박스 칸 격자: 폭을 열 수로 나눠 정사각형(또는 지정 비율) 칸으로 놓아요.
/// 폴드 접힘 화면에서도, 태블릿에서도 칸이 찌그러지지 않아요. <see cref="MaxCellSize"/> 로 너무 커지지 않게 막아요.
/// </summary>
public sealed class SlotGrid : Panel
{
    public static readonly StyledProperty<int> ColumnsProperty =
        AvaloniaProperty.Register<SlotGrid, int>(nameof(Columns), 6);

    public static readonly StyledProperty<double> SpacingProperty =
        AvaloniaProperty.Register<SlotGrid, double>(nameof(Spacing), 6);

    public static readonly StyledProperty<double> CellRatioProperty =
        AvaloniaProperty.Register<SlotGrid, double>(nameof(CellRatio), 1.0);

    public static readonly StyledProperty<double> MaxCellSizeProperty =
        AvaloniaProperty.Register<SlotGrid, double>(nameof(MaxCellSize), 120);

    static SlotGrid() => AffectsMeasure<SlotGrid>(ColumnsProperty, SpacingProperty, CellRatioProperty, MaxCellSizeProperty);

    public int Columns { get => GetValue(ColumnsProperty); set => SetValue(ColumnsProperty, value); }
    public double Spacing { get => GetValue(SpacingProperty); set => SetValue(SpacingProperty, value); }

    /// <summary>칸 높이 / 폭</summary>
    public double CellRatio { get => GetValue(CellRatioProperty); set => SetValue(CellRatioProperty, value); }
    public double MaxCellSize { get => GetValue(MaxCellSizeProperty); set => SetValue(MaxCellSizeProperty, value); }

    private (double W, double H, int Cols, int Rows) Cell(double width, double height)
    {
        int cols = Math.Max(1, Columns);
        int count = 0;
        foreach (var c in Children)
            if (c.IsVisible) count++;
        int rows = Math.Max(1, (int)Math.Ceiling(count / (double)cols));
        double w = double.IsInfinity(width) ? 56 : (width - ((cols - 1) * Spacing)) / cols;
        // 높이가 정해져 있으면(태블릿 세로 2단 등) 그 안에 다 들어가게 칸을 줄여요
        if (!double.IsInfinity(height) && height > 0)
            w = Math.Min(w, (height - ((rows - 1) * Spacing)) / rows / Math.Max(0.1, CellRatio));
        w = Math.Max(8, Math.Min(w, MaxCellSize));
        return (w, w * CellRatio, cols, rows);
    }

    private double _lastHeight = double.PositiveInfinity;

    protected override Size MeasureOverride(Size availableSize)
    {
        _lastHeight = availableSize.Height;
        var (w, h, cols, rows) = Cell(availableSize.Width, availableSize.Height);
        foreach (var c in Children)
            c.Measure(new Size(w, h));
        return new Size((cols * w) + ((cols - 1) * Spacing), (rows * h) + ((rows - 1) * Spacing));
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var (w, h, cols, _) = Cell(finalSize.Width, _lastHeight);
        double total = (cols * w) + ((cols - 1) * Spacing);
        double x0 = Math.Max(0, (finalSize.Width - total) / 2);
        int i = 0;
        foreach (var c in Children)
        {
            if (!c.IsVisible)
                continue;
            int r = i / cols, col = i % cols;
            c.Arrange(new Rect(x0 + (col * (w + Spacing)), r * (h + Spacing), w, h));
            i++;
        }
        return finalSize;
    }
}
