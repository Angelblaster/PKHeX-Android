using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Interactivity;
using Avalonia.Media.Imaging;
using PKHeX.Core;
using PKHeX.Mobile.Services;

namespace PKHeX.Mobile.Controls;

/// <summary>목록에서 고를 때 줄마다 붙일 그림</summary>
public enum PickerIcon { None, Species, Item, Ball }

public sealed record PickerRequest(string Title, IReadOnlyList<ComboItem> Items, ComboItem? Current, PickerIcon Icon);

/// <summary>
/// 긴 목록(포켓몬·기술·아이템·장소…)은 드롭다운 대신 검색 시트로 골라요.
/// 시트는 셸(MainViewModel)이 띄우고, 여기서는 요청만 넘겨요.
/// </summary>
public static class PickerService
{
    public static Func<PickerRequest, Task<ComboItem?>>? Handler { get; set; }

    /// <summary>아이템 그림을 찾을 때 쓸 세대(세이브를 열면 바뀜)</summary>
    public static EntityContext Context { get; set; } = EntityContext.Gen9;

    public static Task<ComboItem?> PickAsync(PickerRequest request)
        => Handler?.Invoke(request) ?? Task.FromResult<ComboItem?>(null);

    public static Bitmap? GetIcon(PickerIcon mode, int value)
    {
        if (value <= 0)
            return null;
        return mode switch
        {
            PickerIcon.Species => SpriteProvider.GetPokemon((ushort)value, 0, 0, 0, false, Context),
            PickerIcon.Item => SpriteProvider.GetItem(value, Context),
            PickerIcon.Ball => SpriteProvider.GetBall((byte)value),
            _ => null,
        };
    }
}

/// <summary>
/// 이름표 + 지금 값 + ▾ 모양의 고르기 칸. 누르면 검색 시트가 열려요.
/// </summary>
public sealed class PickerField : TemplatedControl
{
    public static readonly StyledProperty<string?> LabelProperty =
        AvaloniaProperty.Register<PickerField, string?>(nameof(Label));

    public static readonly StyledProperty<string?> SheetTitleProperty =
        AvaloniaProperty.Register<PickerField, string?>(nameof(SheetTitle));

    public static readonly StyledProperty<IReadOnlyList<ComboItem>?> ItemsProperty =
        AvaloniaProperty.Register<PickerField, IReadOnlyList<ComboItem>?>(nameof(Items));

    public static readonly StyledProperty<ComboItem?> SelectedItemProperty =
        AvaloniaProperty.Register<PickerField, ComboItem?>(nameof(SelectedItem), defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<PickerIcon> IconProperty =
        AvaloniaProperty.Register<PickerField, PickerIcon>(nameof(Icon));

    public static readonly StyledProperty<string> PlaceholderProperty =
        AvaloniaProperty.Register<PickerField, string>(nameof(Placeholder), "고르기");

    public static readonly DirectProperty<PickerField, string> DisplayTextProperty =
        AvaloniaProperty.RegisterDirect<PickerField, string>(nameof(DisplayText), o => o.DisplayText);

    public static readonly DirectProperty<PickerField, Bitmap?> DisplayIconProperty =
        AvaloniaProperty.RegisterDirect<PickerField, Bitmap?>(nameof(DisplayIcon), o => o.DisplayIcon);

    public static readonly DirectProperty<PickerField, bool> HasValueProperty =
        AvaloniaProperty.RegisterDirect<PickerField, bool>(nameof(HasValue), o => o.HasValue);

    private string _displayText = "";
    private Bitmap? _displayIcon;
    private bool _hasValue;
    private Button? _button;

    public string? Label { get => GetValue(LabelProperty); set => SetValue(LabelProperty, value); }
    public string? SheetTitle { get => GetValue(SheetTitleProperty); set => SetValue(SheetTitleProperty, value); }
    public IReadOnlyList<ComboItem>? Items { get => GetValue(ItemsProperty); set => SetValue(ItemsProperty, value); }
    public ComboItem? SelectedItem { get => GetValue(SelectedItemProperty); set => SetValue(SelectedItemProperty, value); }
    public PickerIcon Icon { get => GetValue(IconProperty); set => SetValue(IconProperty, value); }
    public string Placeholder { get => GetValue(PlaceholderProperty); set => SetValue(PlaceholderProperty, value); }

    public string DisplayText { get => _displayText; private set => SetAndRaise(DisplayTextProperty, ref _displayText, value); }
    public Bitmap? DisplayIcon { get => _displayIcon; private set => SetAndRaise(DisplayIconProperty, ref _displayIcon, value); }
    public bool HasValue { get => _hasValue; private set => SetAndRaise(HasValueProperty, ref _hasValue, value); }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == SelectedItemProperty || change.Property == IconProperty || change.Property == PlaceholderProperty)
            UpdateDisplay();
    }

    private void UpdateDisplay()
    {
        var item = SelectedItem;
        HasValue = item is not null;
        DisplayText = item?.Text is { Length: > 0 } t ? t : Placeholder;
        DisplayIcon = item is null ? null : PickerService.GetIcon(Icon, item.Value);
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        if (_button is not null)
            _button.Click -= OnClick;
        _button = e.NameScope.Find<Button>("PART_Button");
        if (_button is not null)
            _button.Click += OnClick;
        UpdateDisplay();
    }

    private async void OnClick(object? sender, RoutedEventArgs e)
    {
        if (Items is not { Count: > 0 } items)
            return;
        var title = SheetTitle ?? Label ?? "고르기";
        var picked = await PickerService.PickAsync(new PickerRequest(title, items, SelectedItem, Icon));
        if (picked is not null)
            SetCurrentValue(SelectedItemProperty, picked);
    }
}
