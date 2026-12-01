using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using PKHeX.Core;
using PKHeX.Mobile.Services;

namespace PKHeX.Mobile.ViewModels;

/// <summary>박스/파티의 한 칸</summary>
public sealed partial class SlotViewModel(int index) : ViewModelBase
{
    public int Index { get; } = index;
    public string Number => (Index + 1).ToString();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Sprite), nameof(ItemSprite), nameof(IsShiny), nameof(IsEmpty), nameof(ToolTip))]
    private PKM? _entity;

    [ObservableProperty] private bool _isSelected;

    public bool IsEmpty => Entity is null || Entity.Species == 0;
    public Bitmap? Sprite => Entity is { } pk ? SpriteProvider.GetPokemon(pk) : null;
    public Bitmap? ItemSprite => Entity is { Species: not 0 } pk ? SpriteProvider.GetItem(pk.HeldItem, pk.Context) : null;
    public bool IsShiny => Entity is { Species: not 0, IsEgg: false, IsShiny: true };
    public Bitmap? ShinyIcon => SpriteProvider.ShinyStar;

    public string? ToolTip => Entity is { Species: not 0 } pk
        ? $"{GameInfo.Strings.specieslist[pk.Species]} Lv.{pk.CurrentLevel}"
        : null;
}
