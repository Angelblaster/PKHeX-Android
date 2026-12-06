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
using PKHeX.Core.AutoMod;
using PKHeX.Mobile.Services;

namespace PKHeX.Mobile.ViewModels;

/// <summary>
/// 포켓몬 1마리 편집기. 화면 값은 곧바로 PKM 에 반영되고, 능력치/스프라이트/적법성은 자동 갱신됩니다.
/// </summary>
public sealed partial class EditorViewModel : ViewModelBase
{
    private readonly MainViewModel _main;
    private PKM _pk;
    private bool _loading;
    private CancellationTokenSource? _legalityCts;

    public EditorViewModel(MainViewModel main)
    {
        _main = main;
        _pk = EntityBlank.GetBlank(EntityContext.Gen9);
        Stats = new ObservableCollection<StatRowViewModel>(StatRowViewModel.CreateAll(this));
        Moves = new ObservableCollection<MoveSlotViewModel>(Enumerable.Range(0, 4).Select(i => new MoveSlotViewModel(this, i, false)));
        Relearn = new ObservableCollection<MoveSlotViewModel>(Enumerable.Range(0, 4).Select(i => new MoveSlotViewModel(this, i, true)));
        Markings = new ObservableCollection<MarkingViewModel>(Enumerable.Range(0, 6).Select(i => new MarkingViewModel(this, i)));
        OTMemory = new MemoryViewModel(this, false);
        HTMemory = new MemoryViewModel(this, true);
    }

    // ───────── 기타: 마크 / 소유자 / 추억 ─────────
    public ObservableCollection<MarkingViewModel> Markings { get; }
    public MemoryViewModel OTMemory { get; }
    public MemoryViewModel HTMemory { get; }
    public bool HasMarkings => _pk is IAppliedMarkings { MarkingCount: > 0 };
    public bool HasHandler => _pk.Format >= 6;

    public string HandlerName
    {
        get => _pk.HandlingTrainerName;
        set { if (_loading || value == _pk.HandlingTrainerName) return; _pk.HandlingTrainerName = value; Touch(nameof(HandlerName)); }
    }

    public int HandlerFriendship
    {
        get => _pk.HandlingTrainerFriendship;
        set { if (_loading) return; _pk.HandlingTrainerFriendship = (byte)Math.Clamp(value, 0, 255); Touch(nameof(HandlerFriendship)); }
    }

    /// <summary>현재 소유자: false = 어버이(OT), true = 다른 트레이너(HT)</summary>
    public bool IsWithHandler
    {
        get => _pk.CurrentHandler == 1;
        set { if (_loading) return; _pk.CurrentHandler = (byte)(value ? 1 : 0); Touch(nameof(IsWithHandler), nameof(IsWithOT)); }
    }

    public bool IsWithOT
    {
        get => !IsWithHandler;
        set { if (value) IsWithHandler = false; }
    }

    private void RefreshExtras()
    {
        foreach (var m in Markings) m.Refresh();
        OTMemory.Refresh();
        HTMemory.Refresh();
    }

    public PKM Entity => _pk;
    internal bool IsLoading => _loading;
    private SaveFile? Sav => _main.Sav;

    // ───────── 목록 ─────────
    public IReadOnlyList<ComboItem> SpeciesList => GameInfo.FilteredSources.Species;
    public IReadOnlyList<ComboItem> ItemList => GameInfo.FilteredSources.Items;
    public IReadOnlyList<ComboItem> MoveList => GameInfo.FilteredSources.Moves;
    public IReadOnlyList<ComboItem> NatureList => GameInfo.FilteredSources.Natures;
    public IReadOnlyList<ComboItem> BallList => GameInfo.FilteredSources.Balls;
    public IReadOnlyList<ComboItem> VersionList => GameInfo.FilteredSources.Games;
    public IReadOnlyList<ComboItem> LanguageList => GameInfo.LanguageDataSource(_pk.Format, _pk.Context);
    public IReadOnlyList<ComboItem> TeraTypeList => GameInfo.Strings.types.Take(18).Select((t, i) => new ComboItem(t, i)).Append(new ComboItem("스텔라", TeraTypeUtil.Stellar)).ToArray();
    public IReadOnlyList<string> FormList => FormConverter.GetFormList(_pk.Species, GameInfo.Strings.types, GameInfo.Strings.forms, GameInfo.GenderSymbolUnicode, _pk.Context);
    public IReadOnlyList<ComboItem> AbilityList => GameInfo.FilteredSources.GetAbilityList(_pk.PersonalInfo);
    public IReadOnlyList<ComboItem> MetLocationList => GameInfo.GetLocationList(_pk.Version, _pk.Context);

    private static ComboItem? Find(IReadOnlyList<ComboItem> list, int value)
    {
        foreach (var c in list)
        {
            if (c.Value == value)
                return c;
        }
        return null;
    }

    // ───────── 세대별로 존재하는 항목 ─────────
    private int Fmt => _pk.Format;
    public bool HasNature => Fmt >= 3;
    public bool HasAbility => Fmt >= 3;
    public bool HasBall => Fmt >= 3;
    public bool HasPID => Fmt >= 3;
    public bool HasEC => Fmt >= 6;
    public bool HasHeldItem => Fmt >= 2;
    public bool HasFriendship => Fmt >= 2;
    public bool HasEggFlag => Fmt >= 2;
    public bool HasGender => Fmt >= 2;
    public bool HasShiny => Fmt >= 2;
    public bool HasSID => Fmt >= 3;
    public bool HasOTGender => Fmt >= 3 || _pk is PK2 { CaughtData: not 0 } || Sav is SAV2 { Version: GameVersion.C };
    public bool HasOriginGame => Fmt >= 3;
    public bool HasMetLocation => Fmt >= 3 || (_pk is PK2 pk2 && (pk2.CaughtData != 0 || Sav is SAV2 { Version: GameVersion.C }));
    public bool HasMetDate => Fmt >= 4;
    public string EVLabel => Fmt <= 2 ? "노력치(경험)" : "노력치";
    public string IVLabel => Fmt <= 2 ? "개체값(DV)" : "개체값";
    public string IVShort => Fmt <= 2 ? "DV" : "개체값";
    public string EVShort => Fmt <= 2 ? "경험" : "노력치";

    // ───────── 불러오기 ─────────
    /// <summary>포켓몬을 손에 들기. <paramref name="origin"/> 은 꺼내 온 칸(새로 만든 포켓몬이면 null).</summary>
    public void Load(PKM pk, SlotRef? origin = null)
    {
        _loading = true;
        _pk = pk.Clone();
        if (_pk.Species == 0 && Sav is { } sav)
        {
            _pk = sav.BlankPKM;
            sav.AdaptToSaveFile(_pk);
        }
        _origin = _pk.Species == 0 ? null : origin;
        _isModified = false;
        OnPropertyChanged(string.Empty);
        foreach (var s in Stats) s.Refresh();
        foreach (var m in Moves) m.Refresh();
        foreach (var m in Relearn) m.Refresh();
        RefreshExtras();
        _loading = false;
        RefreshDerived();
        IsModified = false;
        _main.Box.UpdateMarks();
    }

    // ───────── 손에 든 포켓몬: 어디서 왔는지, 고쳤는지 ─────────
    private SlotRef? _origin;
    private bool _isModified;

    /// <summary>꺼내 온 칸 (새로 만든 포켓몬이면 null)</summary>
    public SlotRef? Origin
    {
        get => _origin;
        set
        {
            if (SetProperty(ref _origin, value))
            {
                OnPropertyChanged(nameof(HasOrigin));
                OnPropertyChanged(nameof(OriginText));
                OnPropertyChanged(nameof(SaveButtonText));
                _main.Box.UpdateMarks();
            }
        }
    }

