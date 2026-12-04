using System;
using System.Globalization;
using Avalonia.Data;
using Avalonia.Data.Converters;

namespace PKHeX.Mobile.Controls;

/// <summary>
/// 숫자 입력칸용 변환기. 칸을 비우거나 숫자가 아닌 글자를 넣는 중에는 값을 바꾸지 않고(DoNothing)
/// 'InvalidCastException' 같은 오류 문구가 화면에 뜨지 않게 합니다.
/// </summary>
public sealed class NumberTextConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => IsZeroEmpty(parameter) && value is 0 ? "" : value?.ToString() ?? "";

    // ConverterParameter="ZeroEmpty": 0 은 빈칸으로 보이고, 빈칸은 0 으로 저장 (예: 개수 비움 = 최대)
    private static bool IsZeroEmpty(object? p) => p is string s && s == "ZeroEmpty";

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var s = (value as string)?.Trim();
        if (string.IsNullOrEmpty(s))
            return IsZeroEmpty(parameter) ? 0 : BindingOperations.DoNothing;
        var t = Nullable.GetUnderlyingType(targetType) ?? targetType;
        try
        {
            if (t == typeof(int) && int.TryParse(s, NumberStyles.Integer, culture, out var i)) return i;
            if (t == typeof(uint) && uint.TryParse(s, NumberStyles.Integer, culture, out var u)) return u;
            if (t == typeof(byte) && byte.TryParse(s, NumberStyles.Integer, culture, out var b)) return b;
            if (t == typeof(ushort) && ushort.TryParse(s, NumberStyles.Integer, culture, out var us)) return us;
            if (t == typeof(long) && long.TryParse(s, NumberStyles.Integer, culture, out var l)) return l;
        }
        catch (Exception)
        {
            // 무시
        }
        return BindingOperations.DoNothing;
    }
}
