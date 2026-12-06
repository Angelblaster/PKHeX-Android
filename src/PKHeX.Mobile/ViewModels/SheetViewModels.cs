using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PKHeX.Core;
using PKHeX.Mobile.Controls;

namespace PKHeX.Mobile.ViewModels;

/// <summary>앱 리소스에 등록된 선 아이콘 찾기</summary>
public static class Glyphs
{
    public static Geometry? Get(string key) =>
        Application.Current?.TryGetResource(key, null, out var v) == true ? v as Geometry : null;
}

// ───────── 검색해서 고르기 시트 ─────────

/// <summary>
/// 포켓몬·기술·아이템처럼 긴 목록을 고르는 시트. 글자 일부, 초성(ㄹㅈㅁ → 리자몽), 번호로 찾을 수 있어요.
/// </summary>
public sealed partial class PickerViewModel : ViewModelBase
{
    private TaskCompletionSource<ComboItem?>? _tcs;
    private IReadOnlyList<ComboItem> _items = [];
    private PickerIcon _icon;
    private int _current = int.MinValue;

    [ObservableProperty] private bool _isOpen;
    [ObservableProperty] private string _title = "";
    [ObservableProperty] private string _query = "";
    [ObservableProperty] private IReadOnlyList<PickerRow> _rows = [];
    [ObservableProperty] private PickerRow? _currentRow;
    [ObservableProperty] private string _countText = "";

    public bool ShowIcons => _icon != PickerIcon.None;

    public Task<ComboItem?> OpenAsync(PickerRequest request)
    {
        _tcs?.TrySetResult(null);
        _tcs = new TaskCompletionSource<ComboItem?>();
        _items = request.Items;
        _icon = request.Icon;
        _current = request.Current?.Value ?? int.MinValue;
        Title = request.Title;
        OnPropertyChanged(nameof(ShowIcons));
        if (Query.Length == 0) Filter();
        else Query = "";
        IsOpen = true;
        return _tcs.Task;
    }

    partial void OnQueryChanged(string value) => Filter();

    private void Filter()
    {
        var q = Query.Trim();
        var list = new List<PickerRow>(Math.Min(_items.Count, 4000));
        PickerRow? cur = null;
        foreach (var item in _items)
        {
            if (q.Length > 0 && !KoreanSearch.Matches(item.Text, item.Value, q))
                continue;
            var row = new PickerRow(item, _icon, item.Value == _current);
            if (row.IsCurrent) cur = row;
            list.Add(row);
        }
        Rows = list;
        CurrentRow = cur;
        CountText = q.Length == 0 ? $"{list.Count}개" : $"{list.Count}개 찾음";
    }

    [RelayCommand]
    private void Choose(PickerRow? row)
    {
        if (row is null) return;
        IsOpen = false;
        _tcs?.TrySetResult(row.Item);
        _tcs = null;
    }

    [RelayCommand]
    public void Cancel()
    {
        IsOpen = false;
        _tcs?.TrySetResult(null);
        _tcs = null;
    }
}

public sealed class PickerRow(ComboItem item, PickerIcon icon, bool isCurrent)
{
    private Bitmap? _bmp;
    private bool _loaded;
    public ComboItem Item => item;
    public string Text => item.Text;
    public bool IsCurrent => isCurrent;
    public bool HasIcon => icon != PickerIcon.None;
    public string Number => icon == PickerIcon.Species && item.Value > 0 ? item.Value.ToString("0000") : "";

    public Bitmap? Icon
    {
        get
        {
            if (!_loaded)
            {
                _loaded = true;
                _bmp = PickerService.GetIcon(icon, item.Value);
            }
            return _bmp;
        }
    }
}

/// <summary>한글 검색: 부분 글자, 초성, 번호</summary>
public static class KoreanSearch
{
    private const string Choseong = "ㄱㄲㄴㄷㄸㄹㅁㅂㅃㅅㅆㅇㅈㅉㅊㅋㅌㅍㅎ";

    private static bool IsJamoConsonant(char c) => c is >= 'ㄱ' and <= 'ㅎ';
    private static bool IsSyllable(char c) => c is >= '가' and <= '힣';
    private static char Initial(char c) => IsSyllable(c) ? Choseong[(c - '가') / 588] : c;

