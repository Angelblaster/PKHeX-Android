using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace PKHeX.Mobile.Controls;

/// <summary>
/// 입력칸을 폭에 맞춰 1~N 열로 흘려 놓는 패널.
/// 폴드 접힘 화면(약 320dp)에서는 한 줄에 하나, 태블릿에서는 두세 칸씩 자동으로 나란히 놓여요.
/// <c>FlowGrid.Full="True"</c> 인 칸은 언제나 한 줄을 통째로 차지해요.
/// </summary>
public sealed class FlowGrid : Panel
{
    public static readonly StyledProperty<double> MinColumnWidthProperty =
        AvaloniaProperty.Register<FlowGrid, double>(nameof(MinColumnWidth), 230);

    public static readonly StyledProperty<int> MaxColumnsProperty =
        AvaloniaProperty.Register<FlowGrid, int>(nameof(MaxColumns), 3);

    public static readonly StyledProperty<double> ColumnSpacingProperty =
        AvaloniaProperty.Register<FlowGrid, double>(nameof(ColumnSpacing), 12);

    public static readonly StyledProperty<double> RowSpacingProperty =
        AvaloniaProperty.Register<FlowGrid, double>(nameof(RowSpacing), 14);

    public static readonly AttachedProperty<bool> FullProperty =
        AvaloniaProperty.RegisterAttached<FlowGrid, Control, bool>("Full");

    static FlowGrid()
    {
        AffectsMeasure<FlowGrid>(MinColumnWidthProperty, MaxColumnsProperty, ColumnSpacingProperty, RowSpacingProperty);
        AffectsParentMeasure<FlowGrid>(FullProperty);
    }

    public double MinColumnWidth { get => GetValue(MinColumnWidthProperty); set => SetValue(MinColumnWidthProperty, value); }
    public int MaxColumns { get => GetValue(MaxColumnsProperty); set => SetValue(MaxColumnsProperty, value); }
    public double ColumnSpacing { get => GetValue(ColumnSpacingProperty); set => SetValue(ColumnSpacingProperty, value); }
    public double RowSpacing { get => GetValue(RowSpacingProperty); set => SetValue(RowSpacingProperty, value); }

    public static bool GetFull(Control c) => c.GetValue(FullProperty);
    public static void SetFull(Control c, bool v) => c.SetValue(FullProperty, v);

    private int Columns(double width)
    {
        if (double.IsInfinity(width) || width <= 0)
            return 1;
        var n = (int)Math.Floor((width + ColumnSpacing) / (MinColumnWidth + ColumnSpacing));
        return Math.Clamp(n, 1, Math.Max(1, MaxColumns));
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var width = availableSize.Width;
        int cols = Columns(width);
        double colW = double.IsInfinity(width) ? MinColumnWidth : (width - ((cols - 1) * ColumnSpacing)) / cols;
        double fullW = double.IsInfinity(width) ? MinColumnWidth : width;

        double y = 0, rowH = 0, maxW = 0;
        int col = 0;
        bool any = false;
        foreach (var child in Children)
        {
            if (!child.IsVisible)
                continue;
            bool full = GetFull(child) || cols == 1;
            if (full && col > 0)
            {
                y += rowH + RowSpacing;
                rowH = 0;
                col = 0;
            }
            child.Measure(new Size(full ? fullW : colW, double.PositiveInfinity));
            var h = child.DesiredSize.Height;
            if (!any) any = true;
            if (full)
            {
                rowH = h;
                maxW = Math.Max(maxW, child.DesiredSize.Width);
                y += rowH + RowSpacing;
                rowH = 0;
                col = 0;
                continue;
            }
            rowH = Math.Max(rowH, h);
            maxW = Math.Max(maxW, (col + 1) * (colW + ColumnSpacing));
            if (++col >= cols)
            {
                y += rowH + RowSpacing;
                rowH = 0;
                col = 0;
            }
        }
        if (col > 0)
            y += rowH + RowSpacing;
        if (any)
            y -= RowSpacing;
        return new Size(double.IsInfinity(width) ? maxW : width, Math.Max(0, y));
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var width = finalSize.Width;
        int cols = Columns(width);
        double colW = (width - ((cols - 1) * ColumnSpacing)) / cols;

        double y = 0, rowH = 0;
        int col = 0;
        // 한 줄에 놓인 칸들의 높이를 맞추려고 줄 단위로 두 번 돌지 않고, 칸마다 자기 높이로 놓아요(위쪽 정렬).
        foreach (var child in Children)
        {
            if (!child.IsVisible)
                continue;
            bool full = GetFull(child) || cols == 1;
            if (full && col > 0)
            {
                y += rowH + RowSpacing;
                rowH = 0;
                col = 0;
            }
            var h = child.DesiredSize.Height;
            if (full)
            {
                child.Arrange(new Rect(0, y, width, h));
                y += h + RowSpacing;
                continue;
            }
            child.Arrange(new Rect(col * (colW + ColumnSpacing), y, colW, h));
            rowH = Math.Max(rowH, h);
            if (++col >= cols)
            {
                y += rowH + RowSpacing;
                rowH = 0;
                col = 0;
            }
        }
        return finalSize;
    }
}
