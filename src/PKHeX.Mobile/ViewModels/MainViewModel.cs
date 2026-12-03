using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Platform.Storage;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PKHeX.Core;
using PKHeX.Mobile.Services;

namespace PKHeX.Mobile.ViewModels;

public enum AppPage { Box, Editor, LiveHex, Tools, Bag }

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
        _ = InitAsync();
    }

    private async Task InitAsync()
    {
        IsReady = false;
        await PKHeXRuntime.InitializeAsync();
        IsReady = true;
        Box.Refresh();
        Editor.Load(EntityBlank.GetBlank(EntityContext.Gen9));
    }

    [ObservableProperty] private bool _isReady;

    // ───────── 세이브 ─────────
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSave), nameof(SaveTitle), nameof(SaveSubtitle))]
    private SaveFile? _sav;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SaveTitle))]
    private bool _isDirty;

    private IStorageFile? _sourceFile;
    private string _sourceName = "";

    public bool HasSave => Sav is not null;
    public string SaveTitle => Sav is null ? "PKHeX Mobile" : (IsDirty ? "● " : "") + _sourceName;
    public string SaveSubtitle => Sav is { } s
        ? $"{PKHeXRuntime.GetVersionName(s.Version)} · {s.OT} ({s.DisplayTID:000000})"
        : "세이브 파일을 열거나 LiveHeX 로 접속해 주세요";

    public void SetSave(SaveFile sav, IStorageFile? file, string name)
    {
        PKHeXRuntime.OnSaveLoaded(sav);
        _sourceFile = file;
        _sourceName = name;
        Sav = sav;
        IsDirty = false;
        Box.ShowParty = false;
        Box.Reload();
        Live.OnSaveChanged();
        Tools.OnSaveChanged();
        Bag.Reload();
        Dex.Reload();
        Gifts.OnSaveChanged();
        Encounters.OnSaveChanged();
        if (Page == AppPage.Tools && ToolsSub == 1) _ = Gifts.EnsureLoadedAsync();
        Editor.Load(sav.BlankPKM);
        OnPropertyChanged(nameof(SaveTitle));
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
                Toast("지원하지 않는 파일이에요.", true);
                return;
            }
            SetSave(sav, f.File, f.Name);
            Toast($"{PKHeXRuntime.GetVersionName(sav.Version)} 세이브를 열었어요.");
        }
        catch (Exception ex)
        {
            Toast("열기 실패: " + ex.Message, true);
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
        Toast("포켓몬 파일을 불러왔어요.");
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
            Toast("저장 실패: " + ex.Message + " — '다른 이름으로 저장'을 써 보세요.", true);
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
            OnPropertyChanged(nameof(SaveTitle));
            Toast("세이브를 내보냈어요.");
        }
        catch (Exception ex)
        {
            Toast("내보내기 실패: " + ex.Message, true);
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
            if (await Files.SaveAsAsync("포켓몬 내보내기", name, data) is not null)
                Toast("포켓몬 파일로 내보냈어요.");
        }
        catch (Exception ex)
        {
            Toast("내보내기 실패: " + ex.Message, true);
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
        SetSave(sav, null, $"새 세이브 · {game.Name}");
        IsNewSaveMenuOpen = false;
        Toast($"{game.Name} 빈 세이브를 만들었어요.");
    }

    [ObservableProperty] private bool _isNewSaveMenuOpen;

    [RelayCommand]
    private void ToggleNewSaveMenu() => IsNewSaveMenuOpen = !IsNewSaveMenuOpen;

    // ───────── 배경 ─────────
    [ObservableProperty] private bool _isBackgroundMenuOpen;

    public int BackgroundMode
    {
        get => Settings.BackgroundMode;
        set
        {
            if (Settings.BackgroundMode == value) return;
            Settings.BackgroundMode = value;
            Settings.Save();
            OnPropertyChanged();
            OnPropertyChanged(nameof(IsBgOff));
            OnPropertyChanged(nameof(IsBgDefault));
            OnPropertyChanged(nameof(IsBgCustom));
        }
    }

    public bool IsBgOff { get => BackgroundMode == 0; set { if (value) BackgroundMode = 0; } }
    public bool IsBgDefault { get => BackgroundMode == 1; set { if (value) BackgroundMode = 1; } }
    public bool IsBgCustom { get => BackgroundMode == 2; set { if (value) BackgroundMode = File.Exists(AppSettings.CustomBackgroundPath) ? 2 : BackgroundMode; } }
    public bool HasCustomBackground => File.Exists(AppSettings.CustomBackgroundPath);

    public double BackgroundOpacity
    {
        get => Settings.BackgroundOpacity;
        set
        {
            value = Math.Clamp(value, 0.1, 1.0);
            if (Math.Abs(Settings.BackgroundOpacity - value) < 0.001) return;
            Settings.BackgroundOpacity = value;
            Settings.Save();
            OnPropertyChanged();
        }
    }

    /// <summary>내 사진이 바뀔 때마다 증가 (뷰가 다시 읽도록)</summary>
    [ObservableProperty] private int _customBackgroundVersion;

    [RelayCommand]
    private void ToggleBackgroundMenu() => IsBackgroundMenuOpen = !IsBackgroundMenuOpen;

    [RelayCommand]
    private async Task PickBackground()
    {
        try
        {
            var f = await Files.OpenImageAsync("배경 사진 고르기");
            if (f is null) return;
            Directory.CreateDirectory(AppSettings.DataDir);
            await File.WriteAllBytesAsync(AppSettings.CustomBackgroundPath, f.Data);
            CustomBackgroundVersion++;
            OnPropertyChanged(nameof(HasCustomBackground));
            if (BackgroundMode != 2)
            {
                BackgroundOpacity = 0.35; // 사진은 기본으로 연하게 (가독성)
                BackgroundMode = 2;
            }
            Toast("배경 사진을 바꿨어요.");
        }
        catch (Exception ex)
        {
            Toast("사진을 불러오지 못했어요: " + ex.Message, true);
        }
    }

    // ───────── 화면 전환 (폰: 하단 탭 / 태블릿: 2단) ─────────
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsBoxPage), nameof(IsEditorPage), nameof(IsLivePage), nameof(IsToolsPage), nameof(IsBagPage))]
    private AppPage _page = AppPage.Box;

    public bool IsBoxPage { get => Page == AppPage.Box; set { if (value) Page = AppPage.Box; } }
    public bool IsEditorPage { get => Page == AppPage.Editor; set { if (value) Page = AppPage.Editor; } }
    public bool IsLivePage { get => Page == AppPage.LiveHex; set { if (value) Page = AppPage.LiveHex; } }
    public bool IsToolsPage { get => Page == AppPage.Tools; set { if (value) Page = AppPage.Tools; } }
    public bool IsBagPage { get => Page == AppPage.Bag; set { if (value) Page = AppPage.Bag; } }

    /// <summary>ALM 도구 페이지 안의 하위 화면: 0 ALM, 1 이상한 소포, 2 인카운터(예정)</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsAlmSub), nameof(IsGiftSub), nameof(IsEncSub))]
    private int _toolsSub;
    public bool IsAlmSub { get => ToolsSub == 0; set { if (value) ToolsSub = 0; } }
    public bool IsGiftSub { get => ToolsSub == 1; set { if (value) ToolsSub = 1; } }
    public bool IsEncSub { get => ToolsSub == 2; set { if (value) ToolsSub = 2; } }

    partial void OnToolsSubChanged(int value)
    {
        if (value == 1) _ = Gifts.EnsureLoadedAsync();
    }

    partial void OnPageChanged(AppPage value)
    {
        if (value == AppPage.Tools && ToolsSub == 1) _ = Gifts.EnsureLoadedAsync();
    }

    /// <summary>가방·도감 페이지 안에서 도감을 보고 있는지</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsBagSub))]
    private bool _isDexSub;
    public bool IsBagSub { get => !IsDexSub; set { if (value) IsDexSub = false; } }

    [RelayCommand]
    private void Navigate(AppPage page) => Page = page;

    public void ShowEditor()
    {
        if (!IsWide) Page = AppPage.Editor;
    }

    /// <summary>뷰가 화면 폭에 따라 설정 (태블릿/가로 모드)</summary>
    [ObservableProperty] private bool _isWide;

    partial void OnIsWideChanged(bool value)
    {
        // 넓은 화면에선 박스가 항상 보이므로 오른쪽 영역 기본값을 편집기로
        if (value && Page == AppPage.Box) Page = AppPage.Editor;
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
        _ = Task.Delay(error ? 4500 : 2500, cts.Token).ContinueWith(_ =>
        {
            if (!cts.IsCancellationRequested)
                Avalonia.Threading.Dispatcher.UIThread.Post(() => ToastMessage = null);
        }, TaskScheduler.Default);
    }
}
