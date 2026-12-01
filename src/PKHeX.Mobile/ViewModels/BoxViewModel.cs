using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PKHeX.Core;

namespace PKHeX.Mobile.ViewModels;

/// <summary>박스 화면: 박스 전환, 슬롯 선택, 편집기 ↔ 슬롯 주고받기</summary>
public sealed partial class BoxViewModel(MainViewModel main) : ViewModelBase
{
    public ObservableCollection<SlotViewModel> Slots { get; } = [];
    public ObservableCollection<string> BoxNames { get; } = [];

    [ObservableProperty] private int _currentBox;
    [ObservableProperty] private bool _showParty;
    [ObservableProperty] private SlotViewModel? _selected;
    [ObservableProperty] private string _boxSummary = "";

    /// <summary>옮기기 모드: 선택한 칸을 다음에 탭한 칸과 맞바꿈 (모바일용 드래그 대체)</summary>
    [ObservableProperty] private bool _moveMode;

    public bool HasSelection => Selected is not null;
    public int Columns => ShowParty ? 3 : main.Sav is SAV7b && !ShowParty ? 6 : 6;

    partial void OnSelectedChanged(SlotViewModel? value) => OnPropertyChanged(nameof(HasSelection));

    partial void OnCurrentBoxChanged(int value)
    {
        if (value < 0) return;
        main.OnBoxChanged(value);
        Refresh();
    }

    partial void OnShowPartyChanged(bool value)
    {
        OnPropertyChanged(nameof(Columns));
        Refresh();
    }

    public void Reload()
    {
        BoxNames.Clear();
        if (main.Sav is { } sav && sav.HasBox)
        {
            for (int i = 0; i < sav.BoxCount; i++)
                BoxNames.Add(GetBoxName(sav, i));
        }
        if (CurrentBox >= BoxNames.Count)
            CurrentBox = 0;
        OnPropertyChanged(nameof(CurrentBox));
        Refresh();
    }

    private static string GetBoxName(SaveFile sav, int box)
    {
        try
        {
            if (sav is IBoxDetailNameRead n)
            {
                var name = n.GetBoxName(box);
                if (!string.IsNullOrWhiteSpace(name))
                    return $"{box + 1}. {name}";
            }
        }
        catch (Exception) { /* 일부 세이브는 박스 이름이 없음 */ }
        return $"박스 {box + 1}";
    }

    public void Refresh()
    {
        var sav = main.Sav;
        int count = sav is null ? 30 : ShowParty ? 6 : sav.BoxSlotCount;
        int keep = Selected?.Index ?? -1;
        if (Slots.Count != count)
        {
            Slots.Clear();
            for (int i = 0; i < count; i++)
                Slots.Add(new SlotViewModel(i));
        }
        int filled = 0;
        foreach (var s in Slots)
        {
            s.Entity = sav is null ? null : GetSlot(sav, s.Index);
            if (!s.IsEmpty) filled++;
            s.IsSelected = s.Index == keep;
        }
        Selected = keep >= 0 && keep < Slots.Count ? Slots[keep] : null;
        BoxSummary = sav is null ? "" : $"{filled} / {count}";
    }

    private PKM? GetSlot(SaveFile sav, int slot)
    {
        try
        {
            if (ShowParty)
                return slot < sav.PartyCount ? sav.GetPartySlotAtIndex(slot) : null;
            return sav.HasBox ? sav.GetBoxSlotAtIndex(CurrentBox, slot) : null;
        }
        catch (Exception)
        {
            return null;
        }
    }

    [RelayCommand]
    private void PrevBox()
    {
        if (BoxNames.Count == 0) return;
        CurrentBox = (CurrentBox + BoxNames.Count - 1) % BoxNames.Count;
    }

    [RelayCommand]
    private void NextBox()
    {
        if (BoxNames.Count == 0) return;
        CurrentBox = (CurrentBox + 1) % BoxNames.Count;
    }