    public static bool Matches(string text, int value, string query)
    {
        if (text.Contains(query, StringComparison.CurrentCultureIgnoreCase))
            return true;
        if (query.All(char.IsAsciiDigit) && int.TryParse(query, out var n))
            return n == value;
        if (!query.Any(IsJamoConsonant))
            return false;
        // 초성이 섞인 검색: 글자마다 '완성된 글자는 똑같이, 자음만 쓴 글자는 초성으로' 비교
        var t = text.Replace(" ", "");
        var q = query.Replace(" ", "");
        for (int start = 0; start + q.Length <= t.Length; start++)
        {
            bool ok = true;
            for (int k = 0; k < q.Length && ok; k++)
            {
                char qc = q[k], tc = t[start + k];
                ok = IsJamoConsonant(qc) ? Initial(tc) == qc : char.ToLowerInvariant(qc) == char.ToLowerInvariant(tc);
            }
            if (ok)
                return true;
        }
        return false;
    }
}

// ───────── 확인 창 ─────────

public sealed partial class ConfirmViewModel : ViewModelBase
{
    private TaskCompletionSource<int>? _tcs;

    [ObservableProperty] private bool _isOpen;
    [ObservableProperty] private string _title = "";
    [ObservableProperty] private string _message = "";
    [ObservableProperty] private string _first = "";
    [ObservableProperty] private string? _second;
    [ObservableProperty] private bool _firstIsDanger;

    public bool HasSecond => !string.IsNullOrEmpty(Second);
    partial void OnSecondChanged(string? value) => OnPropertyChanged(nameof(HasSecond));

    /// <summary>0 = 첫 번째, 1 = 두 번째, -1 = 취소</summary>
    public Task<int> AskAsync(string title, string message, string first, string? second = null, bool danger = false)
    {
        _tcs?.TrySetResult(-1);
        _tcs = new TaskCompletionSource<int>();
        Title = title;
        Message = message;
        First = first;
        Second = second;
        FirstIsDanger = danger;
        IsOpen = true;
        return _tcs.Task;
    }

    [RelayCommand]
    private void Pick(string index)
    {
        IsOpen = false;
        _tcs?.TrySetResult(int.TryParse(index, out var i) ? i : -1);
        _tcs = null;
    }

    [RelayCommand]
    public void Cancel()
    {
        IsOpen = false;
        _tcs?.TrySetResult(-1);
        _tcs = null;
    }
}

// ───────── 동작 목록 시트 (박스 도구, 새 세이브, 박스 이동 …) ─────────

/// <summary>시트의 한 줄: 이름(굵게) + 설명(아래 작게) + 오른쪽 값(예: 13 / 30)</summary>
public sealed class SheetAction(string label, string? glyph, Action run, string? detail = null, bool danger = false, bool enabled = true, string? value = null)
{
    public string Label => label;
    public string? Detail => detail;
    public bool HasDetail => !string.IsNullOrEmpty(detail);
    public string? Value => value;
    public bool HasValue => !string.IsNullOrEmpty(value);
    public Geometry? Icon { get; } = glyph is null ? null : Glyphs.Get(glyph);
    public bool HasIcon => Icon is not null;
    public bool IsDanger => danger;
    public bool IsEnabled => enabled;
    public Bitmap? Image { get; init; }
    public bool HasImage => Image is not null;
    internal Action Run => run;
}

public sealed partial class ActionSheetViewModel : ViewModelBase
{
    [ObservableProperty] private bool _isOpen;
    [ObservableProperty] private string _title = "";
    [ObservableProperty] private string? _subtitle;
    [ObservableProperty] private IReadOnlyList<SheetAction> _actions = [];

    public bool HasSubtitle => !string.IsNullOrEmpty(Subtitle);
    partial void OnSubtitleChanged(string? value) => OnPropertyChanged(nameof(HasSubtitle));

    public void Show(string title, IEnumerable<SheetAction> actions, string? subtitle = null)
    {
        Title = title;
        Subtitle = subtitle;
        Actions = actions.ToArray();
        IsOpen = true;
    }

    [RelayCommand]
    private void Run(SheetAction? action)
    {
        if (action is null || !action.IsEnabled) return;
        IsOpen = false;
        action.Run();
    }

    [RelayCommand]
    public void Close() => IsOpen = false;
}
