using System;
using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;
using PKHeX.Mobile.ViewModels;

namespace PKHeX.Mobile.Views;

/// <summary>시트·확인 창. 폰은 아래에서 올라오고, 태블릿은 가운데에 떠요.</summary>
public partial class Overlays : UserControl
{
    public static readonly StyledProperty<Thickness> SafeAreaProperty =
        AvaloniaProperty.Register<Overlays, Thickness>(nameof(SafeArea));

    public Thickness SafeArea { get => GetValue(SafeAreaProperty); set => SetValue(SafeAreaProperty, value); }

    public Overlays()
    {
        InitializeComponent();
        SizeChanged += (_, _) => Fit();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == SafeAreaProperty)
            Fit();
    }

    private MainViewModel? _vm;

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (_vm is not null)
        {
            _vm.Picker.PropertyChanged -= OnPickerChanged;
            _vm.PropertyChanged -= OnMainChanged;
        }
        _vm = DataContext as MainViewModel;
        if (_vm is not null)
        {
            _vm.Picker.PropertyChanged += OnPickerChanged;
            _vm.PropertyChanged += OnMainChanged;
        }
        Fit();
    }

    private void OnMainChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainViewModel.Layout))
            Fit();
    }

    private void OnPickerChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (_vm is null || e.PropertyName != nameof(PickerViewModel.IsOpen) || !_vm.Picker.IsOpen)
            return;
        Dispatcher.UIThread.Post(() =>
        {
            if (_vm.Picker.CurrentRow is { } row)
                PickerList.ScrollIntoView(row);
            else if (_vm.Picker.Rows.Count > 0)
                PickerList.ScrollIntoView(_vm.Picker.Rows[0]);
            // 긴 목록(포켓몬·기술·아이템)은 바로 검색할 수 있게 입력칸에 커서
            if (_vm.Picker.Rows.Count > 40)
                PickerSearch.Focus();
        }, DispatcherPriority.Background);
    }

    /// <summary>시트 높이와 안전 영역</summary>
    private void Fit()
    {
        var h = Bounds.Height;
        if (h <= 0)
            return;
        var s = SafeArea;
        bool wide = _vm?.IsWide == true;
        if (wide)
        {
            ActionCard.MaxHeight = Math.Max(0, Math.Min(h * 0.8, 720));
            PickerCard.Height = Math.Max(0, Math.Min(h * 0.82, 760));
            ActionCard.Padding = PickerCard.Padding = new Thickness(0, 4, 0, 4);
            ActionCard.Margin = PickerCard.Margin = new Thickness(0);
        }
        else
        {
            // 안드로이드는 처음 배치 때 높이를 아주 작게 주기도 해요 → 음수면 예외로 앱이 꺼지니 0 아래로 내려가지 않게
            ActionCard.MaxHeight = Math.Max(0, h * 0.86 - s.Top);
            PickerCard.Height = Math.Max(0, h - s.Top - 28);
            ActionCard.Padding = PickerCard.Padding = new Thickness(s.Left, 0, s.Right, s.Bottom);
            ActionCard.Margin = PickerCard.Margin = new Thickness(0);
        }
    }
}
