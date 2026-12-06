using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;
using Avalonia.Styling;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PKHeX.Core;
using PKHeX.Mobile.Controls;
using PKHeX.Mobile.Services;

namespace PKHeX.Mobile.ViewModels;

/// <summary>앱의 큰 공간. 폰은 아래 도크, 태블릿은 왼쪽 레일로 오가요.</summary>
public enum Space { Box, Create, Save, Live, Settings }

/// <summary>화면 배치: 폰(한 화면씩) / 가로 2단(가운데 공간 | 오른쪽 편집기) / 세로 2단(위 공간, 아래 편집기)</summary>
public enum LayoutMode { Phone, Columns, Rows }

public sealed record BlankGame(string Name, GameVersion Version);

public sealed partial class MainViewModel : ViewModelBase
{
    public AppSettings Settings { get; } = AppSettings.Load();
    public FileService Files { get; } = new();

    public BoxViewModel Box { get; }
    public EditorViewModel Editor { get; }
    public LiveHexViewModel Live { get; }
    public ToolsViewModel Tools { get; }
    public BagViewModel Bag { get; }
    public DexViewModel Dex { get; }
    public GiftDbViewModel Gifts { get; }
    public EncounterDbViewModel Encounters { get; }

    public PickerViewModel Picker { get; } = new();
    public ConfirmViewModel Confirm { get; } = new();
    public ActionSheetViewModel Sheet { get; } = new();