    public bool HasOrigin => Origin is not null;

    /// <summary>아래 첫 번째 버튼: 꺼내 온 칸이 있으면 그 칸에 저장, 없으면 가장 가까운 빈칸에</summary>
    public string SaveButtonText => HasOrigin ? "저장" : "빈칸에 저장";

    /// <summary>꺼내 온 뒤 고쳤는지 (저장하면 다시 false)</summary>
    public bool IsModified
    {
        get => _isModified;
        set
        {
            if (SetProperty(ref _isModified, value))
                OnPropertyChanged(nameof(OriginText));
        }
    }

    public bool IsEmpty => _pk.Species == 0;
    public bool IsFilled => _pk.Species != 0;

    public string OriginText => IsEmpty ? "박스에서 포켓몬을 골라 손에 들어 보세요"
        : Origin is { } o ? (IsModified ? $"{o.Describe()}에서 꺼냄 · 고친 내용 저장 전" : $"{o.Describe()}에서 꺼냄")
        : (IsModified ? "새로 만든 포켓몬 · 아직 놓지 않음" : "새로 만든 포켓몬");

    /// <summary>칸에 저장(놓기)한 뒤: 그 칸이 새 원래 자리</summary>
    public void MarkSaved(SlotRef where)
    {
        Origin = where;
        IsModified = false;
    }

    /// <summary>꺼내 온 칸에 그대로 저장</summary>
    [RelayCommand]
    private void SaveBack()
    {
        if (IsEmpty) return;
        if (Origin is not { } o)
        {
            PutInEmpty();
            return;
        }
        var written = _main.Box.WriteSlot(o, Export());
        if (written is null) return;
        MarkSaved(written);
        _main.Toast($"{written.Describe()}에 저장했어요." + (_main.Live.WillAutoSend(written) ? " 게임에도 보냈어요." : ""));
    }

    /// <summary>가장 가까운 빈 칸에 넣기</summary>
    [RelayCommand]
    private void PutInEmpty()
    {
        if (IsEmpty) return;
        if (Sav is null) { _main.Toast("먼저 세이브를 열거나 새로 만들어 주세요.", true); return; }
        if (_main.Box.FindEmpty() is not { } slot) { _main.Toast("빈 칸이 없어요.", true); return; }
        var written = _main.Box.WriteSlot(slot, Export());
        if (written is null) return;
        MarkSaved(written);
        _main.Toast($"{written.Describe()}에 넣었어요.");
    }

    /// <summary>박스로 가서 놓을 칸 고르기</summary>
    [RelayCommand]
    private void Place() => _main.BeginPlace();

    /// <summary>더 보기: ALM·쇼다운·파일·리본·손 비우기</summary>
    [RelayCommand]
    private void ShowMenu()
    {
        if (IsEmpty) return;
        _main.Sheet.Show(DisplayName,
        [
            new SheetAction("ALM 으로 적법화", "G.Wand", () => LegalizeCommand.Execute(null), "부적법한 부분을 고쳐서 다시 만들어요"),
            new SheetAction("쇼다운 세트로 복사", "G.Copy", () => CopyShowdownCommand.Execute(null), "클립보드에 복사해요"),
            new SheetAction("포켓몬 파일로 내보내기", "G.Export", () => _main.ExportEntityCommand.Execute(null), "pk 파일로 저장해요"),
            new SheetAction("달 수 있는 리본 모두 달기", "G.Ribbon", () => SetAllRibbonsCommand.Execute(null)),
            new SheetAction("리본 모두 떼기", "G.Ribbon", () => RemoveRibbonsCommand.Execute(null)),
            new SheetAction("손 비우기", "G.Close", () => _ = ClearHand(), "손에 든 포켓몬을 내려놓아요 (세이브는 그대로)", danger: true),
        ], OriginText);
    }

    private async Task ClearHand()
    {
        if (!await _main.Box.ConfirmDiscardHand()) return;
        if (Sav is { } sav) Load(sav.BlankPKM);
        else Load(EntityBlank.GetBlank(_pk.Context));
    }

    public PKM Export()
    {
        var pk = _pk.Clone();
        if (pk.Species != 0)
        {
            pk.ResetPartyStats();
            pk.RefreshChecksum();
        }
        return pk;
    }

    internal void Touch(params string[] props)
    {
        if (_loading)
            return;
        foreach (var p in props)
            OnPropertyChanged(p);
        IsModified = true;
        RefreshDerived();
    }

