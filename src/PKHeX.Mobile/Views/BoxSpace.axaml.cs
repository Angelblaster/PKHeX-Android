using System;
using Avalonia;
using Avalonia.Controls;
using PKHeX.Mobile.Controls;
using PKHeX.Mobile.ViewModels;

namespace PKHeX.Mobile.Views;

public partial class BoxSpace : UserControl
{
    public BoxSpace()
    {
        InitializeComponent();
        SizeChanged += (_, _) => FitCells();
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (DataContext is MainViewModel vm)
        {
            vm.Box.PropertyChanged += (_, a) =>
            {
                if (a.PropertyName is nameof(BoxViewModel.Columns) or nameof(BoxViewModel.ShowParty))
                    FitCells();
            };
            vm.PropertyChanged += (_, a) =>
            {
                if (a.PropertyName == nameof(MainViewModel.Layout))
                    FitCells();
            };
            vm.Box.Slots.CollectionChanged += (_, _) => FitCells();
        }
    }

    /// <summary>
    /// 칸 크기: 폭으로 정해지지만, 세로가 짧은 배치(태블릿 세로 2단·가로 화면)에서는
    /// 위 머리·아래 고른 칸 판이 다 보이게 높이에 맞춰 줄여요.
    /// </summary>
    private void FitCells()
    {
        if (SlotList.ItemsPanelRoot is not SlotGrid grid || DataContext is not MainViewModel vm)
            return;
        // 폰은 위아래로 넘겨 볼 수 있으니 폭에 맞추고, 태블릿 2단 배치만 높이에 맞춰 줄여요
        if (!vm.IsWide)
        {
            grid.MaxCellSize = 112;
            return;
        }
        double h = Bounds.Height;
        if (h <= 0)
            return;
        int cols = Math.Max(1, vm.Box.Columns);
        int rows = Math.Max(1, (int)Math.Ceiling(vm.Box.Slots.Count / (double)cols));
        const double reserved = 52 + 52 + 12 + 150 + 16; // 위 줄 + 박스 머리 + 여백 + 고른 칸 판
        double byHeight = (h - reserved - ((rows - 1) * grid.Spacing)) / rows;
        grid.MaxCellSize = Math.Clamp(byHeight, 34, 112);
    }
}