    public MainViewModel()
    {
        Box = new BoxViewModel(this);
        Editor = new EditorViewModel(this);
        Live = new LiveHexViewModel(this);
        Tools = new ToolsViewModel(this);
        Bag = new BagViewModel(this);
        Dex = new DexViewModel(this);
        Gifts = new GiftDbViewModel(this);
        Encounters = new EncounterDbViewModel(this);

        PickerService.Handler = Picker.OpenAsync;
        LoadCustomBackground();

        // 어느 공간에서 돌든 오래 걸리는 작업은 위쪽 진행 막대로 보여 줌
        foreach (INotifyPropertyChanged src in new INotifyPropertyChanged[] { Editor, Tools, Live, Encounters, Gifts })
            src.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName is "IsBusy" or "IsSearching" or "IsLoading" or "Progress" or "Status")
                    UpdateBusy();
            };
        _ = InitAsync();
    }

    private async Task InitAsync()
    {
        IsReady = false;
        await PKHeXRuntime.InitializeAsync();
        IsReady = true;
        Box.Refresh();
        Editor.Load(EntityBlank.GetBlank(EntityContext.Gen9));
        if (Services.CrashLog.TakeUnseen() is { } last)
            Toast("지난번에 앱이 갑자기 꺼졌어요. 기록: " + last, true);
    }

    [ObservableProperty] private bool _isReady;

    // ───────── 세이브 ─────────
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSave), nameof(NoSave), nameof(SaveTitle), nameof(SaveSubtitle), nameof(SaveFileName))]
    private SaveFile? _sav;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SaveTitle))]
    private bool _isDirty;

    private IStorageFile? _sourceFile;
    private string _sourceName = "";

    public bool HasSave => Sav is not null;
    public bool NoSave => Sav is null;

    /// <summary>위쪽 막대 큰 글씨: 게임 이름</summary>
    public string SaveTitle => Sav is { } s ? PKHeXRuntime.GetVersionName(s.Version) : "PKHeX Mobile";

    /// <summary>위쪽 막대 작은 글씨: 트레이너</summary>
    public string SaveSubtitle => Sav is { } s ? $"{s.OT}  ({s.DisplayTID:000000})" : "세이브를 열면 시작해요";

    public string SaveFileName => Sav is null ? "" : _sourceName;
    public bool HasSourceFile => _sourceFile is not null;

    public void SetSave(SaveFile sav, IStorageFile? file, string name)
    {
        PKHeXRuntime.OnSaveLoaded(sav);
        PickerService.Context = sav.Context;
        _sourceFile = file;
        _sourceName = name;
        Sav = sav;
        IsDirty = false;
        Box.ShowParty = false;
        Box.CancelModes();
        Box.Reload();
        Live.OnSaveChanged();
        Tools.OnSaveChanged();
        Bag.Reload();
        Dex.Reload();
        Gifts.OnSaveChanged();
        Encounters.OnSaveChanged();
        if (Space == Space.Create && CreateTab == 2) _ = Gifts.EnsureLoadedAsync();
        Editor.Load(sav.BlankPKM);
        OnPropertyChanged(nameof(SaveTitle));
        OnPropertyChanged(nameof(SaveSubtitle));
        OnPropertyChanged(nameof(SaveFileName));
        OnPropertyChanged(nameof(HasSourceFile));
    }

    public void MarkDirty() => IsDirty = true;
    public void OnBoxChanged(int box) => Live.OnBoxChanged(box);

    [RelayCommand]
    private async Task OpenSave()
    {
        try
        {
            var f = await Files.OpenAsync("세이브 파일 열기");
            if (f is null) return;
            var sav = await Task.Run(() => SaveUtil.GetSaveFile(f.Data, f.Name));
            if (sav is null)
            {
                // 세이브가 아니면 포켓몬 파일(pk*) 로 시도
                if (FileUtil.TryGetPKM(f.Data, out var pk, Path.GetExtension(f.Name), Sav))
                {
                    LoadEntity(pk);
                    return;
                }
                Toast("세이브도 포켓몬 파일도 아니에요. 다른 파일을 골라 주세요.", true);
                return;
            }
            SetSave(sav, f.File, f.Name);
            Space = Space.Box;
            Toast($"{PKHeXRuntime.GetVersionName(sav.Version)} 세이브를 열었어요.");
        }
        catch (Exception ex)
        {
            Toast("열지 못했어요: " + ex.Message, true);
        }
    }

    private void LoadEntity(PKM pk)
    {
        if (Sav is { } sav)
        {
            var converted = EntityConverter.ConvertToType(pk, sav.PKMType, out _);
            if (converted is not null)
            {
                sav.AdaptToSaveFile(converted);
                pk = converted;
            }
        }
        Editor.Load(pk);
        ShowEditor();
        Toast("포켓몬 파일을 손에 들었어요.");
    }

    [RelayCommand]
    private async Task SaveFile()
    {
        if (Sav is not { } sav) return;
        try
        {
            var data = sav.Write();
            if (_sourceFile is not null)
            {
                await FileService.WriteAsync(_sourceFile, data);
                IsDirty = false;
                Toast("세이브를 저장했어요.");
            }
            else
            {
                await SaveAs();
            }
        }
        catch (Exception ex)
        {
            Toast("저장하지 못했어요: " + ex.Message + " — '다른 이름으로 저장'을 써 보세요.", true);
        }
    }

    [RelayCommand]
    private async Task SaveAs()
    {
        if (Sav is not { } sav) return;
        try
        {
            var name = string.IsNullOrEmpty(sav.Metadata.FileName) ? "main" : sav.Metadata.FileName;
            var file = await Files.SaveAsAsync("세이브 내보내기", name, sav.Write());
            if (file is null) return;
            _sourceFile = file;
            _sourceName = file.Name;
            IsDirty = false;
            OnPropertyChanged(nameof(SaveFileName));
            OnPropertyChanged(nameof(HasSourceFile));
            Toast("세이브를 내보냈어요.");
        }
        catch (Exception ex)
        {
            Toast("내보내지 못했어요: " + ex.Message, true);
        }
    }

    [RelayCommand]
    private async Task ExportEntity()
    {
        var pk = Editor.Export();
        if (pk.Species == 0) return;
        try
        {
            var name = PathUtil.CleanFileName(pk.FileName);
            var data = new byte[pk.SIZE_PARTY];
            pk.WriteDecryptedDataParty(data);
            if (await Files.SaveAsAsync("포켓몬 파일로 내보내기", name, data) is not null)
                Toast("포켓몬 파일로 내보냈어요.");
        }
        catch (Exception ex)
        {
            Toast("내보내지 못했어요: " + ex.Message, true);
        }
    }

    public IReadOnlyList<BlankGame> BlankGames { get; } =
    [
        new("레전즈 Z-A", GameVersion.ZA),
        new("스칼렛", GameVersion.SL),
        new("바이올렛", GameVersion.VL),
        new("레전드 아르세우스", GameVersion.PLA),
        new("브릴리언트 다이아몬드", GameVersion.BD),
        new("샤이닝 펄", GameVersion.SP),
        new("소드", GameVersion.SW),
        new("실드", GameVersion.SH),
        new("레츠고 피카츄", GameVersion.GP),
        new("레츠고 이브이", GameVersion.GE),
        new("울트라썬", GameVersion.US),
        new("울트라문", GameVersion.UM),
        new("썬", GameVersion.SN),
        new("문", GameVersion.MN),
        new("오메가루비", GameVersion.OR),
        new("알파사파이어", GameVersion.AS),
        new("X", GameVersion.X),
        new("Y", GameVersion.Y),
        new("파이어레드", GameVersion.FR),
        new("리프그린", GameVersion.LG),
    ];

    [RelayCommand]
    private void NewBlank(BlankGame game)
    {
        var sav = BlankSaveFile.Get(game.Version, "PKHeX", LanguageID.Korean);
        SetSave(sav, null, $"새 세이브 ({game.Name})");
        Space = Space.Box;
        Toast($"{game.Name} 빈 세이브를 만들었어요. 저장하려면 '다른 이름으로 저장'을 눌러 주세요.");
    }

    [RelayCommand]
    private void ShowNewSaveSheet() =>
        Sheet.Show("새 세이브 만들기", BlankGames.Select(g => new SheetAction(g.Name, "G.FileNew", () => NewBlank(g))),
            "빈 세이브에 포켓몬을 채워서 쓰거나, LiveHeX 로 게임에 바로 보낼 때 써요.");

    // ───────── 공간 이동 ─────────
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsBoxSpace), nameof(IsCreateSpace), nameof(IsSaveSpace), nameof(IsLiveSpace), nameof(IsSettingsSpace), nameof(SpaceTitle))]
    private Space _space = Space.Box;

    public bool IsBoxSpace { get => Space == Space.Box; set { if (value) Go(Space.Box); } }
    public bool IsCreateSpace { get => Space == Space.Create; set { if (value) Go(Space.Create); } }
    public bool IsSaveSpace { get => Space == Space.Save; set { if (value) Go(Space.Save); } }
    public bool IsLiveSpace { get => Space == Space.Live; set { if (value) Go(Space.Live); } }
    public bool IsSettingsSpace { get => Space == Space.Settings; set { if (value) Go(Space.Settings); } }

    public string SpaceTitle => Space switch
    {
        Space.Create => "만들기",
        Space.Save => "세이브",
        Space.Live => "LiveHeX",
        Space.Settings => "설정",
        _ => "박스",
    };

    private void Go(Space space)
    {
        Space = space;
        if (IsPhone) IsEditorOpen = false;
    }

    [RelayCommand]
    private void Navigate(Space space) => Go(space);

    partial void OnSpaceChanged(Space value)
    {
        if (value == Space.Create && CreateTab == 2) _ = Gifts.EnsureLoadedAsync();
    }

    /// <summary>만들기 공간 안의 탭: 0 쇼다운, 1 만남, 2 이벤트, 3 도감 채우기</summary>
    [ObservableProperty] private int _createTab;

    partial void OnCreateTabChanged(int value)
    {
        if (value == 2) _ = Gifts.EnsureLoadedAsync();
    }

    /// <summary>세이브 공간 안의 탭: 0 파일·트레이너, 1 가방, 2 도감</summary>
    [ObservableProperty] private int _saveTab;

    // ───────── 편집기 (폰: 위에 덮는 화면 / 태블릿: 늘 보임) ─────────
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowDock), nameof(EditorVisible), nameof(SpaceVisible))]
    private bool _isEditorOpen;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsPhone), nameof(IsWide), nameof(IsColumns), nameof(IsRows), nameof(ShowDock), nameof(EditorVisible), nameof(SpaceVisible))]
    private LayoutMode _layout = LayoutMode.Phone;

    public bool IsPhone => Layout == LayoutMode.Phone;
    public bool IsWide => Layout != LayoutMode.Phone;
    public bool IsColumns => Layout == LayoutMode.Columns;
    public bool IsRows => Layout == LayoutMode.Rows;
    public bool ShowDock => IsPhone && !IsEditorOpen;

    /// <summary>편집기가 보이는지: 태블릿은 늘, 폰은 열었을 때만</summary>
    public bool EditorVisible => IsWide || IsEditorOpen;

    /// <summary>공간(박스·만들기…)이 보이는지: 폰에서 편집기를 열면 가려요</summary>
    public bool SpaceVisible => IsWide || !IsEditorOpen;

    partial void OnLayoutChanged(LayoutMode value)
    {
        if (value != LayoutMode.Phone) IsEditorOpen = false;
    }

    public void ShowEditor()
    {
        if (IsPhone) IsEditorOpen = true;
    }

    [RelayCommand]
    private void OpenEditor() => ShowEditor();

    [RelayCommand]
    private void CloseEditor() => IsEditorOpen = false;

    /// <summary>
    /// 놓을 칸 고르기 시작: 박스 공간으로 가서 칸을 누르면 손에 든 포켓몬을 그 칸에 놓아요.
    /// </summary>
    public void BeginPlace()
    {
        if (Sav is null) { Toast("먼저 세이브를 열거나 새로 만들어 주세요.", true); return; }
        if (Editor.IsEmpty) { Toast("손에 든 포켓몬이 없어요.", true); return; }
        Space = Space.Box;
        IsEditorOpen = false;
        Box.BeginPlace();
    }

    /// <summary>안드로이드 뒤로 가기. 처리했으면 true (앱이 닫히지 않음).</summary>
    public bool GoBack()
    {
        if (Picker.IsOpen) { Picker.Cancel(); return true; }
        if (Confirm.IsOpen) { Confirm.Cancel(); return true; }
        if (Sheet.IsOpen) { Sheet.Close(); return true; }
        if (Box.PlaceMode || Box.MoveMode) { Box.CancelModes(); return true; }
        if (IsEditorOpen) { IsEditorOpen = false; return true; }
        if (Space != Space.Box) { Space = Space.Box; return true; }
        return false;
    }

    // ───────── 화면 모드 ─────────
    public int ThemeMode
    {
        get => Settings.ThemeMode;
        set
        {
            value = Math.Clamp(value, 0, 2);
            if (Settings.ThemeMode == value) return;
            Settings.ThemeMode = value;
            Settings.Save();
            ApplyTheme();
            OnPropertyChanged();
            OnPropertyChanged(nameof(IsThemeSystem));
            OnPropertyChanged(nameof(IsThemeLight));
            OnPropertyChanged(nameof(IsThemeDark));
        }
    }

    public bool IsThemeSystem { get => ThemeMode == 0; set { if (value) ThemeMode = 0; } }
    public bool IsThemeLight { get => ThemeMode == 1; set { if (value) ThemeMode = 1; } }
    public bool IsThemeDark { get => ThemeMode == 2; set { if (value) ThemeMode = 2; } }

    public void ApplyTheme()
    {
        if (Application.Current is not { } app) return;
        app.RequestedThemeVariant = Settings.ThemeMode switch
        {
            1 => ThemeVariant.Light,
            2 => ThemeVariant.Dark,
            _ => ThemeVariant.Default,
        };
    }

    // ───────── 배경 사진 ─────────
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasCustomBackground), nameof(ShowBackground))]
    private Bitmap? _customBackground;

    public bool HasCustomBackground => CustomBackground is not null;
    public bool ShowBackground => Settings.BackgroundMode == 2 && CustomBackground is not null;

    public bool UseBackground
    {
        get => Settings.BackgroundMode == 2;
        set
        {
            if (value && CustomBackground is null) { _ = PickBackground(); return; }
            Settings.BackgroundMode = value ? 2 : 0;
            Settings.Save();
            OnPropertyChanged();
            OnPropertyChanged(nameof(ShowBackground));
        }
    }

    public double BackgroundOpacity
    {
        get => Settings.BackgroundOpacity;
        set
        {
            value = Math.Clamp(value, 0.05, 0.9);
            if (Math.Abs(Settings.BackgroundOpacity - value) < 0.001) return;
            Settings.BackgroundOpacity = value;
            Settings.Save();
            OnPropertyChanged();
        }
    }

    private void LoadCustomBackground()
    {
        try
        {
            if (File.Exists(AppSettings.CustomBackgroundPath))
            {
                using var s = File.OpenRead(AppSettings.CustomBackgroundPath);
                CustomBackground = Bitmap.DecodeToWidth(s, 1600);
            }
        }
        catch (Exception)
        {
            CustomBackground = null;
        }
    }

    [RelayCommand]
    private async Task PickBackground()
    {
        try
        {
            var f = await Files.OpenImageAsync("배경 사진 고르기");
            if (f is null) return;
            Directory.CreateDirectory(AppSettings.DataDir);
            await File.WriteAllBytesAsync(AppSettings.CustomBackgroundPath, f.Data);
            LoadCustomBackground();
            Settings.BackgroundMode = CustomBackground is null ? 0 : 2;
            Settings.Save();
            OnPropertyChanged(nameof(UseBackground));
            OnPropertyChanged(nameof(ShowBackground));
            Toast(CustomBackground is null ? "이 사진은 열 수 없어요." : "배경 사진을 바꿨어요.", CustomBackground is null);
        }
        catch (Exception ex)
        {
            Toast("사진을 불러오지 못했어요: " + ex.Message, true);
        }
    }

    // ───────── 진행 중 표시 ─────────
    [ObservableProperty] private bool _isBusy;
    [ObservableProperty] private string _busyText = "";

    private void UpdateBusy()
    {
        IsBusy = Editor.IsBusy || Tools.IsBusy || Live.IsBusy || Encounters.IsSearching || Gifts.IsLoading;
        BusyText = Tools.IsBusy ? Tools.Progress
            : Live.IsBusy ? Live.Status
            : Editor.IsBusy ? "ALM 적법화 중…"
            : Encounters.IsSearching ? "만남 찾는 중…"
            : Gifts.IsLoading ? "이벤트 검사 중…"
            : "";
    }

    // ───────── 토스트 ─────────
    [ObservableProperty] private string? _toastMessage;
    [ObservableProperty] private bool _toastIsError;
    private CancellationTokenSource? _toastCts;

    public void Toast(string message, bool error = false)
    {
        ToastMessage = message;
        ToastIsError = error;
        _toastCts?.Cancel();
        var cts = _toastCts = new CancellationTokenSource();
        _ = Task.Delay(error ? 4500 : 2600, cts.Token).ContinueWith(_ =>
        {
            if (!cts.IsCancellationRequested)
                Avalonia.Threading.Dispatcher.UIThread.Post(() => ToastMessage = null);
        }, TaskScheduler.Default);
    }

    [RelayCommand]
    private void DismissToast() => ToastMessage = null;
}
