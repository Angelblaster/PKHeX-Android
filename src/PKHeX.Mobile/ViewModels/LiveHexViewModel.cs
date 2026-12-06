using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PKHeX.Core;
using PKHeX.Mobile.Services;

namespace PKHeX.Mobile.ViewModels;

/// <summary>LiveHeX: 스위치(sys-botbase) / 3DS(NTR) 실시간 박스 읽기·쓰기</summary>
public sealed partial class LiveHexViewModel : ViewModelBase
{
    private readonly MainViewModel _main;
    private readonly LiveHexService _service = new();

    public LiveHexViewModel(MainViewModel main)
    {
        _main = main;
        _ip = main.Settings.LiveHexIP;
        _port = main.Settings.LiveHexPort;
        _autoReadBox = main.Settings.LiveHexAutoReadBox;
        _autoSend = main.Settings.LiveHexAutoSend;
    }

    /// <summary>접속 중 칸을 바꾸면(저장·놓기·지우기·옮기기) 게임에도 바로 보내기</summary>
    [ObservableProperty] private bool _autoSend;

    partial void OnAutoSendChanged(bool value)
    {
        _main.Settings.LiveHexAutoSend = value;
        _main.Settings.Save();
    }

    public bool WillAutoSend(SlotRef r) => IsConnected && AutoSend && !r.Party;

    /// <summary>박스 칸을 세이브에 쓴 뒤 호출: 자동 보내기가 켜져 있으면 그 칸을 게임에도 써요.</summary>
    public void OnSlotWritten(SlotRef r)
    {
        if (!WillAutoSend(r) || _main.Sav is not { } sav)
            return;
        PKM pk;
        try { pk = sav.GetBoxSlotAtIndex(r.Box, r.Slot); }
        catch (Exception) { return; }
        _ = Run("게임에 보내는 중…", () => _service.WriteSlot(sav, pk, r.Box, r.Slot));
    }

    /// <summary>박스 전체를 바꾼 뒤(일괄 적법화 등) 자동 보내기</summary>
    public void OnBoxWritten(int box)
    {
        if (!IsConnected || !AutoSend || _main.Sav is not { } sav)
            return;
        _ = Run("박스 보내는 중…", () => _service.WriteBox(sav, box));
    }

