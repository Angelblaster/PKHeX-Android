using System;
using System.Globalization;
using Avalonia.Data;
using Avalonia.Data.Converters;

namespace PKHeX.Mobile.Controls;

/// <summary>
/// 숫자 ↔ 입력칸 글자. 고치는 중에 빈칸이나 잘못된 글자가 들어와도 값을 망가뜨리지 않고 그대로 둬요.
/// </summary>
public sealed class NumberText : IValueConverter
{
    public static readonly NumberText Instance = new();

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value?.ToString() ?? "";

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var s = (value as string)?.Trim().Replace(",", "") ?? "";
        if (s.Length == 0)
            return BindingOperations.DoNothing;
        if (!long.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var v))
            return BindingOperations.DoNothing;
        var t = Nullable.GetUnderlyingType(targetType) ?? targetType;
        try
        {
            if (t == typeof(int)) return (int)Math.Clamp(v, int.MinValue, int.MaxValue);
            if (t == typeof(uint)) return (uint)Math.Clamp(v, 0, uint.MaxValue);
            if (t == typeof(ushort)) return (ushort)Math.Clamp(v, 0, ushort.MaxValue);
            if (t == typeof(byte)) return (byte)Math.Clamp(v, 0, byte.MaxValue);
            if (t == typeof(long)) return v;
            if (t == typeof(double)) return (double)v;
        }
        catch (OverflowException) { }
        return BindingOperations.DoNothing;
    }
}

/// <summary>bool → 값 둘 중 하나 (예: 켜짐이면 1, 아니면 0.4)</summary>
public sealed class BoolPick : IValueConverter
{
    public object? True { get; set; }
    public object? False { get; set; }

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is true ? True : False;

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

/// <summary>정수가 매개변수와 같으면 true (라디오 버튼 묶음용). 되돌릴 때는 true 일 때만 매개변수 값을 돌려줘요.</summary>
public sealed class IntIs : IValueConverter
{
    public static readonly IntIs Instance = new();

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is int i && parameter is not null && int.TryParse(parameter.ToString(), out var p) && i == p;

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is true && parameter is not null && int.TryParse(parameter.ToString(), out var p) ? p : BindingOperations.DoNothing;
}