    [RelayCommand]
    private void Tap(SlotViewModel slot)
    {
        if (MoveMode && Selected is { } from && from != slot && main.Sav is { } msav)
        {
            Swap(msav, from.Index, slot.Index);
            MoveMode = false;
        }
        if (Selected is { } old) old.IsSelected = false;
        Selected = slot;
        slot.IsSelected = true;
        // 탭하면 바로 편집기로 불러오기 (PC판의 '보기'와 동일)
        if (!slot.IsEmpty)
            main.Editor.Load(slot.Entity!);
        else if (main.Sav is { } sav)
            main.Editor.Load(sav.BlankPKM);
    }

    [RelayCommand]
    private void ToggleMove()
    {
        if (Selected is null)
        {
            main.Toast("먼저 옮길 칸을 선택해 주세요.");
            return;
        }
        MoveMode = !MoveMode;
        if (MoveMode)
            main.Toast("바꿀 칸을 탭하세요.");
    }

    private static readonly EntityImportSettings Raw = EntityImportSettings.FromFlags(default);

    private void Swap(SaveFile sav, int a, int b)
    {
        try
        {
            if (ShowParty)
            {
                if (a >= sav.PartyCount || b >= sav.PartyCount) return;
                var pa = sav.GetPartySlotAtIndex(a);
                var pb = sav.GetPartySlotAtIndex(b);
                sav.SetPartySlotAtIndex(pb, a, Raw);
                sav.SetPartySlotAtIndex(pa, b, Raw);
            }
            else
            {
                var pa = sav.GetBoxSlotAtIndex(CurrentBox, a);
                var pb = sav.GetBoxSlotAtIndex(CurrentBox, b);
                sav.SetBoxSlotAtIndex(pb, CurrentBox, a, Raw);
                sav.SetBoxSlotAtIndex(pa, CurrentBox, b, Raw);
            }
            main.MarkDirty();
            Refresh();
            main.Toast($"{a + 1}번 ↔ {b + 1}번 칸을 바꿨어요.");
        }
        catch (Exception ex)
        {
            main.Toast("옮기기 실패: " + ex.Message, true);
        }
    }

    [RelayCommand]
    private void OpenInEditor(SlotViewModel? slot)
    {
        if (slot is not null) Tap(slot);
        main.ShowEditor();
    }

    /// <summary>편집 중인 포켓몬을 선택한 칸에 저장</summary>
    [RelayCommand]
    private void WriteEditor()
    {
        if (main.Sav is not { } sav || Selected is not { } slot)
            return;
        var pk = main.Editor.Export();
        if (pk.Species == 0)
        {
            main.Toast("빈 포켓몬은 저장할 수 없어요.", true);
            return;
        }
        try
        {
            if (ShowParty)
            {
                int index = Math.Min(slot.Index, sav.PartyCount);
                sav.SetPartySlotAtIndex(pk, index);
            }
            else
            {
                sav.SetBoxSlotAtIndex(pk, CurrentBox, slot.Index);
            }
            main.MarkDirty();
            Refresh();
            main.Toast($"{slot.Index + 1}번 칸에 저장했어요.");
        }
        catch (Exception ex)
        {
            main.Toast("저장 실패: " + ex.Message, true);
        }
    }

    [RelayCommand]
    private void DeleteSelected()
    {
        if (main.Sav is not { } sav || Selected is not { IsEmpty: false } slot)
            return;
        if (ShowParty)
        {
            if (sav.PartyCount <= 1)
            {
                main.Toast("파티에는 최소 1마리가 있어야 해요.", true);
                return;
            }
            sav.DeletePartySlot(slot.Index);
        }
        else
        {
            sav.SetBoxSlotAtIndex(sav.BlankPKM, CurrentBox, slot.Index);
        }
        main.MarkDirty();
        Refresh();
    }

    public IEnumerable<PKM> CurrentEntities => Slots.Where(s => !s.IsEmpty).Select(s => s.Entity!);
}
