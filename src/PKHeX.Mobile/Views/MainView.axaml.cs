using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Platform;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using PKHeX.Mobile.ViewModels;

namespace PKHeX.Mobile.Views;

public partial class MainView : UserControl
{
    /// <summary>이 폭 이상이면 태블릿(2단) 레이아웃</summary>
    public const double WideBreakpoint = 700;

    private MainViewModel? _vm;

    public MainView()
    {
        InitializeComponent();
    }

    private TopLevel? _top;
    private IInsetsManager? _insets;

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _top = TopLevel.GetTopLevel(this);
        if (_vm is not null)
            _vm.Files.Top = _top;
        if (_top is null)
            return;

        // 안드로이드 뒤로 가기: 열린 시트 닫기 → 박스 화면으로 → 그 다음에만 앱 종료
        _top.BackRequested += OnBackRequested;

        // 안드로이드 15+ edge-to-edge: 상태바/내비게이션바 영역만큼 여백
        _insets = _top.InsetsManager;
        if (_insets is not null)
        {
            _insets.DisplayEdgeToEdgePreference = true;
            _insets.SystemBarColor = Color.Parse("#3A2E9C");
            _insets.SafeAreaChanged += (_, _) => ApplyInsets();
            ApplyInsets();
        }
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        if (_top is not null)
            _top.BackRequested -= OnBackRequested;
    }

    private void ApplyInsets()
    {
        var t = _insets?.SafeAreaPadding ?? default;
        HeaderBar.Padding = new Thickness(18 + t.Left, 12 + t.Top, 8 + t.Right, 14);
        BottomNav.Padding = new Thickness(t.Left, 0, t.Right, t.Bottom);
        ContentGrid.Margin = new Thickness(t.Left, 0, t.Right, _vm?.IsWide == true ? t.Bottom : 0);
    }

    private void OnBackRequested(object? sender, RoutedEventArgs e)
    {
        if (_vm is null)
            return;
        if (_vm.IsNewSaveMenuOpen || _vm.IsBackgroundMenuOpen)
        {
            _vm.IsNewSaveMenuOpen = false;
            _vm.IsBackgroundMenuOpen = false;
            e.Handled = true;
        }
        else if (!_vm.IsWide && _vm.Page != AppPage.Box)
        {
            _vm.Page = AppPage.Box;
            e.Handled = true;
        }
    }

    protected override void OnDataContextChanged(System.EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (_vm is not null)
            _vm.PropertyChanged -= OnVmChanged;
        _vm = DataContext as MainViewModel;
        if (_vm is null)
            return;
        _vm.PropertyChanged += OnVmChanged;
        _vm.Files.Top = TopLevel.GetTopLevel(this);
        UpdateLayoutMode();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == BoundsProperty && _vm is not null)
        {
            var wide = Bounds.Width >= WideBreakpoint;
            if (_vm.IsWide != wide)
                _vm.IsWide = wide;
            else if (wide)
                UpdateLayoutMode(); // 회전/창 크기 변경 시 왼쪽 폭 재계산
        }
    }

    private void OnVmChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(MainViewModel.Page) or nameof(MainViewModel.IsWide) or nameof(MainViewModel.IsDexSub) or nameof(MainViewModel.ToolsSub))
            UpdateLayoutMode();
        else if (e.PropertyName is nameof(MainViewModel.BackgroundMode))
            UpdateBackground();
        else if (e.PropertyName is nameof(MainViewModel.CustomBackgroundVersion))
        {
            _customBg = null;
            UpdateBackground();
        }
    }

    private void UpdateLayoutMode()
    {
        if (_vm is null)
            return;
        var cols = ContentGrid.ColumnDefinitions;
        var page = _vm.Page;
        if (_vm.IsWide)
        {
            cols[0].Width = new GridLength(Bounds.Width >= 1200 ? 520 : System.Math.Max(340, Bounds.Width * 0.42));
            cols[1].Width = GridLength.Star;
            BoxPane.IsVisible = true;
            RightPane.IsVisible = true;
            BoxPane.Margin = new Thickness(12, 12, 6, 12);
            RightPane.Margin = new Thickness(6, 12, 12, 12);
            if (page == AppPage.Box)
                page = AppPage.Editor;
        }
        else
        {
            bool box = page == AppPage.Box;
            cols[0].Width = box ? GridLength.Star : new GridLength(0);
            cols[1].Width = box ? new GridLength(0) : GridLength.Star;
            BoxPane.IsVisible = box;
            RightPane.IsVisible = !box;
            BoxPane.Margin = new Thickness(12);
            RightPane.Margin = new Thickness(12);
        }
        ApplyInsets();
        EditorPane.IsVisible = page == AppPage.Editor;
        LivePane.IsVisible = page == AppPage.LiveHex;
        ToolsPane.IsVisible = page == AppPage.Tools && _vm.ToolsSub == 0;
        GiftPane.IsVisible = page == AppPage.Tools && _vm.ToolsSub == 1;
        EncPane.IsVisible = page == AppPage.Tools && _vm.ToolsSub == 2;
        BagPane.IsVisible = page == AppPage.Bag && !_vm.IsDexSub;
        DexPane.IsVisible = page == AppPage.Bag && _vm.IsDexSub;
    }

    private void OnBgScrimPressed(object? sender, PointerPressedEventArgs e)
    {
        if (_vm is not null)
            _vm.IsBackgroundMenuOpen = false;
    }

    // ───────── 배경 이미지 ─────────
    private Avalonia.Media.Imaging.Bitmap? _customBg;

    protected override void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);
        ActualThemeVariantChanged += (_, _) => UpdateBackground();
        UpdateBackground();
    }

    private void UpdateBackground()
    {
        if (_vm is null)
            return;
        switch (_vm.BackgroundMode)
        {
            case 1:
                var dark = ActualThemeVariant == Avalonia.Styling.ThemeVariant.Dark;
                var uri = new System.Uri($"avares://PKHeX.Mobile/Assets/Backgrounds/petal_{(dark ? "dark" : "light")}.jpg");
                using (var st = Avalonia.Platform.AssetLoader.Open(uri))
                    BgImage.Source = new Avalonia.Media.Imaging.Bitmap(st);
                BgImage.IsVisible = true;
                break;
            case 2:
                try
                {
                    if (_customBg is null && System.IO.File.Exists(Services.AppSettings.CustomBackgroundPath))
                    {
                        using var fs = System.IO.File.OpenRead(Services.AppSettings.CustomBackgroundPath);
                        // 큰 사진도 메모리 걱정 없도록 폭 1600 으로 줄여서 읽음
                        _customBg = Avalonia.Media.Imaging.Bitmap.DecodeToWidth(fs, 1600);
                    }
                    BgImage.Source = _customBg;
                    BgImage.IsVisible = _customBg is not null;
                }
                catch (System.Exception)
                {
                    BgImage.IsVisible = false;
                }
                break;
            default:
                BgImage.Source = null;
                BgImage.IsVisible = false;
                break;
        }
    }

    private void OnScrimPressed(object? sender, PointerPressedEventArgs e)
    {
        if (_vm is not null)
            _vm.IsNewSaveMenuOpen = false;
    }
}
