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
    [NotifyPropertyChangedFor(nameof(Sprite), nameof(ItemSprite), nameof(HasItem), nameof(IsShiny), nameof(IsEmpty), nameof(IsFilled),
        nameof(Name), nameof(LevelText), nameof(IsEgg))]
    private PKM? _entity;

    /// <summary>지금 고른 칸</summary>
    [ObservableProperty] private bool _isSelected;

    /// <summary>손에 든 포켓몬을 꺼내 온 칸</summary>
    [ObservableProperty] private bool _isOrigin;

    /// <summary>적법성 검사 결과 부적법 (검사 전이거나 적법이면 false)</summary>
    [ObservableProperty] private bool _isIllegal;

    /// <summary>옮기기를 시작한 칸</summary>
    [ObservableProperty] private bool _isMoveSource;

    public bool IsEmpty => Entity is null || Entity.Species == 0;
    public bool IsFilled => !IsEmpty;
    public bool IsEgg => Entity is { Species: not 0, IsEgg: true };
    public Bitmap? Sprite => Entity is { } pk ? SpriteProvider.GetPokemon(pk) : null;
    public Bitmap? ItemSprite => Entity is { Species: not 0, HeldItem: > 0 } pk ? SpriteProvider.GetItem(pk.HeldItem, pk.Context) : null;
    public bool HasItem => ItemSprite is not null;
    public bool IsShiny => Entity is { Species: not 0, IsEgg: false, IsShiny: true };

    public string Name => Entity is { Species: not 0 } pk
        ? (pk.IsEgg ? "알" : pk.IsNicknamed ? pk.Nickname : GameInfo.Strings.specieslist[pk.Species])
        : "";

    public string LevelText => Entity is { Species: not 0, IsEgg: false } pk ? $"Lv.{pk.CurrentLevel}" : "";
}
