using Avalonia;
using Avalonia.Controls;

namespace PKHeX.Mobile.Controls;

/// <summary>
/// 스타일로 Grid 열 구성을 바꿀 수 있게 해주는 첨부 속성
/// (Grid.ColumnDefinitions 는 스타일로 못 바꿔서, 좁은 폰용 배치에 씀).
/// </summary>
public sealed class GridLayout : AvaloniaObject
{
    public static readonly AttachedProperty<string?> ColumnsProperty =
        AvaloniaProperty.RegisterAttached<GridLayout, Grid, string?>("Columns");

    static GridLayout()
    {
        ColumnsProperty.Changed.AddClassHandler<Grid>((g, e) =>
        {
            if (e.NewValue is string s && s.Length > 0)
                g.ColumnDefinitions = ColumnDefinitions.Parse(s);
        });
    }

    public static string? GetColumns(Grid g) => g.GetValue(ColumnsProperty);
    public static void SetColumns(Grid g, string? v) => g.SetValue(ColumnsProperty, v);
}
