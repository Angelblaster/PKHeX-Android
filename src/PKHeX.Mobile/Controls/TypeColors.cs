using Avalonia;
using Avalonia.Media;

namespace PKHeX.Mobile.Controls;

/// <summary>
/// 타입 색. 편집기 머리의 '받침'과 손에 든 포켓몬 원을 타입으로 칠해요.
/// 순서는 PKHeX 타입 번호(노말, 격투, 비행, 독, 땅, 바위, 벌레, 고스트, 강철, 불꽃, 물, 풀, 전기, 에스퍼, 얼음, 드래곤, 악, 페어리).
/// </summary>
public static class TypeColors
{
    private static readonly Color[] Palette =
    [
        Color.Parse("#A9A880"), // 노말
        Color.Parse("#C0453A"), // 격투
        Color.Parse("#9C8FE8"), // 비행
        Color.Parse("#A24FA0"), // 독
        Color.Parse("#D8B866"), // 땅
        Color.Parse("#B49F48"), // 바위
        Color.Parse("#9DB02A"), // 벌레
        Color.Parse("#6F5C99"), // 고스트
        Color.Parse("#A8AEC4"), // 강철
        Color.Parse("#EE8838"), // 불꽃
        Color.Parse("#5B8FE6"), // 물
        Color.Parse("#6DBE55"), // 풀
        Color.Parse("#F2CB3A"), // 전기
        Color.Parse("#F0638E"), // 에스퍼
        Color.Parse("#8FD1CF"), // 얼음
        Color.Parse("#6E4BE6"), // 드래곤
        Color.Parse("#6E5A4C"), // 악
        Color.Parse("#E59AB4"), // 페어리
    ];

    private static readonly Color Unknown = Color.Parse("#9AA9A6");

    public static Color Get(int type) => type >= 0 && type < Palette.Length ? Palette[type] : Unknown;

    /// <summary>1·2세대 내부 타입 번호(불꽃 20, 물 21 …) → 지금 타입 번호</summary>
    public static int FromGameBoy(int t) => t switch
    {
        <= 5 => t,      // 노말 격투 비행 독 땅 바위
        7 => 6,         // 벌레
        8 => 7,         // 고스트
        9 => 8,         // 강철
        20 => 9, 21 => 10, 22 => 11, 23 => 12, 24 => 13, 25 => 14, 26 => 15, 27 => 16,
        _ => -1,
    };

    /// <summary>
    /// 받침 브러시: 단일 타입은 한 색(위쪽만 살짝 밝게), 복합 타입은 대각선으로 반씩 나눠 칠해요.
    /// </summary>
    public static IBrush Pedestal(int type1, int type2)
    {
        var a = Get(type1);
        if (type1 == type2 || type2 < 0)
        {
            return new LinearGradientBrush
            {
                StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
                EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative),
                GradientStops = { new GradientStop(Lighten(a, 0.18), 0), new GradientStop(a, 1) },
            };
        }
        var b = Get(type2);
        return new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
            EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative),
            GradientStops =
            {
                new GradientStop(Lighten(a, 0.12), 0), new GradientStop(a, 0.5),
                new GradientStop(b, 0.5), new GradientStop(Darken(b, 0.06), 1),
            },
        };
    }

    public static IBrush Empty { get; } = new SolidColorBrush(Color.Parse("#8899A6A3"));

    private static Color Lighten(Color c, double t) => Color.FromRgb(
        (byte)(c.R + ((255 - c.R) * t)), (byte)(c.G + ((255 - c.G) * t)), (byte)(c.B + ((255 - c.B) * t)));

    private static Color Darken(Color c, double t) => Color.FromRgb(
        (byte)(c.R * (1 - t)), (byte)(c.G * (1 - t)), (byte)(c.B * (1 - t)));
}