    private void RefreshDerived()
    {
        if (_pk.Species != 0)
        {
            var stats = _pk.GetStats(_pk.PersonalInfo);
            _pk.SetStats(stats);
        }
        foreach (var s in Stats) s.Refresh();
        OnPropertyChanged(nameof(Sprite));
        OnPropertyChanged(nameof(ItemSprite));
        OnPropertyChanged(nameof(HasItemSprite));
        OnPropertyChanged(nameof(BallSprite));
        OnPropertyChanged(nameof(IsShiny));
        OnPropertyChanged(nameof(PID));
        OnPropertyChanged(nameof(EncryptionConstant));
        NotifyGender();
        OnPropertyChanged(nameof(ShowMale));
        OnPropertyChanged(nameof(ShowFemale));
        OnPropertyChanged(nameof(ShowGenderless));
        OnPropertyChanged(nameof(FixedGenderText));
        OnPropertyChanged(nameof(EVTotal));
        OnPropertyChanged(nameof(IVTotal));
        OnPropertyChanged(nameof(EVTotalText));
        OnPropertyChanged(nameof(HiddenPower));
        OnPropertyChanged(nameof(HiddenPowerType));
        OnPropertyChanged(nameof(HasHiddenPower));
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(DisplayName));
        OnPropertyChanged(nameof(SubName));
        OnPropertyChanged(nameof(HasSubName));
        OnPropertyChanged(nameof(LevelText));
        OnPropertyChanged(nameof(PedestalBrush));
        OnPropertyChanged(nameof(TypeText));
        OnPropertyChanged(nameof(HeldItemName));
        OnPropertyChanged(nameof(IsEmpty));
        OnPropertyChanged(nameof(IsFilled));
        OnPropertyChanged(nameof(OriginText));
        ScheduleLegality();
    }

    // ───────── 머리(받침·이름·적법성 도장) ─────────
    public Bitmap? Sprite => SpriteProvider.GetPokemon(_pk);
    public Bitmap? ItemSprite => SpriteProvider.GetItem(_pk.HeldItem, _pk.Context);
    public bool HasItemSprite => _pk.Species != 0 && _pk.HeldItem > 0 && ItemSprite is not null;
    public Bitmap? BallSprite => _pk.Species == 0 || _pk.Format < 3 ? null : SpriteProvider.GetBall(_pk.Ball);
    public Bitmap? ShinyIcon => SpriteProvider.ShinyStar;
    public string Title => _pk.Species == 0 ? "빈 슬롯" : $"{DisplayName}  Lv.{_pk.CurrentLevel}";
    public string FormatInfo => $"{_pk.GetType().Name} · {PKHeXRuntime.GetVersionName(_pk.Version)}";

    private string SpeciesName => _pk.Species < GameInfo.Strings.specieslist.Length ? GameInfo.Strings.specieslist[_pk.Species] : $"#{_pk.Species}";

    /// <summary>머리에 크게: 닉네임이 있으면 닉네임</summary>
    public string DisplayName => _pk.Species == 0 ? "빈손" : _pk.IsEgg ? $"{SpeciesName}의 알" : _pk.IsNicknamed ? _pk.Nickname : SpeciesName;

    /// <summary>닉네임이 있을 때 아래에 작게 종 이름</summary>
    public string SubName => _pk.Species != 0 && _pk.IsNicknamed && !_pk.IsEgg ? SpeciesName : "";
    public bool HasSubName => SubName.Length > 0;
    public string LevelText => _pk.Species == 0 ? "" : $"Lv.{_pk.CurrentLevel}";

    /// <summary>타입 두 개 (1·2세대는 내부 번호를 지금 번호로 바꿔서)</summary>
    private (int A, int B) Types
    {
        get
        {
            var pi = _pk.PersonalInfo;
            int a = pi.Type1, b = pi.Type2;
            if (pi is PersonalInfo1 or PersonalInfo2)
                return (Controls.TypeColors.FromGameBoy(a), Controls.TypeColors.FromGameBoy(b));
            return (a, b);
        }
    }

    public Avalonia.Media.IBrush PedestalBrush => _pk.Species == 0
        ? Controls.TypeColors.Empty
        : Controls.TypeColors.Pedestal(Types.A, Types.B);

    public string TypeText
    {
        get
        {
            if (_pk.Species == 0) return "";
            var t = GameInfo.Strings.types;
            var (a, b) = Types;
            string Name(int i) => i >= 0 && i < t.Length ? t[i] : "?";
            return a == b ? Name(a) : $"{Name(a)} / {Name(b)}";
        }
    }

    public string HeldItemName => _pk.HeldItem > 0 && Find(ItemList, _pk.HeldItem) is { } it ? it.Text : "";

    // ───────── 적법성 ─────────
    public enum Verdict { None, Checking, Legal, Illegal }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsChecking), nameof(IsLegalVerdict), nameof(IsIllegalVerdict), nameof(VerdictText))]
    private Verdict _legality = Verdict.None;

    [ObservableProperty] private bool _isLegal = true;
    [ObservableProperty] private string _legalitySummary = "";
    [ObservableProperty] private string _legalityReport = "";
    [ObservableProperty] private bool _isBusy;

    /// <summary>고쳐야 할 점(부적법), 참고할 점(의심), 만남 정보</summary>
    [ObservableProperty] private IReadOnlyList<string> _issues = [];
    [ObservableProperty] private IReadOnlyList<string> _notes = [];
    [ObservableProperty] private string _encounterText = "";

    public bool IsChecking => Legality == Verdict.Checking;
    public bool IsLegalVerdict => Legality == Verdict.Legal;
    public bool IsIllegalVerdict => Legality == Verdict.Illegal;
    public bool HasIssues => Issues.Count > 0;
    public bool HasNotes => Notes.Count > 0;
    public bool HasEncounterText => EncounterText.Length > 0;

    public string VerdictText => Legality switch
    {
        Verdict.Legal => "적법",
        Verdict.Illegal => Issues.Count > 0 ? $"부적법 {Issues.Count}" : "부적법",
        Verdict.Checking => "검사 중",
        _ => "",
    };

    partial void OnIssuesChanged(IReadOnlyList<string> value)
    {
        OnPropertyChanged(nameof(HasIssues));
        OnPropertyChanged(nameof(VerdictText));
    }

    partial void OnNotesChanged(IReadOnlyList<string> value) => OnPropertyChanged(nameof(HasNotes));
    partial void OnEncounterTextChanged(string value) => OnPropertyChanged(nameof(HasEncounterText));

    private void ScheduleLegality()
    {
        _legalityCts?.Cancel();
        var cts = _legalityCts = new CancellationTokenSource();
        var pk = _pk.Clone();
        if (pk.Species == 0)
        {
            IsLegal = true;
            Legality = Verdict.None;
            LegalitySummary = "";
            LegalityReport = "";
            Issues = [];
            Notes = [];
            EncounterText = "";
            return;
        }
        if (Legality == Verdict.None)
            Legality = Verdict.Checking;
        _ = Task.Run(async () =>
        {
            await Task.Delay(220, cts.Token);
            var la = new LegalityAnalysis(pk);
            var report = la.Report(PKHeXRuntime.Language, true);
            var valid = la.Valid;
            var (issues, notes, encounter) = Describe(la, pk);
            if (cts.IsCancellationRequested)
                return;
            await Dispatcher.UIThread.InvokeAsync(() =>
            {
                IsLegal = valid;
                Issues = issues;
                Notes = notes;
                EncounterText = encounter;
                Legality = valid ? Verdict.Legal : Verdict.Illegal;
                LegalitySummary = valid ? "적법" : "부적법";
                LegalityReport = report;
                OnPropertyChanged(nameof(VerdictText));
            });
        }, cts.Token).ContinueWith(_ => { }, TaskScheduler.Default);
    }

    /// <summary>검사 결과를 줄 단위로: 부적법(고칠 점) / 의심(참고) / 만남 정보</summary>
    private static (string[] Issues, string[] Notes, string Encounter) Describe(LegalityAnalysis la, PKM pk)
    {
        try
        {
            var ctx = LegalityLocalizationContext.Create(la, PKHeXRuntime.Language);
            if (_judgeWords.Length == 0)
            {
                var set = ctx.Settings;
                _judgeWords = new[] { set.Description(Severity.Invalid), set.Description(Severity.Fishy), set.Description(Severity.Valid) }
                    .Where(x => !string.IsNullOrWhiteSpace(x)).OrderByDescending(x => x.Length).ToArray();
            }
            var issues = new List<string>();
            var notes = new List<string>();
            var info = la.Info;
            for (int i = 0; i < info.Moves.Length; i++)
            {
                if (!info.Moves[i].Valid)
                    issues.Add(Strip(ctx.FormatMove(info.Moves[i], i + 1, pk.Context)));
            }
            if (pk.Format >= 6)
            {
                for (int i = 0; i < info.Relearn.Length; i++)
                {
                    if (!info.Relearn[i].Valid)
                        issues.Add(Strip(ctx.FormatRelearn(info.Relearn[i], i + 1)));
                }
            }
            foreach (var chk in la.Results)
            {
                if (!chk.Valid)
                    issues.Add(Strip(ctx.Humanize(chk)));
                else if (chk.Judgement == Severity.Fishy)
                    notes.Add(Strip(ctx.Humanize(chk)));
            }
            var lines = new List<string>();
            LegalityFormatting.AddEncounterInfo(ctx, lines);
            return ([.. issues.Distinct()], [.. notes.Distinct()], string.Join(Environment.NewLine, lines.Where(l => !string.IsNullOrWhiteSpace(l))));
        }
        catch (Exception)
        {
            return ([], [], "");
        }
    }

    private static string[] _judgeWords = [];

    /// <summary>"유효하지 않음: ..." 처럼 앞에 붙는 판정 낱말은 목록 제목(고칠 점/참고할 점)이 대신하므로 떼요</summary>
    private static string Strip(string line)
    {
        line = line.Trim();
        foreach (var w in _judgeWords)
        {
            if (w.Length == 0 || !line.StartsWith(w, StringComparison.Ordinal))
                continue;
            line = line[w.Length..].TrimStart(' ', ':', '\t');
            break;
        }
        return line;
    }

    // ───────── 편집기 구역: 0 기본, 1 능력치, 2 기술, 3 출신, 4 기타, 5 검사 ─────────
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsMainTab), nameof(IsStatsTab), nameof(IsMovesTab), nameof(IsOriginTab), nameof(IsExtraTab), nameof(IsCheckTab))]
    private int _tab;

    public bool IsMainTab { get => Tab == 0; set { if (value) Tab = 0; } }
    public bool IsStatsTab { get => Tab == 1; set { if (value) Tab = 1; } }
    public bool IsMovesTab { get => Tab == 2; set { if (value) Tab = 2; } }
    public bool IsOriginTab { get => Tab == 3; set { if (value) Tab = 3; } }
    public bool IsExtraTab { get => Tab == 4; set { if (value) Tab = 4; } }
    public bool IsCheckTab { get => Tab == 5; set { if (value) Tab = 5; } }

    [RelayCommand]
    private void ShowCheck() { Tab = 5; _main.ShowEditor(); }

    // ───────── 고르기 칸에 쓸 목록 (번호가 아닌 값도 ComboItem 으로) ─────────
    public IReadOnlyList<ComboItem> FormItems => FormList.Select((f, i) => new ComboItem(string.IsNullOrWhiteSpace(f) ? $"폼 {i}" : f, i)).ToArray();

    public ComboItem? FormItem
    {
        get => Find(FormItems, _pk.Form);
        set { if (value is not null) Form = value.Value; }
    }

    public IReadOnlyList<ComboItem> AbilityItems
    {
        get
        {
            var list = AbilityList;
            var items = new ComboItem[list.Count];
            for (int i = 0; i < list.Count; i++)
            {
                // PKHeX 목록은 숨겨진 특성에 "(H)" 가 붙어 있어서 우리말로 바꿔 줌
                var text = list[i].Text.Replace(" (H)", "").Replace("(H)", "").Trim();
                var tag = list.Count >= 3 && i == 2 ? "  (숨겨진 특성)" : "";
                items[i] = new ComboItem(text + tag, i);
            }
            return items;
        }
    }

    public ComboItem? AbilityItem
    {
        get => Find(AbilityItems, AbilityIndex);
        set { if (value is not null) AbilityIndex = value.Value; }
    }

    /// <summary>성격 목록: 이름 옆에 오르고 내리는 능력치 (예: 고집 +공격 −특공)</summary>
    public IReadOnlyList<ComboItem> NatureItems => _natureItems ??= NatureList.Select(n => new ComboItem(NatureLabel(n), n.Value)).ToArray();
    private ComboItem[]? _natureItems;

    private static string NatureLabel(ComboItem n)
    {
        if (n.Value is < 0 or >= 25) return n.Text;
        int up = n.Value / 5, down = n.Value % 5;
        if (up == down) return $"{n.Text}  (보정 없음)";
        string[] stat = ["공격", "방어", "스피드", "특공", "특방"];
        return $"{n.Text}  +{stat[up]} −{stat[down]}";
    }

    public ComboItem? NatureItem
    {
        get => Find(NatureItems, (int)_pk.Nature);
        set { if (value is not null) Nature = Find(NatureList, value.Value); }
    }

    public ComboItem? StatNatureItem
    {
        get => Find(NatureItems, (int)_pk.StatAlignment);
        set { if (value is not null) StatNature = Find(NatureList, value.Value); }
    }

    public string EVTotalText => Fmt <= 2 ? $"합계 {EVTotal}" : $"합계 {EVTotal} / 510";

    // ───────── 기본 정보 ─────────
    public ComboItem? Species
    {
        get => Find(SpeciesList, _pk.Species);
        set
        {
            if (_loading || value is null || value.Value == _pk.Species)
                return;
            _pk.Species = (ushort)value.Value;
            var forms = FormList.Count;
            if (_pk.Form >= forms)
                _pk.Form = 0;
            if (!_pk.IsNicknamed)
                _pk.ClearNickname();
            FixGender();
            _pk.RefreshAbility(Math.Clamp(_pk.AbilityNumber >> 1, 0, 2));
            IsModified = true;
            OnPropertyChanged(string.Empty);
            foreach (var m in Moves) m.Refresh();
            RefreshExtras();
            RefreshDerived();
        }
    }

    public string Nickname
    {
        get => _pk.Nickname;
        set
        {
            if (_loading || value == _pk.Nickname)
                return;
            _pk.SetNickname(value);
            Touch(nameof(Nickname), nameof(IsNicknamed));
        }
    }

    public bool IsNicknamed
    {
        get => _pk.IsNicknamed;
        set
        {
            if (_loading || value == _pk.IsNicknamed)
                return;
            if (value) _pk.IsNicknamed = true;
            else _pk.ClearNickname();
            Touch(nameof(Nickname), nameof(IsNicknamed));
        }
    }

    public int Level
    {
        get => _pk.CurrentLevel;
        set
        {
            if (_loading) return;
            var lv = (byte)Math.Clamp(value, 1, 100);
            if (lv == _pk.CurrentLevel) return;
            _pk.CurrentLevel = lv;
            Touch(nameof(Level), nameof(EXP));
        }
    }

    public uint EXP
    {
        get => _pk.EXP;
        set
        {
            if (_loading || value == _pk.EXP) return;
            _pk.EXP = Math.Min(value, Experience.GetEXP(100, _pk.PersonalInfo.EXPGrowth));
            _pk.Stat_Level = _pk.CurrentLevel;
            Touch(nameof(Level), nameof(EXP));
        }
    }

    public ComboItem? Nature
    {
        get => Find(NatureList, (int)_pk.Nature);
        set
        {
            if (_loading || value is null) return;
            var old = _pk.Nature;
            _pk.Nature = (Core.Nature)value.Value;
            if (_pk.Format < 8 || _pk.StatAlignment == old)
                _pk.StatAlignment = _pk.Nature;
            if (_pk.Format <= 4) // 3~4세대는 성격이 PID 에 묶여 있음
            {
                FixGender(); // PID 재생성은 성별이 불가능한 값이면 끝나지 않음
                _pk.SetPIDNature(_pk.Nature);
            }
            Touch(nameof(Nature), nameof(StatNature), nameof(NatureItem), nameof(StatNatureItem));
        }
    }

    public bool HasStatNature => _pk.Format >= 8;
    public ComboItem? StatNature
    {
        get => Find(NatureList, (int)_pk.StatAlignment);
        set
        {
            if (_loading || value is null) return;
            _pk.StatAlignment = (Core.Nature)value.Value;
            Touch(nameof(StatNature), nameof(StatNatureItem));
        }
    }

    public bool HasForms => FormList.Count > 1;
    public int Form
    {
        get => _pk.Form;
        set
        {
            if (_loading || value < 0 || value == _pk.Form) return;
            _pk.Form = (byte)value;
            FixGender(); // 폼마다 성별 비율이 다른 종(요가토 등)
            _pk.RefreshAbility(Math.Clamp(_pk.AbilityNumber >> 1, 0, 2));
            OnPropertyChanged(nameof(AbilityList));
            OnPropertyChanged(nameof(AbilityItems));
            OnPropertyChanged(nameof(AbilityIndex));
            OnPropertyChanged(nameof(AbilityItem));
            Touch(nameof(Form), nameof(FormItem), nameof(HasFormArgument));
        }
    }

    public bool HasFormArgument => _pk is IFormArgument && FormArgumentUtil.GetFormArgumentMax(_pk.Species, _pk.Form, _pk.Context) > 0;
    public uint FormArgument
    {
        get => _pk is IFormArgument f ? f.FormArgument : 0;
        set
        {
            if (_loading || _pk is not IFormArgument f) return;
            f.FormArgument = value;
            Touch(nameof(FormArgument));
        }
    }

    public ComboItem? HeldItem
    {
        get => Find(ItemList, _pk.HeldItem);
        set
        {
            if (_loading || value is null) return;
            _pk.HeldItem = value.Value;
            Touch(nameof(HeldItem));
        }
    }

    public int AbilityIndex
    {
        get
        {
            var n = _pk.AbilityNumber;
            if (n != 0)
                return n == 4 ? 2 : n >> 1;
            var list = AbilityList;
            for (int i = 0; i < list.Count; i++)
                if (list[i].Value == _pk.Ability) return i;
            return 0;
        }
        set
        {
            if (_loading || value < 0) return;
            _pk.RefreshAbility(value);
            Touch(nameof(AbilityIndex), nameof(AbilityItem));
        }
    }

    public int Friendship
    {
        get => _pk.CurrentFriendship;
        set
        {
            if (_loading) return;
            _pk.CurrentFriendship = (byte)Math.Clamp(value, 0, 255);
            Touch(nameof(Friendship));
        }
    }

    /// <summary>친밀도 최대(255). 알은 친밀도 칸이 부화 걸음수라 건드리지 않아요.</summary>
    [RelayCommand]
    private void MaxFriendship()
    {
        if (_pk.IsEgg) { _main.Toast("알은 친밀도 칸이 부화까지 남은 걸음수라 최대로 할 수 없어요.", true); return; }
        _pk.CurrentFriendship = 255;
        Touch(nameof(Friendship));
    }

    [RelayCommand]
    private void MaxHandlerFriendship()
    {
        if (_pk.IsEgg) return;
        _pk.HandlingTrainerFriendship = 255;
        Touch(nameof(HandlerFriendship));
    }

    public bool IsEgg
    {
        get => _pk.IsEgg;
        set
        {
            if (_loading || value == _pk.IsEgg) return;
            _pk.IsEgg = value;
            if (value && !_pk.IsNicknamed) _pk.IsNicknamed = true;
            if (!value) _pk.ClearNickname();
            Touch(nameof(IsEgg), nameof(Nickname), nameof(IsNicknamed));
        }
    }

    public ComboItem? Language
    {
        get => Find(LanguageList, _pk.Language);
        set
        {
            if (_loading || value is null || value.Value == _pk.Language) return;
            _pk.Language = value.Value;
            if (!_pk.IsNicknamed) _pk.ClearNickname();
            Touch(nameof(Language), nameof(Nickname));
        }
    }

    public ComboItem? Ball
    {
        get => Find(BallList, _pk.Ball);
        set
        {
            if (_loading || value is null) return;
            _pk.Ball = (byte)value.Value;
            Touch(nameof(Ball));
        }
    }

    // 성별
    public byte Gender => _pk.Gender;
    public bool IsMale { get => _pk.Gender == 0; set { if (value) SetGender(0); } }
    public bool IsFemale { get => _pk.Gender == 1; set { if (value) SetGender(1); } }
    public bool IsGenderless { get => _pk.Gender == 2; set { if (value) SetGender(2); } }
    public bool CanChangeGender => _pk.PersonalInfo.IsDualGender;

    /// <summary>화면에 보일 성별 선택지: 그 종이 가질 수 있는 것만 (성별 있는 종에 '무성'은 아예 안 보임)</summary>
    public bool ShowMale => _pk.Species != 0 && IsGenderPossible(0);
    public bool ShowFemale => _pk.Species != 0 && IsGenderPossible(1);
    public bool ShowGenderless => _pk.Species != 0 && IsGenderPossible(2);

    /// <summary>성별이 정해진 종: 고를 수 없으니 글로만 보여 줌</summary>
    public string FixedGenderText => _pk.PersonalInfo switch
    {
        { Genderless: true } => "무성 (성별이 없는 포켓몬)",
        { OnlyMale: true } => "수컷만 있는 포켓몬",
        { OnlyFemale: true } => "암컷만 있는 포켓몬",
        _ => "",
    };

    /// <summary>이 종(폼)이 가질 수 있는 성별인지. 성별이 있는 종은 ♂/♀ 만, 무성인 종은 무성만.</summary>
    public bool IsGenderPossible(byte g)
    {
        var pi = _pk.PersonalInfo;
        if (pi.Genderless) return g == 2;
        if (pi.OnlyMale) return g == 0;
        if (pi.OnlyFemale) return g == 1;
        return g is 0 or 1;
    }

    /// <summary>
    /// 성별 바꾸기. 불가능한 성별(예: 성별 있는 종의 '무성')은 받지 않아요.
    /// PKHeX 는 1·2세대에서 공격 개체값을, 3~5세대에서 PID 를 '그 성별이 나올 때까지' 무작위로 다시 뽑는데,
    /// 나올 수 없는 성별을 주면 그 반복이 끝나지 않아 앱이 멈추고 강제 종료 창이 떠요.
    /// </summary>
    private void SetGender(byte g)
    {
        if (_loading || _pk.Gender == g) return;
        if (!IsGenderPossible(g))
        {
            // 화면의 선택 상태를 실제 값으로 되돌림 (바인딩 도중이라 한 박자 늦게)
            Dispatcher.UIThread.Post(NotifyGender);
            return;
        }
        _pk.SetSaneGender(g);
        Touch();
    }

    private void NotifyGender()
    {
        OnPropertyChanged(nameof(Gender));
        OnPropertyChanged(nameof(IsMale));
        OnPropertyChanged(nameof(IsFemale));
        OnPropertyChanged(nameof(IsGenderless));
        OnPropertyChanged(nameof(CanChangeGender));
    }

    /// <summary>
    /// 지금 성별이 이 종(폼)에서 불가능하면(종·폼을 바꿨거나 원래 데이터가 어긋난 경우) 가능한 성별로 맞춤.
    /// 4·5세대처럼 성별이 PID 와 묶인 형식은 PID 를 바꾸지 않고 PID 가 가리키는 성별로 맞춰서 이로치 등을 지켜요.
    /// (1~3세대는 성별을 개체값/PID 로 계산하므로 항상 가능한 값이라 할 일이 없음)
    /// </summary>
    private void FixGender()
    {
        if (_pk.Species == 0 || _pk.Format <= 2 || IsGenderPossible(_pk.Gender))
            return;
        var sane = _pk.GetSaneGender();
        if (IsGenderPossible(sane))
            _pk.Gender = sane;
    }

    // PID / 이로치
    public string PID
    {
        get => _pk.PID.ToString("X8");
        set
        {
            if (_loading) return;
            if (uint.TryParse(value, System.Globalization.NumberStyles.HexNumber, null, out var v) && v != _pk.PID)
            {
                _pk.PID = v;
                if (_pk.Format >= 6 && _pk.Generation is 3 or 4 or 5)
                    _pk.EncryptionConstant = v;
                Touch();
            }
        }
    }

    public string EncryptionConstant
    {
        get => _pk.EncryptionConstant.ToString("X8");
        set
        {
            if (_loading) return;
            if (uint.TryParse(value, System.Globalization.NumberStyles.HexNumber, null, out var v))
            {
                _pk.EncryptionConstant = v;
                Touch();
            }
        }
    }

    public bool IsShiny => _pk.IsShiny;

    [RelayCommand]
    private void ToggleShiny()
    {
        FixGender(); // 3~5세대 이로치 PID 찾기도 성별을 조건으로 써서, 불가능한 성별이면 멈춤
        _pk.SetIsShiny(!_pk.IsShiny);
        Touch();
    }

    /// <summary>
    /// 암호화 상수 다시 뽑기. 적법성 최우선:
    /// 3~5세대 출신은 PID 와 같은 값으로, 그 외엔 PKHeX 규칙(개무소 진화 분기 등)에 맞춰 뽑고,
    /// 원래 적법했는데 바꾼 뒤 부적법해지면(고정 EC 배포·특수 인카운터 등) 되돌려요.
    /// </summary>
    [RelayCommand]
    private void RandomizeEC()
    {
        var old = _pk.EncryptionConstant;
        var wasValid = new LegalityAnalysis(_pk).Valid;
        _pk.SetRandomEC();
        if (wasValid && _pk.EncryptionConstant != old)
        {
            for (int i = 0; i < 8 && !new LegalityAnalysis(_pk).Valid; i++)
                _pk.SetRandomEC();
            if (!new LegalityAnalysis(_pk).Valid)
            {
                _pk.EncryptionConstant = old;
                _main.Toast("이 포켓몬은 암호화 상수가 고정이라 바꾸면 부적법해져요. 원래 값으로 유지했어요.", true);
                Touch();
                return;
            }
        }
        if (_pk.EncryptionConstant == old)
            _main.Toast(_pk.Generation is 3 or 4 or 5 ? "3~5세대 출신은 암호화 상수가 PID 와 같아야 해서 그대로예요." : "암호화 상수를 그대로 유지했어요.");
        Touch();
    }

    [RelayCommand]
    private void RandomizePID()
    {
        FixGender();
        _pk.SetPIDGender(_pk.Gender);
        Touch();
    }

    // ───────── 능력치 ─────────
    public ObservableCollection<StatRowViewModel> Stats { get; }
    public int MaxIV => _pk.MaxIV;
    public int MaxEV => _pk.MaxEV;
    public int IVTotal => _pk.IVTotal;
    public int EVTotal => _pk.EVTotal;
    // ───────── 잠재파워 (2~7세대, 레츠고 제외) ─────────
    public bool HasHiddenPower => _pk.Species != 0 && _pk.Format is >= 2 and <= 7 && _pk is not PB7;

    public string HiddenPower
    {
        get
        {
            if (!HasHiddenPower) return "";
            Span<int> ivs = stackalloc int[6];
            _pk.GetIVs(ivs);
            var t = Core.HiddenPower.GetType(ivs, _pk.Context);
            return $"잠재파워: {HiddenPowerNames[t]} · 위력 {HiddenPowerPower(ivs)}";
        }
    }

    /// <summary>잠재파워 위력: 2세대 31~70, 3~5세대 30~70, 6세대 이후 60 고정.</summary>
    private int HiddenPowerPower(ReadOnlySpan<int> ivs)
    {
        if (_pk.Context.IsEraGameBoy)
        {
            // DV 순서: HP, 공격, 방어, 스피드, 특수, 특수 (0x8 비트 = 상위 비트)
            int x = ((ivs[4] >> 3) & 1) | (((ivs[3] >> 3) & 1) << 1) | (((ivs[2] >> 3) & 1) << 2) | (((ivs[1] >> 3) & 1) << 3);
            return ((5 * x) + (ivs[4] & 3)) / 2 + 31;
        }
        if (_pk.Format >= 6) return 60;
        int sum = 0;
        for (int i = 0; i < 6; i++) sum |= ((ivs[i] >> 1) & 1) << i;
        return (sum * 40 / 63) + 30;
    }

    /// <summary>잠재파워 타입 이름 (노말·페어리는 잠재파워로 나올 수 없어서 16종)</summary>
    private static readonly string[] HiddenPowerNames =
        ["격투", "비행", "독", "땅", "바위", "벌레", "고스트", "강철", "불", "물", "풀", "전기", "에스퍼", "얼음", "드래곤", "악"];

    public IReadOnlyList<ComboItem> HiddenPowerTypeList { get; } =
        HiddenPowerNames.Select((n, i) => new ComboItem(n, i)).ToArray();

    public ComboItem? HiddenPowerType
    {
        get
        {
            if (!HasHiddenPower) return null;
            Span<int> ivs = stackalloc int[6];
            _pk.GetIVs(ivs);
            return Find(HiddenPowerTypeList, Core.HiddenPower.GetType(ivs, _pk.Context));
        }
        set
        {
            if (_loading || value is null || !HasHiddenPower) return;
            Span<int> cur = stackalloc int[6];
            _pk.GetIVs(cur);
            if (Core.HiddenPower.GetType(cur, _pk.Context) == value.Value)
                return; // 화면 갱신으로 같은 타입이 다시 들어올 때는 개체값을 건드리지 않음
            ApplyHiddenPower(value.Value);
        }
    }

    /// <summary>
    /// 고른 잠재파워 타입에서 가능한 '최대 개체값'으로 맞추기.
    /// 스피드 31 은 항상 유지하고, 그 안에서 31 개수가 가장 많은 조합 → 같으면 특공 > HP > 특방 > 방어 > 공격 순으로 31을 남김.
    /// (예: 얼음 31/30/30/31/31/31, 비행 30/30/30/30/30/31)
    /// 3·4세대 출신처럼 개체값이 PID 와 묶여 있으면 바꾸는 순간 부적법이 되므로 되돌려요.
    /// </summary>
    private void ApplyHiddenPower(int type)
    {
        var old = new int[6];
        _pk.GetIVs(old);
        var wasValid = new LegalityAnalysis(_pk).Valid;

        var ivs = BestHiddenPowerIVs(type, _pk.Context, _pk.MaxIV);
        _pk.SetIVs(ivs);

        var nowValid = new LegalityAnalysis(_pk).Valid;
        if (wasValid && !nowValid)
        {
            _pk.SetIVs(old);
            var why = _pk.Generation is 3 or 4 ? "3·4세대 출신은 개체값이 PID 와 묶여 있어서"
                : _pk.Context.IsEraGameBoy ? "1·2세대는 개체값이 성별·이로치와 묶여 있어서"
                : "이 포켓몬은 개체값이 고정된 만남이라";
            _main.Toast($"{why} 바꾸면 부적법해져요. 원래 개체값으로 유지했어요.", true);
            Touch(nameof(HiddenPowerType));
            return;
        }
        Touch(nameof(HiddenPowerType));
        Span<int> now = stackalloc int[6];
        _pk.GetIVs(now);
        var note = !_pk.Context.IsEraGameBoy && HiddenPowerNeedsEvenSpeed(type) ? " · 이 타입은 스피드가 짝수여야 해서 30이에요" : "";
        _main.Toast($"잠재파워 {HiddenPowerNames[type]}: {string.Join("/", DisplayOrder(now))} (HP/공/방/특공/특방/스핏){note}");
    }

    private static IEnumerable<int> DisplayOrder(ReadOnlySpan<int> v) => [v[0], v[1], v[2], v[4], v[5], v[3]];

    /// <summary>내부 순서(HP, 공격, 방어, 스피드, 특공, 특방) 개체값.</summary>
    public static int[] BestHiddenPowerIVs(int type, EntityContext context, int maxIV)
    {
        if (context.IsEraGameBoy)
        {
            // 2세대: 공격·방어 DV 의 아래 2비트로 타입이 정해짐. 나머지는 15 유지 (위력도 최대).
            var gb = new[] { 15, 15, 15, 15, 15, 15 };
            Core.HiddenPower.SetIVs(type, gb, context);
            return gb;
        }

        // 3세대 이후: 각 개체값 마지막 비트 6개로 타입 결정, 31/30 은 위력도 최대(70)
        // 격투·바위·불꽃·에스퍼는 수식상 스피드가 짝수(30)여야만 나와서, 그때만 스피드 30을 허용해요.
        int best = PickHiddenPowerBits(type, keepSpeed: true);
        if (best < 0)
            best = PickHiddenPowerBits(type, keepSpeed: false);
        var ivs = new int[6];
        for (int i = 0; i < 6; i++)
            ivs[i] = maxIV - 1 + ((best >> i) & 1);
        return ivs;
    }

    /// <summary>스피드 31 유지(가능하면) → 31 개수 최대 → 특공 > HP > 특방 > 방어 > 공격 순으로 31.</summary>
    private static int PickHiddenPowerBits(int type, bool keepSpeed)
    {
        int[] tieOrder = [3, 4, 0, 5, 2, 1]; // 스피드, 특공, HP, 특방, 방어, 공격
        int best = -1, bestScore = -1;
        for (int bits = 0; bits < 64; bits++)
        {
            if (bits * 15 / 63 != type) continue;
            if (keepSpeed && ((bits >> 3) & 1) == 0) continue;
            int score = System.Numerics.BitOperations.PopCount((uint)bits) * 1000;
            for (int k = 0; k < tieOrder.Length; k++)
                if (((bits >> tieOrder[k]) & 1) != 0) score += 1 << (tieOrder.Length - k);
            if (score > bestScore) { bestScore = score; best = bits; }
        }
        return best;
    }

    /// <summary>스피드 31 로는 만들 수 없는 잠재파워 타입 (격투·바위·불꽃·에스퍼).</summary>
    public static bool HiddenPowerNeedsEvenSpeed(int type) => PickHiddenPowerBits(type, keepSpeed: true) < 0;

    public bool HasTeraType => _pk is ITeraType;
    public ComboItem? TeraType
    {
        get => _pk is ITeraType t ? Find(TeraTypeList, (int)t.TeraTypeOriginal) : null;
        set
        {
            if (_loading || value is null || _pk is not ITeraType t) return;
            t.TeraTypeOriginal = (MoveType)value.Value;
            t.TeraTypeOverride = (MoveType)TeraTypeUtil.OverrideNone;
            Touch(nameof(TeraType));
        }
    }

    // ───────── 대단한 특훈 (7세대 ~ Z-A) ─────────
    public bool HasHyperTrain => _pk is IHyperTrain;
    public int HyperTrainMinLevel => Math.Min(_pk.Context.GetHyperTrainMinLevel(), 100); // 레츠고는 Core 값이 101(=불가 표기)이라 100으로
    public string HyperTrainInfo => HasHyperTrain
        ? $"대단한 특훈: 레벨 {HyperTrainMinLevel} 이상에서 가능 · 특훈한 능력은 개체값 31로 계산돼요"
        : "";

    [RelayCommand]
    private void SuggestHyperTrain()
    {
        if (_pk is not IHyperTrain) return;
        if (_pk.CurrentLevel < HyperTrainMinLevel)
        {
            _main.Toast($"대단한 특훈은 레벨 {HyperTrainMinLevel} 이상부터 할 수 있어요.", true);
            return;
        }
        _pk.SetSuggestedHyperTrainingData(); // PKHeX 추천: 31이 아닌 능력만 (낮게 맞춘 공격/스피드는 유지)
        Touch();
    }

    [RelayCommand]
    private void ClearHyperTrain()
    {
        if (_pk is not IHyperTrain t) return;
        t.HyperTrainClear();
        Touch();
    }

    [RelayCommand]
    private void MaxIVs()
    {
        Span<int> ivs = stackalloc int[6];
        ivs.Fill(_pk.MaxIV);
        _pk.SetIVs(ivs);
        Touch();
    }

    /// <summary>1·2세대 노력치(경험치) 모두 최대 65535. 바꾼 뒤 부적법해지면 되돌려요.</summary>
    public bool IsGameBoyEV => Fmt <= 2 && _pk.Species != 0;

    [RelayCommand]
    private void MaxEVsGB()
    {
        if (!IsGameBoyEV) return;
        Span<int> old = stackalloc int[6];
        _pk.GetEVs(old);
        var wasValid = new LegalityAnalysis(_pk).Valid;
        Span<int> evs = stackalloc int[6];
        evs.Fill(_pk.MaxEV);
        _pk.SetEVs(evs);
        if (wasValid && !new LegalityAnalysis(_pk).Valid)
        {
            _pk.SetEVs(old);
            _main.Toast("이 포켓몬은 노력치를 최대로 하면 부적법해져요. 원래 값으로 유지했어요.", true);
        }
        Touch();
    }

    [RelayCommand]
    private void ClearEVs()
    {
        Span<int> evs = stackalloc int[6];
        _pk.SetEVs(evs);
        Touch();
    }

    // ───────── 기술 ─────────
    public ObservableCollection<MoveSlotViewModel> Moves { get; }
    public ObservableCollection<MoveSlotViewModel> Relearn { get; }
    public bool HasRelearn => _pk.Format >= 6;

    [RelayCommand]
    private void SuggestMoves()
    {
        if (_pk.Species == 0) return;
        _pk.SetMoveset();
        _pk.HealPP();
        foreach (var m in Moves) m.Refresh();
        Touch();
    }

    [RelayCommand]
    private void SuggestRelearn()
    {
        if (_pk.Species == 0 || _pk.Format < 6) return;
        var la = new LegalityAnalysis(_pk);
        Span<ushort> moves = stackalloc ushort[4];
        la.GetSuggestedRelearnMoves(moves);
        _pk.SetRelearnMoves(moves);
        foreach (var m in Relearn) m.Refresh();
        Touch();
    }

    // ───────── 트레이너 / 만난 곳 ─────────
    public string OriginalTrainer
    {
        get => _pk.OriginalTrainerName;
        set
        {
            if (_loading || value == _pk.OriginalTrainerName) return;
            _pk.OriginalTrainerName = value;
            Touch(nameof(OriginalTrainer));
        }
    }

    public uint DisplayTID
    {
        get => _pk.DisplayTID;
        set { if (_loading) return; _pk.DisplayTID = value; Touch(nameof(DisplayTID)); }
    }

    public uint DisplaySID
    {
        get => _pk.DisplaySID;
        set { if (_loading) return; _pk.DisplaySID = value; Touch(nameof(DisplaySID)); }
    }

    public bool OTMale
    {
        get => !OTFemale;
        set { if (value) OTFemale = false; }
    }

    public bool OTFemale
    {
        get => _pk.OriginalTrainerGender == 1;
        set { if (_loading) return; _pk.OriginalTrainerGender = (byte)(value ? 1 : 0); Touch(nameof(OTFemale), nameof(OTMale)); }
    }

    public ComboItem? Version
    {
        get => Find(VersionList, (int)_pk.Version);
        set
        {
            if (_loading || value is null) return;
            _pk.Version = (GameVersion)value.Value;
            OnPropertyChanged(nameof(MetLocationList));
            OnPropertyChanged(nameof(MetLocation));
            Touch(nameof(Version));
        }
    }

    public ComboItem? MetLocation
    {
        get => Find(MetLocationList, _pk.MetLocation);
        set
        {
            if (_loading || value is null) return;
            _pk.MetLocation = (ushort)value.Value;
            Touch(nameof(MetLocation));
        }
    }

    public int MetLevel
    {
        get => _pk.MetLevel;
        set { if (_loading) return; _pk.MetLevel = (byte)Math.Clamp(value, 0, 100); Touch(nameof(MetLevel)); }
    }

    /// <summary>Avalonia 12 의 CalendarDatePicker.SelectedDate 는 DateTime? 이에요 (DateTimeOffset 이면 변환 오류 문구가 떠요).</summary>
    public DateTime? MetDate
    {
        get => _pk.MetDate is { } d ? d.ToDateTime(TimeOnly.MinValue) : null;
        set
        {
            if (_loading || value is null) return;
            _pk.MetDate = DateOnly.FromDateTime(value.Value.Date);
            Touch(nameof(MetDate));
        }
    }

    [RelayCommand]
    private void ApplySaveTrainer()
    {
        if (Sav is not { } sav) return;
        _pk.OriginalTrainerName = sav.OT;
        _pk.OriginalTrainerGender = sav.Gender;
        _pk.ID32 = sav.ID32;
        if (_pk.Language == 0) _pk.Language = sav.Language;
        IsModified = true;
        OnPropertyChanged(string.Empty);
        RefreshDerived();
    }

    // ───────── ALM ─────────
    [RelayCommand]
    private async Task Legalize()
    {
        if (_pk.Species == 0) return;
        IsBusy = true;
        try
        {
            ITrainerInfo tr = Sav ?? TrainerSettings.GetSavedTrainerData(_pk.Context);
            var src = _pk.Clone();
            var result = await Task.Run(() => tr.Legalize(src));
            // 적법화해도 손에 든 포켓몬은 같은 포켓몬이라 꺼내 온 칸은 그대로, 고친 것으로 표시
            var origin = Origin;
            Load(result, origin);
            IsModified = true;
            _main.Toast(new LegalityAnalysis(result).Valid ? "ALM 적법화 완료!" : "적법화를 시도했지만 아직 부적법 항목이 있어요.");
        }
        catch (MissingMethodException)
        {
            _main.Toast("적법화 실패: PKHeX 와 ALM 버전이 맞지 않아요. 앱 업데이트가 필요해요.", true);
        }
        catch (Exception ex)
        {
            _main.Toast("적법화 실패: " + ex.Message, true);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private void SetAllRibbons()
    {
        if (_pk.Species == 0) return;
        RibbonApplicator.SetAllValidRibbons(_pk);
        Touch();
        _main.Toast("달 수 있는 적법한 리본을 모두 달았어요.");
    }

    [RelayCommand]
    private void RemoveRibbons()
    {
        if (_pk.Species == 0) return;
        RibbonApplicator.RemoveAllValidRibbons(_pk);
        Touch();
        _main.Toast("리본을 모두 뗐어요.");
    }

    [RelayCommand]
    private async Task CopyShowdown()
    {
        if (_pk.Species == 0) return;
        var text = ShowdownParsing.GetShowdownText(_pk, new BattleTemplateExportSettings(PKHeXRuntime.Language));
        await _main.Files.SetClipboardAsync(text);
        _main.Toast("쇼다운 세트를 클립보드에 복사했어요.");
    }

    [RelayCommand]
    private void Reset()
    {
        if (Sav is { } sav) Load(sav.BlankPKM);
    }
}

/// <summary>능력치 1줄 (HP/공격/…): 종족값, 개체값, 노력치, 실수치</summary>
public sealed class StatRowViewModel(EditorViewModel owner, int index, string name) : ObservableObject
{
    // PKHeX 내부 순서: HP, 공격, 방어, 스피드, 특공, 특방  /  화면 순서: HP, 공격, 방어, 특공, 특방, 스피드
    private static readonly int[] DisplayToInternal = [0, 1, 2, 4, 5, 3];

    public static IEnumerable<StatRowViewModel> CreateAll(EditorViewModel o)
    {
        string[] names = ["HP", "공격", "방어", "특공", "특방", "스피드"];
        for (int i = 0; i < 6; i++)
            yield return new StatRowViewModel(o, DisplayToInternal[i], names[i]);
    }

    private PKM Pk => owner.Entity;
    public string Name => name;

    public int Base => index switch
    {
        0 => Pk.PersonalInfo.HP, 1 => Pk.PersonalInfo.ATK, 2 => Pk.PersonalInfo.DEF,
        3 => Pk.PersonalInfo.SPE, 4 => Pk.PersonalInfo.SPA, _ => Pk.PersonalInfo.SPD,
    };

    public int IV
    {
        get => Pk.GetIV(index);
        set
        {
            if (owner.IsLoading) return;
            value = Math.Clamp(value, 0, Pk.MaxIV);
            switch (index)
            {
                case 0: Pk.IV_HP = value; break;
                case 1: Pk.IV_ATK = value; break;
                case 2: Pk.IV_DEF = value; break;
                case 3: Pk.IV_SPE = value; break;
                case 4: Pk.IV_SPA = value; break;
                default: Pk.IV_SPD = value; break;
            }
            owner.Touch();
        }
    }

    public int EV
    {
        get => Pk.GetEV(index);
        set
        {
            if (owner.IsLoading) return;
            value = Math.Clamp(value, 0, Pk.MaxEV);
            switch (index)
            {
                case 0: Pk.EV_HP = value; break;
                case 1: Pk.EV_ATK = value; break;
                case 2: Pk.EV_DEF = value; break;
                case 3: Pk.EV_SPE = value; break;
                case 4: Pk.EV_SPA = value; break;
                default: Pk.EV_SPD = value; break;
            }
            owner.Touch();
        }
    }

    public int Total => index switch
    {
        0 => Pk.Stat_HPMax, 1 => Pk.Stat_ATK, 2 => Pk.Stat_DEF,
        3 => Pk.Stat_SPE, 4 => Pk.Stat_SPA, _ => Pk.Stat_SPD,
    };

    /// <summary>성격 보정: +1 상승, -1 하락, 0 무보정</summary>
    public int NatureMod
    {
        get
        {
            if (index == 0) return 0;
            var n = (int)Pk.StatAlignment;
            if (n >= 25) return 0;
            int up = n / 5, down = n % 5;
            if (up == down) return 0;
            int stat = index switch { 1 => 0, 2 => 1, 3 => 2, 4 => 3, _ => 4 }; // 공,방,스,특공,특방
            return stat == up ? 1 : stat == down ? -1 : 0;
        }
    }

    // 대단한 특훈 (PKHeX 내부 순서와 같은 인덱스)
    public bool HasHyperTrain => Pk is IHyperTrain;
    public bool IsHyperTrained
    {
        get => Pk is IHyperTrain t && t.IsHyperTrained(index);
        set
        {
            if (owner.IsLoading || Pk is not IHyperTrain t || t.IsHyperTrained(index) == value) return;
            t.HyperTrainInvert(index);
            owner.Touch();
        }
    }

    public bool IsUp => NatureMod > 0;
    public bool IsDown => NatureMod < 0;
    public double BaseRatio => Math.Min(1.0, Base / 200.0);

    public void Refresh() => OnPropertyChanged(string.Empty);
}

/// <summary>기술 1칸</summary>
public sealed partial class MoveSlotViewModel(EditorViewModel owner, int index, bool relearn) : ObservableObject
{
    private PKM Pk => owner.Entity;
    public string Label => relearn ? $"떠올리기 {index + 1}" : $"기술 {index + 1}";

    public ComboItem? Move
    {
        get
        {
            var id = relearn ? Pk.GetRelearnMove(index) : Pk.GetMove(index);
            foreach (var m in owner.MoveList)
                if (m.Value == id) return m;
            return null;
        }
        set
        {
            if (owner.IsLoading || value is null) return;
            if (relearn)
            {
                Pk.SetRelearnMove(index, (ushort)value.Value);
            }
            else
            {
                Pk.SetMove(index, (ushort)value.Value);
                Pk.HealPPIndex(index);
            }
            Refresh();
            owner.Touch();
        }
    }

    public int PPUps
    {
        get => relearn ? 0 : index switch { 0 => Pk.Move1_PPUps, 1 => Pk.Move2_PPUps, 2 => Pk.Move3_PPUps, _ => Pk.Move4_PPUps };
        set
        {
            if (owner.IsLoading || relearn) return;
            value = Math.Clamp(value, 0, 3);
            switch (index)
            {
                case 0: Pk.Move1_PPUps = value; break;
                case 1: Pk.Move2_PPUps = value; break;
                case 2: Pk.Move3_PPUps = value; break;
                default: Pk.Move4_PPUps = value; break;
            }
            Pk.HealPPIndex(index);
            Refresh();
            owner.Touch();
        }
    }

    public int PP => relearn ? 0 : Pk.GetMovePP(Pk.GetMove(index), PPUps);
    public bool ShowPP => !relearn && Pk.GetMove(index) != 0;
    public string PPText => PPUps > 0 ? $"PP {PP}  (+{PPUps})" : $"PP {PP}";

    /// <summary>포인트업 0→1→2→3→0</summary>
    [CommunityToolkit.Mvvm.Input.RelayCommand]
    private void CyclePPUps() => PPUps = (PPUps + 1) % 4;

    public void Refresh() => OnPropertyChanged(string.Empty);
}