    [ObservableProperty] private string _ip;
    [ObservableProperty] private int _port;
    [ObservableProperty] private bool _autoReadBox;
    [ObservableProperty] private bool _isBusy;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsDisconnected), nameof(StatusColor), nameof(ConnectionLabel))]
    private bool _isConnected;
    [ObservableProperty] private string _status = "연결 안 됨";
    [ObservableProperty] private int _boxIndex;
    [ObservableProperty] private int _slotIndex;

    public bool IsDisconnected => !IsConnected;
    public string ConnectionLabel => IsConnected ? "접속됨" : "연결 안 됨";

    // 이번 연결에서 실제로 읽어 온 블록만 다시 쓸 수 있게 (빈 세이브 데이터가 게임을 덮어쓰지 않도록)
    [ObservableProperty] private bool _itemsLoaded;
    [ObservableProperty] private bool _dexLoaded;
    public bool CanLiveItems => IsConnected && _service.ItemBlocks.Length > 0;
    public bool CanLiveDex => IsConnected && _service.DexBlocks.Length > 0;

    partial void OnIsConnectedChanged(bool value)
    {
        ItemsLoaded = false;
        DexLoaded = false;
        OnPropertyChanged(nameof(CanLiveItems));
        OnPropertyChanged(nameof(CanLiveDex));
    }

    [RelayCommand]
    private async Task ReadItems()
    {
        if (_main.Sav is not { } sav) return;
        bool ok = false;
        if (await Run("가방 읽는 중…", () => ok = _service.ReadBlocks(sav, _service.ItemBlocks)) && ok)
        {
            ItemsLoaded = true;
            _main.Bag.Reload();
            _main.Toast("게임 가방을 불러왔어요. 고친 뒤 '스위치로 보내기'를 눌러 주세요.");
        }
        else if (!ok)
        {
            _main.Toast("이 게임/버전은 가방 읽기를 지원하지 않아요.", true);
        }
    }

    [RelayCommand]
    private async Task WriteItems()
    {
        if (_main.Sav is not { } sav) return;
        if (!ItemsLoaded)
        {
            _main.Toast("먼저 '스위치에서 읽기'로 게임 가방을 불러와 주세요.", true);
            return;
        }
        if (await Run("가방 보내는 중…", () => _service.WriteBlocks(sav, _service.ItemBlocks)))
            _main.Toast("가방을 게임에 반영했어요. 메뉴를 다시 열면 보여요.");
    }

    [RelayCommand]
    private async Task ReadDex()
    {
        if (_main.Sav is not { } sav) return;
        bool ok = false;
        if (await Run("도감 읽는 중…", () => ok = _service.ReadBlocks(sav, _service.DexBlocks)) && ok)
        {
            DexLoaded = true;
            _main.Dex.Reload();
            _main.Toast("게임 도감을 불러왔어요.");
        }
        else if (!ok)
        {
            _main.Toast("이 게임/버전은 도감 읽기를 지원하지 않아요.", true);
        }
    }

    [RelayCommand]
    private async Task WriteDex()
    {
        if (_main.Sav is not { } sav) return;
        if (!DexLoaded)
        {
            _main.Toast("먼저 '스위치에서 읽기'로 게임 도감을 불러와 주세요.", true);
            return;
        }
        if (await Run("도감 보내는 중…", () => _service.WriteBlocks(sav, _service.DexBlocks)))
            _main.Toast("도감을 게임에 반영했어요.");
    }
    public string StatusColor => IsConnected ? "#2EB872" : "#9A9AA8";

    public IReadOnlyList<int> BoxNumbers => Enumerable.Range(1, _main.Sav?.BoxCount is > 0 and var c ? c : 32).ToArray();
    public IReadOnlyList<int> SlotNumbers => Enumerable.Range(1, _main.Sav?.BoxSlotCount is > 0 and var c ? c : 30).ToArray();

    public void OnSaveChanged()
    {
        ItemsLoaded = false;
        DexLoaded = false;
        OnPropertyChanged(nameof(BoxNumbers));
        OnPropertyChanged(nameof(SlotNumbers));
    }

    private System.Threading.CancellationTokenSource? _boxReadCts;

    public void OnBoxChanged(int box)
    {
        BoxIndex = box;
        if (!IsConnected || !AutoReadBox)
            return;
        // 박스를 빠르게 넘길 때는 멈춘 박스만 읽어요
        _boxReadCts?.Cancel();
        var cts = _boxReadCts = new System.Threading.CancellationTokenSource();
        _ = Task.Delay(280, cts.Token).ContinueWith(t =>
        {
            if (!t.IsCanceled && BoxIndex == box)
                Avalonia.Threading.Dispatcher.UIThread.Post(() => _ = ReadBoxAsync());
        }, TaskScheduler.Default);
    }

    // 소켓은 한 번에 하나씩: 자동 보내기와 박스 읽기가 겹치지 않게 차례로
    private readonly System.Threading.SemaphoreSlim _gate = new(1, 1);

    private async Task<bool> Run(string busy, Action action, string? done = null)
    {
        await _gate.WaitAsync();
        IsBusy = true;
        var prev = IsConnected ? $"{_service.GameName} ({_service.GameVersion})" : Status;
        Status = busy;
        try
        {
            await Task.Run(action);
            Status = done ?? prev;
            return true;
        }
        catch (Exception ex)
        {
            Status = prev;
            _main.Toast(ex.Message, true);
            if (!_service.Connected)
            {
                IsConnected = false;
                Status = "연결 끊김";
            }
            return false;
        }
        finally
        {
            IsBusy = false;
            _gate.Release();
        }
    }

    [RelayCommand]
    private async Task Connect()
    {
        var ip = Ip.Trim();
        var port = Port <= 0 ? LiveHexService.DefaultPort : Port;
        SaveFile? result = null;
        var current = _main.Sav;
        bool ok = await Run("접속 중…", () => result = _service.Connect(ip, port, current));
        if (!ok || result is null)
            return;

        _main.Settings.LiveHexIP = ip;
        _main.Settings.LiveHexPort = port;
        _main.Settings.Save();

        IsConnected = true;
        Status = $"{_service.GameName} ({_service.GameVersion})";
        if (!ReferenceEquals(result, current))
            _main.SetSave(result, null, $"LiveHeX · {_service.GameName}");
        _main.Toast("접속했어요!");
        await ReadBoxAsync();
    }

    [RelayCommand]
    private void Disconnect()
    {
        _service.Disconnect();
        IsConnected = false;
        Status = "연결 안 됨";
    }

    [RelayCommand]
    private async Task ReadSlot()
    {
        if (_main.Sav is not { } sav) return;
        PKM? pk = null;
        int box = BoxIndex, slot = SlotIndex;
        if (await Run("읽는 중…", () => pk = _service.ReadSlot(sav, box, slot)) && pk is not null)
        {
            if (pk.Species == 0 || !pk.ChecksumValid)
            {
                _main.Toast("빈 칸이에요.");
                _main.Editor.Load(sav.BlankPKM);
            }
            else
            {
                _main.Editor.Load(pk, new SlotRef(false, box, slot));
                _main.Toast($"{box + 1}번 박스 {slot + 1}번째를 손에 들었어요.");
            }
        }
    }

    [RelayCommand]
    private async Task WriteSlot()
    {
        if (_main.Sav is not { } sav) return;
        var pk = _main.Editor.Export();
        int box = BoxIndex, slot = SlotIndex;
        if (await Run("보내는 중…", () => _service.WriteSlot(sav, pk, box, slot)))
        {
            // 로컬 세이브에도 반영해서 박스 화면과 맞춰 둠
            sav.SetBoxSlotAtIndex(pk, box, slot);
            _main.MarkDirty();
            _main.Box.Refresh();
            _main.Editor.MarkSaved(new SlotRef(false, box, slot));
            _main.Toast($"{box + 1}번 박스 {slot + 1}번째에 보냈어요.");
        }
    }

    [RelayCommand]
    private Task ReadBox() => ReadBoxAsync();

    private async Task ReadBoxAsync()
    {
        if (_main.Sav is not { } sav || !IsConnected) return;
        int box = BoxIndex;
        if (await Run("박스 읽는 중…", () => _service.ReadBox(sav, box)))
            _main.Box.Refresh();
    }

    [RelayCommand]
    private async Task WriteBox()
    {
        if (_main.Sav is not { } sav) return;
        int box = BoxIndex;
        if (await Run("박스 보내는 중…", () => _service.WriteBox(sav, box)))
            _main.Toast($"{box + 1}번 박스 전체를 보냈어요.");
    }

    partial void OnAutoReadBoxChanged(bool value)
    {
        _main.Settings.LiveHexAutoReadBox = value;
        _main.Settings.Save();
    }
}
