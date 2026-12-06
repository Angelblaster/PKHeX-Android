using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Styling;
using PKHeX.Mobile.ViewModels;

namespace PKHeX.Mobile.Views;

/// <summary>
/// 셸: 화면 크기에 따라 배치(폰 / 가로 2단 / 세로 2단)를 바꾸고, 상태 표시줄·내비게이션 바 영역(안전 영역)을 직접 비워요.
/// 안드로이드 뒤로 가기는 시트 → 모드 → 편집기 → 박스 순으로 닫아요.
/// </summary>
public partial class MainView : UserControl
{
    private Thickness _safe;
    private TopLevel? _top;

    public MainView()
    {
        InitializeComponent();
        SizeChanged += (_, _) => ApplyLayout();
        ActualThemeVariantChanged += (_, _) => UpdateSystemBars();
    }

    private MainViewModel? Vm => DataContext as MainViewModel;

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (Vm is { } vm)
        {
            vm.ApplyTheme();
            vm.PropertyChanged += (_, a) =>
            {
                if (a.PropertyName is nameof(MainViewModel.IsEditorOpen) or nameof(MainViewModel.Layout))
                    ApplyInsets();
            };
        }
        ApplyLayout();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _top = TopLevel.GetTopLevel(this);
        if (_top is null)
            return;
        if (Vm is { } vm)
            vm.Files.Top = _top;
        _top.BackRequested += OnBackRequested;
        if (_top.InsetsManager is { } im)
        {
            im.DisplayEdgeToEdgePreference = true;
            _safe = im.SafeAreaPadding;
            im.SafeAreaChanged += (_, a) =>
            {
                _safe = a.SafeAreaPadding;
                ApplyInsets();
            };
        }
        UpdateSystemBars();
        ApplyLayout();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        if (_top is not null)
            _top.BackRequested -= OnBackRequested;
        base.OnDetachedFromVisualTree(e);
    }

    private void OnBackRequested(object? sender, RoutedEventArgs e)
    {
        if (Vm?.GoBack() == true)
            e.Handled = true;
    }

    /// <summary>상태 표시줄 색: 바탕색과 같게 (밝은 테마면 어두운 아이콘)</summary>
    private void UpdateSystemBars()
    {
        if (_top is null)
            return;
        var key = "BgColor";
        if (this.TryFindResource(key, ActualThemeVariant, out var v) && v is Color c)
            TopLevel.SetSystemBarColor(this, new SolidColorBrush(c));
    }

    private void ApplyLayout()
    {
        var size = Bounds.Size;
        if (size.Width <= 0 || Vm is not { } vm)
            return;

        var mode = size.Width >= 1000 && size.Height >= 600 ? LayoutMode.Columns
            : size.Width >= 700 && size.Height >= 900 ? LayoutMode.Rows
            : LayoutMode.Phone;
        vm.Layout = mode;

        var cols = Frame.ColumnDefinitions;
        var rows = Frame.RowDefinitions;
        switch (mode)
        {
            case LayoutMode.Columns:
            {
                double editorW = Math.Clamp(size.Width * 0.44, 460, 680);
                cols[0].Width = GridLength.Auto;
                cols[1].Width = new GridLength(1, GridUnitType.Star);
                cols[2].Width = new GridLength(editorW);
                rows[0].Height = GridLength.Auto;
                rows[1].Height = new GridLength(1, GridUnitType.Star);
                rows[2].Height = new GridLength(0);
                Place(AppBar, 0, 1, 1, 1);
                Place(SpaceHost, 1, 1, 2, 1);
                Place(EditorHost, 0, 2, 3, 1);
                EditorHost.BorderThickness = new Thickness(1, 0, 0, 0);
                break;
            }
            case LayoutMode.Rows:
            {
                cols[0].Width = GridLength.Auto;
                cols[1].Width = new GridLength(1, GridUnitType.Star);
                cols[2].Width = new GridLength(0);
                rows[0].Height = GridLength.Auto;
                rows[1].Height = new GridLength(5, GridUnitType.Star);
                rows[2].Height = new GridLength(6, GridUnitType.Star);
                Place(AppBar, 0, 1, 1, 1);
                Place(SpaceHost, 1, 1, 1, 1);
                Place(EditorHost, 2, 1, 1, 1);
                EditorHost.BorderThickness = new Thickness(0, 1, 0, 0);
                break;
            }
            default:
            {
                cols[0].Width = GridLength.Auto;
                cols[1].Width = new GridLength(1, GridUnitType.Star);
                cols[2].Width = GridLength.Auto;
                rows[0].Height = GridLength.Auto;
                rows[1].Height = new GridLength(1, GridUnitType.Star);
                rows[2].Height = GridLength.Auto;
                Place(AppBar, 0, 0, 1, 3);
                Place(SpaceHost, 1, 0, 1, 3);
                Place(EditorHost, 0, 0, 3, 3);
                EditorHost.BorderThickness = new Thickness(0);
                break;
            }
        }
        ApplyInsets();
    }

    private static void Place(Control c, int row, int col, int rowSpan, int colSpan)
    {
        Grid.SetRow(c, row);
        Grid.SetColumn(c, col);
        Grid.SetRowSpan(c, rowSpan);
        Grid.SetColumnSpan(c, colSpan);
    }

    /// <summary>상태 표시줄·내비게이션 바·카메라 구멍 자리를 비워요. 바탕색은 그 아래까지 깔려요(가장자리까지 그리기).</summary>
    private void ApplyInsets()
    {
        if (Vm is not { } vm)
            return;
        var s = _safe;
        Frame.Margin = new Thickness(0);
        Rail.Padding = new Thickness(s.Left, s.Top, 0, s.Bottom);
        AppBar.Padding = new Thickness(vm.IsPhone ? s.Left : 0, s.Top, s.Right, 0);
        Dock.Padding = new Thickness(s.Left, 0, s.Right, s.Bottom);
        switch (vm.Layout)
        {
            case LayoutMode.Columns:
                SpaceHost.Margin = new Thickness(0, 0, 0, s.Bottom);
                EditorHost.Padding = new Thickness(0, s.Top, s.Right, s.Bottom);
                break;
            case LayoutMode.Rows:
                SpaceHost.Margin = new Thickness(0);
                EditorHost.Padding = new Thickness(0, 0, s.Right, s.Bottom);
                break;
            default:
                SpaceHost.Margin = new Thickness(s.Left, 0, s.Right, 0);
                EditorHost.Padding = new Thickness(s.Left, s.Top, s.Right, s.Bottom);
                break;
        }
        BusyStrip.Margin = new Thickness(0, s.Top, 0, 0);
        double dockH = vm.ShowDock ? 62 + 12 : 12;
        double editorBar = vm.IsPhone && vm.IsEditorOpen ? 74 : 0;
        ToastHost.Margin = new Thickness(16, 0, 16, s.Bottom + Math.Max(dockH, editorBar) + 12);
        OverlayHost.SafeArea = s;
    }
}
