using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PKHeX.Core;
using PKHeX.Mobile.Services;

namespace PKHeX.Mobile.ViewModels;

/// <summary>박스·파티의 칸 위치. 파티는 Box = -1.</summary>
public sealed record SlotRef(bool Party, int Box, int Slot)
{
    public string Describe() => Party ? $"파티 {Slot + 1}번째" : $"{Box + 1}번 박스 {Slot + 1}번 칸";
}

/// <summary>
/// 박스 공간: 칸을 누르면 그 포켓몬을 '손에 들고'(편집기로 불러오고), 한 번 더 누르면 편집기를 열어요.
/// 놓기 모드에서는 누른 칸에 손에 든 포켓몬을 놓고, 옮기기 모드에서는 두 칸을 맞바꿔요(다른 박스끼리도).
/// </summary>
public sealed partial class BoxViewModel(MainViewModel main) : ViewModelBase
{
    public ObservableCollection<SlotViewModel> Slots { get; } = [];
    public ObservableCollection<string> BoxNames { get; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(BoxTitle), nameof(BoxSubtitle), nameof(BoxNumber))]
    private int _currentBox;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsBoxView), nameof(Columns), nameof(BoxTitle), nameof(BoxSubtitle))]
    private bool _showParty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelection), nameof(SelectedTitle), nameof(SelectedDetail), nameof(SelectedSprite),
        nameof(SelectedIsEmpty), nameof(SelectedIsFilled), nameof(SelectedIsInHand), nameof(PlaceHereText))]
    private SlotViewModel? _selected;

    [ObservableProperty] private string _boxSummary = "";

    /// <summary>옮기기: 고른 칸을 다음에 누른 칸과 맞바꿈 (다른 박스로 넘어가도 유지)</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsBusyMode), nameof(ModeText))]
    private bool _moveMode;

    /// <summary>놓기: 손에 든 포켓몬을 다음에 누른 칸에 놓음</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsBusyMode), nameof(ModeText))]
    private bool _placeMode;

    private SlotRef? _moveFrom;

    public bool IsBoxView { get => !ShowParty; set => ShowParty = !value; }
    public bool HasSelection => Selected is not null;
    public bool SelectedIsEmpty => Selected is { IsEmpty: true };
    public bool SelectedIsFilled => Selected is { IsEmpty: false };
    public bool SelectedIsInHand => Selected is { } s && Equals(RefFor(s), main.Editor.Origin);
    public int Columns => ShowParty ? 3 : 6;
    public bool IsBusyMode => MoveMode || PlaceMode;

    public string ModeText => PlaceMode
        ? $"{main.Editor.DisplayName}을(를) 놓을 칸을 누르세요"
        : MoveMode ? "맞바꿀 칸을 누르세요 · 다른 박스로 넘어가도 돼요" : "";

    public string BoxNumber => $"{CurrentBox + 1}";
    public string BoxTitle => ShowParty ? "파티" : BoxNames.Count > CurrentBox && CurrentBox >= 0 ? BoxNames[CurrentBox] : "박스";
    public string BoxSubtitle => BoxSummary;

    public string SelectedTitle => Selected is not { } s ? ""
        : s.IsEmpty ? $"{s.Index + 1}번 칸 · 비어 있음" : $"{s.Name}  {s.LevelText}";

    public string SelectedDetail
    {
        get
        {
            if (Selected is not { } s) return "";
            var where = ShowParty ? $"파티 {s.Index + 1}번째" : $"{CurrentBox + 1}번 박스 {s.Index + 1}번 칸";
            if (s.IsEmpty) return where;
            var pk = s.Entity!;
            var parts = new List<string> { where };
            if (pk.IsNicknamed && !pk.IsEgg) parts.Add(GameInfo.Strings.specieslist[pk.Species]);
            if (s.IsIllegal) parts.Add("부적법");
            return string.Join("   ", parts);
        }
    }

    public Bitmap? SelectedSprite => Selected?.Sprite;

    public string PlaceHereText => main.Editor.IsEmpty ? "손에 든 포켓몬 없음" : $"{main.Editor.DisplayName} 놓기";

    partial void OnCurrentBoxChanged(int value)
    {
        if (value < 0) return;
        main.OnBoxChanged(value);
        ClearSelection();
        Refresh();
    }

    partial void OnShowPartyChanged(bool value)
    {
        ClearSelection();
        Refresh();
    }

    partial void OnBoxSummaryChanged(string value) => OnPropertyChanged(nameof(BoxSubtitle));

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
        _legalCache.Clear();
        OnPropertyChanged(nameof(CurrentBox));
        OnPropertyChanged(nameof(BoxTitle));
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
                    return name;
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
        BoxSummary = sav is null ? "" : ShowParty ? $"{filled}마리" : $"{filled} / {count}";
        UpdateMarks();
        CheckLegality();
        OnPropertyChanged(nameof(SelectedTitle));
        OnPropertyChanged(nameof(SelectedDetail));
        OnPropertyChanged(nameof(SelectedSprite));
        OnPropertyChanged(nameof(SelectedIsEmpty));
        OnPropertyChanged(nameof(SelectedIsFilled));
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

    public SlotRef RefFor(SlotViewModel s) => ShowParty ? new SlotRef(true, -1, s.Index) : new SlotRef(false, CurrentBox, s.Index);

    /// <summary>손에 든 포켓몬의 원래 칸·옮기기 시작 칸 표시</summary>
    public void UpdateMarks()
    {
        var origin = main.Editor.Origin;
        foreach (var s in Slots)
        {
            var r = RefFor(s);
            s.IsOrigin = Equals(r, origin);
            s.IsMoveSource = MoveMode && Equals(r, _moveFrom);
        }
        OnPropertyChanged(nameof(SelectedIsInHand));
        OnPropertyChanged(nameof(PlaceHereText));
    }

    // ───────── 칸마다 적법성 (배경에서 차례로, 같은 데이터는 다시 검사 안 함) ─────────
    private readonly Dictionary<ulong, bool> _legalCache = [];
    private CancellationTokenSource? _legalCts;

    private static ulong Fingerprint(PKM pk)
    {
        ReadOnlySpan<byte> d = pk.Data;
        ulong h = 14695981039346656037UL;
        foreach (var b in d)
        {
            h ^= b;
            h *= 1099511628211UL;
        }
        return h ^ (ulong)pk.Format;
    }

    private void CheckLegality()
    {
        _legalCts?.Cancel();
        var cts = _legalCts = new CancellationTokenSource();
        var todo = new List<(SlotViewModel Slot, PKM Pk, ulong Key)>();
        foreach (var s in Slots)
        {
            if (s.Entity is not { Species: not 0 } pk) { s.IsIllegal = false; continue; }
            var key = Fingerprint(pk);
            if (_legalCache.TryGetValue(key, out var ok)) s.IsIllegal = !ok;
            else { s.IsIllegal = false; todo.Add((s, pk, key)); }
        }
        if (todo.Count == 0) return;
        _ = Task.Run(async () =>
        {
            foreach (var (slot, pk, key) in todo)
            {
                if (cts.IsCancellationRequested) return;
                bool ok;
                try { ok = new LegalityAnalysis(pk).Valid; }
                catch (Exception) { ok = true; }
                await Dispatcher.UIThread.InvokeAsync(() =>
                {
                    _legalCache[key] = ok;
                    if (!cts.IsCancellationRequested && ReferenceEquals(slot.Entity, pk))
                        slot.IsIllegal = !ok;
                    if (ReferenceEquals(Selected, slot)) OnPropertyChanged(nameof(SelectedDetail));
                });
            }
        }, cts.Token).ContinueWith(_ => { }, TaskScheduler.Default);
    }

    // ───────── 박스 넘기기 ─────────
    [RelayCommand]
    private void PrevBox()
    {
        if (BoxNames.Count == 0) return;
        ShowParty = false;
        CurrentBox = (CurrentBox + BoxNames.Count - 1) % BoxNames.Count;
    }

    [RelayCommand]
    private void NextBox()
    {
        if (BoxNames.Count == 0) return;
        ShowParty = false;
        CurrentBox = (CurrentBox + 1) % BoxNames.Count;
    }

    /// <summary>박스 목록에서 골라서 이동 (박스마다 몇 마리인지 같이 보여 줌)</summary>
    [RelayCommand]
    private void ShowBoxList()
    {
        if (main.Sav is not { } sav || !sav.HasBox) return;
        var actions = new List<SheetAction>();
        for (int b = 0; b < sav.BoxCount; b++)
        {
            int n = 0;
            for (int s = 0; s < sav.BoxSlotCount; s++)
            {
                try { if (sav.GetBoxSlotAtIndex(b, s).Species != 0) n++; }
                catch (Exception) { /* 읽을 수 없는 칸 */ }
            }
            int box = b;
            var name = b < BoxNames.Count ? BoxNames[b] : $"박스 {b + 1}";
            actions.Add(new SheetAction($"{b + 1}.  {name}", b == CurrentBox && !ShowParty ? "G.Check" : "G.Box",
                () => { ShowParty = false; CurrentBox = box; }, value: $"{n} / {sav.BoxSlotCount}"));
        }
        main.Sheet.Show("박스로 이동", actions);
    }

    private void ClearSelection()
    {
        if (Selected is { } old) old.IsSelected = false;
        Selected = null;
    }

    private void Select(SlotViewModel slot)
    {
        if (Selected is { } old) old.IsSelected = false;
        Selected = slot;
        slot.IsSelected = true;
    }

    // ───────── 칸 누르기 ─────────
    [RelayCommand]
    private async Task Tap(SlotViewModel slot)
    {
        if (main.Sav is null) return;
        if (PlaceMode)
        {
            await PlaceAt(slot);
            return;
        }
        if (MoveMode)
        {
            FinishMove(slot);
            return;
        }

        bool again = ReferenceEquals(Selected, slot);
        Select(slot);
        if (slot.IsEmpty)
            return;

        var origin = RefFor(slot);
        if (Equals(main.Editor.Origin, origin))
        {
            // 이미 손에 든 칸을 한 번 더 누르면 편집기 열기 (폰)
            if (again) main.ShowEditor();
            return;
        }
        if (!await ConfirmDiscardHand())
            return;
        main.Editor.Load(slot.Entity!, origin);
        UpdateMarks();
    }

    /// <summary>손에 든 포켓몬을 고친 채 저장하지 않았으면 물어봄. 계속해도 되면 true.</summary>
    public async Task<bool> ConfirmDiscardHand()
    {
        var ed = main.Editor;
        if (!ed.IsModified || ed.IsEmpty)
            return true;
        int c = ed.HasOrigin
            ? await main.Confirm.AskAsync("손에 든 포켓몬을 바꿀까요?",
                $"{ed.DisplayName}을(를) 고친 내용이 아직 {ed.Origin!.Describe()}에 저장되지 않았어요.",
                "저장하고 바꾸기", "저장하지 않고 바꾸기")
            : await main.Confirm.AskAsync("손에 든 포켓몬을 바꿀까요?",
                $"새로 만든 {ed.DisplayName}을(를) 아직 어디에도 놓지 않았어요. 바꾸면 사라져요.",
                "버리고 바꾸기", null, danger: true);
        if (c < 0) return false;
        if (c == 0 && ed.HasOrigin) ed.SaveBackCommand.Execute(null);
        return true;
    }

    [RelayCommand]
    private void EditSelected()
    {
        if (Selected is not { IsEmpty: false } slot) return;
        if (!Equals(main.Editor.Origin, RefFor(slot)))
        {
            _ = PickAndEdit(slot);
            return;
        }
        main.ShowEditor();
    }

    private async Task PickAndEdit(SlotViewModel slot)
    {
        if (!await ConfirmDiscardHand()) return;
        main.Editor.Load(slot.Entity!, RefFor(slot));
        UpdateMarks();
        main.ShowEditor();
    }

    // ───────── 놓기 ─────────
    public void BeginPlace()
    {
        MoveMode = false;
        PlaceMode = true;
        UpdateMarks();
    }

    [RelayCommand]
    private Task PlaceIntoSelected() => Selected is { } s ? PlaceAt(s) : Task.CompletedTask;

    private async Task PlaceAt(SlotViewModel slot)
    {
        var ed = main.Editor;
        if (main.Sav is null || ed.IsEmpty)
        {
            PlaceMode = false;
            return;
        }
        var target = RefFor(slot);
        if (!slot.IsEmpty && !Equals(target, ed.Origin))
        {
            var cur = slot.Entity!;
            int c = await main.Confirm.AskAsync("이 칸에 덮어쓸까요?",
                $"{target.Describe()}의 {slot.Name} {slot.LevelText}이(가) 지워지고 {ed.DisplayName}이(가) 들어가요.",
                "덮어쓰기", null, danger: true);
            if (c != 0) return;
        }
        var written = WriteSlot(target, ed.Export());
        if (written is null) return;
        PlaceMode = false;
        ed.MarkSaved(written);
        UpdateMarks();
        if (written.Slot < Slots.Count) Select(Slots[written.Slot]);
        main.Toast($"{written.Describe()}에 놓았어요.");
    }

    /// <summary>
    /// 세이브의 칸에 쓰기 (+ LiveHeX 자동 보내기). 파티는 빈자리를 건너뛰지 않게 맨 뒤에 붙여요.
    /// 실제로 쓴 위치를 돌려줘요.
    /// </summary>
    public SlotRef? WriteSlot(SlotRef r, PKM pk)
    {
        if (main.Sav is not { } sav) return null;
        if (pk.Species == 0)
        {
            main.Toast("빈 포켓몬은 놓을 수 없어요.", true);
            return null;
        }
        try
        {
            var actual = r;
            if (r.Party)
            {
                int index = Math.Min(r.Slot, sav.PartyCount);
                if (index >= 6) index = 5;
                sav.SetPartySlotAtIndex(pk, index);
                actual = r with { Slot = index };
            }
            else
            {
                sav.SetBoxSlotAtIndex(pk, r.Box, r.Slot);
            }
            main.MarkDirty();
            Refresh();
            main.Live.OnSlotWritten(actual);
            return actual;
        }
        catch (Exception ex)
        {
            main.Toast("칸에 쓰지 못했어요: " + ex.Message, true);
            return null;
        }
    }

    /// <summary>가장 가까운 빈 칸(지금 박스부터)을 찾아요.</summary>
    public SlotRef? FindEmpty()
    {
        if (main.Sav is not { HasBox: true } sav) return null;
        for (int b = 0; b < sav.BoxCount; b++)
        {
            int bb = (CurrentBox + b) % sav.BoxCount;
            for (int s = 0; s < sav.BoxSlotCount; s++)
            {
                try { if (sav.GetBoxSlotAtIndex(bb, s).Species == 0) return new SlotRef(false, bb, s); }
                catch (Exception) { /* 무시 */ }
            }
        }
        return null;
    }

    // ───────── 옮기기 ─────────
    [RelayCommand]
    private void ToggleMove()
    {
        if (MoveMode)
        {
            CancelModes();
            return;
        }
        if (Selected is not { IsEmpty: false } s)
        {
            main.Toast("먼저 옮길 포켓몬이 있는 칸을 눌러 주세요.");
            return;
        }
        PlaceMode = false;
        _moveFrom = RefFor(s);
        MoveMode = true;
        UpdateMarks();
    }

    private static readonly EntityImportSettings Raw = EntityImportSettings.FromFlags(default);

    private void FinishMove(SlotViewModel target)
    {
        if (main.Sav is not { } sav || _moveFrom is not { } from)
        {
            CancelModes();
            return;
        }
        var to = RefFor(target);
        MoveMode = false;
        if (Equals(from, to))
        {
            UpdateMarks();
            return;
        }
        if (from.Party != to.Party)
        {
            main.Toast("박스와 파티 사이는 옮기기 대신 놓기를 써 주세요.", true);
            UpdateMarks();
            return;
        }
        try
        {
            if (to.Party)
            {
                if (from.Slot >= sav.PartyCount || to.Slot >= sav.PartyCount) { UpdateMarks(); return; }
                var pa = sav.GetPartySlotAtIndex(from.Slot);
                var pb = sav.GetPartySlotAtIndex(to.Slot);
                sav.SetPartySlotAtIndex(pb, from.Slot, Raw);
                sav.SetPartySlotAtIndex(pa, to.Slot, Raw);
            }
            else
            {
                var pa = sav.GetBoxSlotAtIndex(from.Box, from.Slot);
                var pb = sav.GetBoxSlotAtIndex(to.Box, to.Slot);
                sav.SetBoxSlotAtIndex(pb, from.Box, from.Slot, Raw);
                sav.SetBoxSlotAtIndex(pa, to.Box, to.Slot, Raw);
            }
            // 손에 든 포켓몬의 원래 칸도 따라감
            if (Equals(main.Editor.Origin, from)) main.Editor.Origin = to;
            else if (Equals(main.Editor.Origin, to)) main.Editor.Origin = from;
            main.MarkDirty();
            Refresh();
            Select(target);
            main.Live.OnSlotWritten(from);
            main.Live.OnSlotWritten(to);
            main.Toast($"{from.Describe()} ↔ {to.Describe()}");
        }
        catch (Exception ex)
        {
            main.Toast("옮기지 못했어요: " + ex.Message, true);
        }
        UpdateMarks();
    }

    [RelayCommand]
    public void CancelModes()
    {
        MoveMode = false;
        PlaceMode = false;
        _moveFrom = null;
        UpdateMarks();
    }

    // ───────── 지우기 ─────────
    [RelayCommand]
    private async Task DeleteSelected()
    {
        if (main.Sav is not { } sav || Selected is not { IsEmpty: false } slot)
            return;
        var r = RefFor(slot);
        int c = await main.Confirm.AskAsync("이 포켓몬을 지울까요?", $"{r.Describe()}의 {slot.Name} {slot.LevelText}이(가) 세이브에서 지워져요.",
            "지우기", null, danger: true);
        if (c != 0) return;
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
        main.Live.OnSlotWritten(r);
        main.Toast($"{r.Describe()}를 비웠어요.");
    }

    public IEnumerable<PKM> CurrentEntities => Slots.Where(s => !s.IsEmpty).Select(s => s.Entity!);

    // ───────── 박스 도구 ─────────
    [RelayCommand]
    private void ShowTools()
    {
        var live = main.Live;
        var actions = new List<SheetAction>
        {
            new("이 박스 ALM 적법화", "G.Wand", () => main.Tools.LegalizeBoxCommand.Execute(null), "부적법한 포켓몬만 적법하게 다시 만들어요", enabled: !ShowParty && main.HasSave),
            new("이 박스를 쇼다운으로 복사", "G.Copy", () => main.Tools.ExportBoxCommand.Execute(null), "클립보드에 쇼다운 세트로 복사해요", enabled: main.HasSave),
            new("박스로 이동", "G.Grid", () => ShowBoxListCommand.Execute(null), enabled: main.HasSave),
        };
        if (live.IsConnected)
        {
            actions.Add(new("게임에서 이 박스 다시 읽기", "G.Receive", () => live.ReadBoxCommand.Execute(null), enabled: !ShowParty));
            actions.Add(new("이 박스 전체를 게임으로 보내기", "G.Send", () => live.WriteBoxCommand.Execute(null), enabled: !ShowParty));
        }
        main.Sheet.Show(ShowParty ? "파티 도구" : $"{CurrentBox + 1}번 박스 도구", actions);
    }
}
